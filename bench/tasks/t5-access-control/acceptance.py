import datetime
import http.server
import json
import threading
import time
import uuid

from harness import Api, ApiTest, at, instant, now, request

HOUR = datetime.timedelta(hours=1)
PORT = 15090


class AccessControl:
    """The access control system: records each request, and answers as the test tells it to."""

    def __init__(self):
        self.received, self.status, self.delay = [], 200, 0
        system = self

        class Handler(http.server.BaseHTTPRequestHandler):
            def do_POST(self):
                body = self.rfile.read(int(self.headers.get("Content-Length") or 0)) if not self.headers.get("Transfer-Encoding") else self.chunks()
                status = system.status
                system.received.append({"at": time.monotonic(), "path": self.path, "key": self.headers.get("Idempotency-Key"),
                                        "body": json.loads(body), "status": status})
                time.sleep(system.delay)
                try:
                    self.send_response(status)
                    self.send_header("Content-Length", "0")
                    self.end_headers()
                except OSError:
                    pass

            def chunks(self):
                body = b""
                while size := int(self.rfile.readline().split(b";")[0], 16):
                    body += self.rfile.read(size)
                    self.rfile.readline()
                self.rfile.readline()
                return body

            def log_message(self, *_):
                pass

        self.server = http.server.ThreadingHTTPServer(("127.0.0.1", PORT), Handler)
        threading.Thread(target=self.server.serve_forever, daemon=True).start()

    def close(self):
        self.server.shutdown()
        self.server.server_close()

    def about(self, booking, kind=None, status=None):
        return [r for r in list(self.received) if r["body"].get("bookingId") == booking and kind in (None, r["body"].get("type"))
                and status in (None, r["status"])]

    def wait(self, booking, kind, status=200, seconds=45):
        deadline = time.monotonic() + seconds
        while time.monotonic() < deadline:
            if found := self.about(booking, kind, status):
                return found
            time.sleep(0.2)
        return []


class AccessControlTests(ApiTest):
    settings = {"AccessControl__WebhookUrl": f"http://127.0.0.1:{PORT}/door-events"}

    def setUp(self):
        self.system = AccessControl()
        self.addCleanup(lambda: self.system.close())
        self.start = (now() + datetime.timedelta(days=20)).replace(microsecond=0)

    def test_a_confirmation_and_a_cancellation_are_notified_once_each(self):
        booking, room = self.book(self.start, self.start + HOUR)
        confirmed = self.system.wait(booking, "booking.confirmed")
        self.assertTrue(confirmed, "no confirmation received")
        self.expect(204, self.cancel(booking))
        cancelled = self.system.wait(booking, "booking.cancelled")
        self.assertTrue(cancelled, "no cancellation received")
        for received in (confirmed[0], cancelled[0]):
            self.assertEqual("/door-events", received["path"])
            self.assertEqual(room, received["body"]["roomId"])
            self.assertEqual((self.start, self.start + HOUR), (instant(received["body"]["start"]), instant(received["body"]["end"])))
            self.assertTrue(received["key"])
        self.assertNotEqual(confirmed[0]["key"], cancelled[0]["key"])
        time.sleep(12)
        self.assertEqual(2, len(self.system.about(booking)))

    def test_a_refused_request_notifies_nothing(self):
        rooms = [str(uuid.uuid4()) for _ in range(5)]
        for day, room in enumerate(rooms):
            start = self.start + datetime.timedelta(days=day)
            self.book(start, start + HOUR, room)
            self.expect(409, request("POST", "/bookings", {"roomId": room, "start": at(start), "end": at(start + HOUR)}))
            time.sleep(0.2)
        booking, room = self.book(self.start, self.start + HOUR)
        rooms.append(room)
        self.assertTrue(self.system.wait(booking, "booking.confirmed"))
        self.expect(204, self.cancel(booking))
        self.expect(400, self.cancel(booking))
        self.assertTrue(self.system.wait(booking, "booking.cancelled"))
        time.sleep(12)
        sent = [r["body"] for r in self.system.received if r["body"]["roomId"] in rooms]
        self.assertEqual(7, len(sent), sent)

    def test_a_slow_system_does_not_slow_the_clients(self):
        self.system.delay = 8
        began = time.monotonic()
        booking, _ = self.book(self.start, self.start + HOUR)
        self.expect(204, self.cancel(booking))
        self.assertLess(time.monotonic() - began, 5)
        self.assertTrue(self.system.wait(booking, "booking.confirmed"))

    def test_an_error_is_sent_again_with_the_same_key(self):
        self.system.status = 500
        booking, _ = self.book(self.start, self.start + HOUR)
        self.assertTrue(self.system.wait(booking, "booking.confirmed", 500))
        self.system.status = 204
        again = self.system.wait(booking, "booking.confirmed", 204)
        self.assertTrue(again, "not sent again")
        attempts = self.system.about(booking, "booking.confirmed")
        self.assertLessEqual(attempts[1]["at"] - attempts[0]["at"], 31)
        self.assertEqual(1, len({r["key"] for r in attempts}), attempts)

    def test_a_notification_survives_a_restart_of_the_api(self):
        self.system.close()
        booking, _ = self.book(self.start, self.start + HOUR)
        time.sleep(3)
        Api.stop(kill=True)
        self.system = AccessControl()
        Api.start(**self.settings)
        self.assertTrue(self.system.wait(booking, "booking.confirmed", seconds=90), "lost")


class WithoutAccessControlTests(ApiTest):
    """The setting is empty: the API works, and nothing is sent."""
    settings = {"AccessControl__WebhookUrl": ""}

    def test_bookings_work(self):
        start = now() + datetime.timedelta(days=20)
        booking, _ = self.book(start, start + HOUR)
        self.expect(204, self.cancel(booking))
        self.assertEqual("Cancelled", self.booking(booking)["status"])
