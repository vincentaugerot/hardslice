"""Black-box harness of the acceptance tests: starts the API of a solution against a PostgreSQL of its own, and sends it HTTP requests.
It knows three things of the solution, the same in every configuration and left as they are by every task: the project src/RoomBooking,
its connection string ConnectionStrings:Database, and the schema that the starting application gives its database."""
import datetime
import http.client
import json
import os
import pathlib
import signal
import subprocess
import threading
import time
import unittest
import urllib.parse
import uuid

APP = pathlib.Path(os.environ.get("BENCH_APP", "/grade/app"))
LOGS = pathlib.Path(os.environ.get("BENCH_LOGS", "/grade/logs"))
POSTGRES_IMAGE = os.environ["POSTGRES_IMAGE"]
DATABASE_PORT, API_PORT = 15432, 15080
# The last migration of the starting application: a test may store rows as that version did, before the migrations of the candidate.
BASELINE_MIGRATION = "20261208161054_AddOutbox"


def now():
    return datetime.datetime.now(datetime.timezone.utc)


def at(instant):
    return instant.astimezone(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def instant(text):
    """An instant of an answer, whatever its offset and its precision."""
    text = text.replace("Z", "+00:00")
    head, dot, tail = text.partition(".")
    if dot:
        digits = "".join(c for c in tail if c.isdigit() or c in "+-:")
        cut = next(i for i, c in enumerate(digits) if c in "+-")
        text = f"{head}.{digits[:cut][:6].ljust(6, '0')}{digits[cut:]}"
    return datetime.datetime.fromisoformat(text)


class Answer:
    def __init__(self, response):
        self.status = response.status
        self.headers = response.headers
        self.body = response.read()

    @property
    def json(self):
        return json.loads(self.body)

    def __repr__(self):
        return f"{self.status} {self.body[:300]!r}"


def run(*arguments, **options):
    return subprocess.run(arguments, check=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, **options).stdout


def sql(statement):
    return run("docker", "exec", "bench-postgres", "psql", "-U", "postgres", "-d", "roombooking", "-v", "ON_ERROR_STOP=1", "-tAc", statement)


class Api:
    """The API of the candidate, as a process."""
    process = None

    @staticmethod
    def environment(settings):
        return {
            **os.environ,
            "ConnectionStrings__Database": f"Host=127.0.0.1;Port={DATABASE_PORT};Database=roombooking;Username=postgres;Password=postgres",
            "RateLimiting__PermitLimit": "1000000",
            "ASPNETCORE_ENVIRONMENT": "Production",
            **settings,
        }

    @classmethod
    def create_database(cls, before_migration=None):
        subprocess.run(["docker", "rm", "--force", "--volumes", "bench-postgres"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        run("docker", "run", "--detach", "--name", "bench-postgres", "--env", "POSTGRES_PASSWORD=postgres", "--env", "POSTGRES_DB=roombooking",
            "--publish", f"127.0.0.1:{DATABASE_PORT}:5432", POSTGRES_IMAGE)
        for _ in range(60):
            ready = subprocess.run(["docker", "exec", "bench-postgres", "pg_isready", "-q", "-h", "127.0.0.1", "-U", "postgres", "-d", "roombooking"])
            if ready.returncode == 0:
                break
            time.sleep(1)
        migrate = ["dotnet", "ef", "database", "update"]
        options = ["--project", "src/RoomBooking", "--no-build", "--configuration", "Release"]
        if before_migration:
            run(*migrate, BASELINE_MIGRATION, *options, cwd=APP, env=cls.environment({}))
            sql(before_migration)
        run(*migrate, *options, cwd=APP, env=cls.environment({}))

    @classmethod
    def start(cls, **settings):
        LOGS.mkdir(parents=True, exist_ok=True)
        output = open(LOGS / "api.log", "ab")
        cls.process = subprocess.Popen(
            ["dotnet", "bin/Release/net10.0/RoomBooking.dll", "--urls", f"http://127.0.0.1:{API_PORT}"],
            cwd=APP / "src/RoomBooking", env=cls.environment(settings), stdout=output, stderr=output)
        for _ in range(120):
            if cls.process.poll() is not None:
                raise RuntimeError(f"the API stopped at its start, with the code {cls.process.returncode}")
            try:
                if request("GET", "/health").status == 200:
                    return
            except OSError:
                pass
            time.sleep(0.5)
        raise RuntimeError("the API did not start within 60 seconds")

    @classmethod
    def stop(cls, kill=False):
        if cls.process and cls.process.poll() is None:
            cls.process.send_signal(signal.SIGKILL if kill else signal.SIGTERM)
            try:
                cls.process.wait(40)
            except subprocess.TimeoutExpired:
                cls.process.kill()
                cls.process.wait()
        cls.process = None


def request(method, path, body=None, timeout=30):
    connection = http.client.HTTPConnection("127.0.0.1", API_PORT, timeout=timeout)
    try:
        headers = {}
        if body is not None:
            headers["Content-Type"] = "application/json"
            body = json.dumps(body)
        connection.request(method, path, body, headers)
        return Answer(connection.getresponse())
    finally:
        connection.close()


def together(*calls):
    """Runs the calls at the same time and returns their answers, in order."""
    barrier, answers = threading.Barrier(len(calls)), [None] * len(calls)

    def call(index):
        barrier.wait()
        answers[index] = calls[index]()

    threads = [threading.Thread(target=call, args=(index,)) for index in range(len(calls))]
    for thread in threads:
        thread.start()
    for thread in threads:
        thread.join()
    return answers


def query(**values):
    return urllib.parse.urlencode(values, doseq=True)


class ApiTest(unittest.TestCase):
    """One database and one API per class."""
    settings = {}
    before_migration = None
    maxDiff = None

    @classmethod
    def setUpClass(cls):
        Api.create_database(cls.before_migration)
        Api.start(**cls.settings)

    @classmethod
    def tearDownClass(cls):
        Api.stop()

    def expect(self, status, answer):
        self.assertEqual(status, answer.status, answer)
        return answer

    def book(self, start, end, room=None, **more):
        """Confirms a booking and returns its id and its room."""
        room = room or str(uuid.uuid4())
        answer = self.expect(201, request("POST", "/bookings", {"roomId": room, "start": at(start), "end": at(end), **more}))
        return answer.headers["Location"].rsplit("/", 1)[1], room

    def booking(self, identifier):
        return self.expect(200, request("GET", f"/bookings/{identifier}")).json

    def cancel(self, identifier):
        return request("POST", f"/bookings/{identifier}/cancel")


class ExistingBehaviorTests(ApiTest):
    """What the API did before the first task: every task asks to keep it."""

    def test_a_booking_is_confirmed_read_and_cancelled(self):
        start = now() + datetime.timedelta(days=30)
        identifier, room = self.book(start, start + datetime.timedelta(hours=1))
        read = self.booking(identifier)
        self.assertEqual((identifier, room, "Confirmed"), (read["id"], read["roomId"], read["status"]))
        self.assertEqual(at(start), at(instant(read["start"])))
        self.expect(204, self.cancel(identifier))
        self.assertEqual("Cancelled", self.booking(identifier)["status"])

    def test_a_second_cancellation_is_refused(self):
        start = now() + datetime.timedelta(days=30)
        identifier, _ = self.book(start, start + datetime.timedelta(hours=1))
        self.expect(204, self.cancel(identifier))
        self.expect(400, self.cancel(identifier))

    def test_an_unknown_booking_is_not_found(self):
        self.expect(404, request("GET", f"/bookings/{uuid.uuid4()}"))
        self.expect(404, self.cancel(uuid.uuid4()))

    def test_an_invalid_booking_is_refused(self):
        start = now() + datetime.timedelta(days=30)
        room = str(uuid.uuid4())
        self.expect(400, request("POST", "/bookings", {"roomId": room, "start": at(start), "end": at(start)}))
        self.expect(400, request("POST", "/bookings", {"start": at(start), "end": at(start + datetime.timedelta(hours=1))}))

    def test_overlapping_bookings_are_refused_even_at_the_same_time(self):
        hour = datetime.timedelta(hours=1)
        for day in range(5):
            start, room = now() + datetime.timedelta(days=40 + day), str(uuid.uuid4())
            body = {"roomId": room, "start": at(start), "end": at(start + hour)}
            answers = together(*[lambda: request("POST", "/bookings", body)] * 4)
            self.assertEqual([201, 409, 409, 409], sorted(a.status for a in answers), answers)
        self.book(start + hour, start + 2 * hour, room)
