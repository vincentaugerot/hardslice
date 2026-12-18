#!/usr/bin/env python3
"""Runs and grades the benchmark, one run after the other, and resumes where it stopped.

  run.py schedule <seed>                 writes schedule.json: the 45 runs in their order. Never written twice.
  run.py reference <work>                grades the reference solutions, one on top of the other, and runs the full check of C on each.
  run.py witness <work>                  one run per configuration whose only task is to say what the agent sees, as a proof of isolation.
  run.py pilot <work>                    the first two tasks in configuration A. Kept apart: they never count in the results.
  run.py run <work>                      the runs of schedule.json that are not done yet.

A sequence is the five tasks in their order, in one configuration. Each task is a run with a new container and a new session, and starts from
the code that the previous run of its sequence left, whatever its state.

<work> is the folder of docker/build.sh, outside the repository. A run is done once its folder <work>/<phase>/<id> holds run.json and
grade.json. Only a failure of the infrastructure is run again: it is written, with its reason, in <work>/<phase>/infrastructure.jsonl.
The access token of Claude Code is read from the login of the machine at each run, given to the container by its environment, and replaced
in everything that is kept."""
import datetime
import itertools
import json
import os
import pathlib
import random
import shutil
import subprocess
import sys
import time

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / "tools"))
from duplication import duplication  # noqa: E402

TASKS = sorted(p.name for p in (HERE / "tasks").iterdir() if p.is_dir())
ALL_CONFIGS = ["a", "b", "c"]
# A later series may run some configurations only, from images of its own: the order of the runs is then the one of schedule.json, filtered.
CONFIGS = [c for c in ALL_CONFIGS if c in os.environ.get("BENCH_CONFIGS", "a,b,c").split(",")]
IMAGES = os.environ.get("BENCH_IMAGES", "hsbench")
SEQUENCES = 3
# The model is the one thing that a series changes: bench/series/ holds the protocol of each one after the first.
MODEL = os.environ.get("BENCH_MODEL", "claude-sonnet-5-5")
# The same for every series, written so that it stays the same whatever the default of Claude Code for a model.
EFFORT = "medium"
TOOLS = ["Bash", "Read", "Edit", "Write", "Glob", "Grep", "Skill"]
# The limits of a run, the same for every configuration.
MAX_MINUTES = 45
MAX_TURNS = 250
# The launcher stops before a run that could take the total above this cost, at list price.
MAX_COST = float(os.environ.get("BENCH_MAX_COST", "70"))
CREDENTIALS = pathlib.Path.home() / ".claude/.credentials.json"
DAEMON = str(HERE / "docker/daemon.sh")


def now():
    return datetime.datetime.now(datetime.timezone.utc).isoformat(timespec="seconds")


def docker(*arguments, **options):
    return subprocess.run(["docker", *arguments], check=True, **options)


def log(message):
    print(f"{now()} {message}", flush=True)


def access_token(minutes):
    """A token that outlives the run. Only the login of the machine renews it, never a run: a renewal from two places would break it."""
    while True:
        login = json.loads(CREDENTIALS.read_text())["claudeAiOauth"]
        left = login["expiresAt"] / 1000 - time.time()
        if left > minutes * 60:
            return login["accessToken"]
        if left > 240:
            log(f"the token ends in {left / 60:.0f} min: waiting for its renewal")
            time.sleep(min(left - 230, 600))
            continue
        environment = {k: v for k, v in os.environ.items() if not k.startswith(("SIDEHUB_", "CLAUDE"))}
        subprocess.run([str(pathlib.Path.home() / ".local/bin/claude"), "-p", "Answer ok.", "--model", "haiku", "--setting-sources", "project",
                        "--strict-mcp-config", "--tools", "", "--no-session-persistence"],
                       cwd="/tmp", env=environment, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=120)
        time.sleep(20)


class Container:
    """A container of an image of the benchmark, on a Docker daemon of its own. Nothing of the machine is mounted in it."""

    def __init__(self, name, image):
        self.name, self.daemon = f"{name}-app", f"{name}-docker"
        self.close()
        subprocess.run([DAEMON, "up", self.daemon], check=True)
        versions = dict(line.split("=", 1) for line in (HERE / "docker/versions.env").read_text().split())
        docker("run", "--detach", "--init", "--name", self.name, "--network", f"container:{self.daemon}", "--env", "DOCKER_HOST=tcp://127.0.0.1:2375",
               "--env", f"POSTGRES_IMAGE={versions['POSTGRES_IMAGE']}", image, "sleep", "infinity", stdout=subprocess.DEVNULL)

    def close(self):
        subprocess.run(["docker", "rm", "--force", "--volumes", self.name], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        subprocess.run([DAEMON, "down", self.daemon], check=False)

    def __enter__(self):
        return self

    def __exit__(self, *_):
        self.close()

    def shell(self, script, **options):
        return subprocess.run(["docker", "exec", self.name, "bash", "-c", script], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, **options).stdout

    def take(self, source, target, *excluded):
        """Copies a folder of the container to the machine."""
        target.mkdir(parents=True, exist_ok=True)
        tar = subprocess.Popen(["docker", "exec", self.name, "tar", "-C", source, *[f"--exclude={e}" for e in excluded], "-cf", "-", "."], stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
        subprocess.run(["tar", "-C", str(target), "--no-same-owner", "-xf", "-"], stdin=tar.stdout, check=True)
        tar.wait()

    def give(self, source, target):
        docker("exec", "--user", "0", self.name, "mkdir", "-p", target)
        tar = subprocess.Popen(["tar", "-C", str(source), "--exclude=__pycache__", "-cf", "-", "."], stdout=subprocess.PIPE)
        docker("exec", "--interactive", "--user", "0", self.name, "tar", "-C", target, "--no-same-owner", "-xf", "-", stdin=tar.stdout)
        docker("exec", "--user", "0", self.name, "sh", "-c", f"chown -R dev:dev {target} && chmod -R u+rwX,a+rX {target}")


def claude(container, prompt, folder, max_turns=MAX_TURNS, minutes=MAX_MINUTES):
    """Runs Claude Code in the container and keeps its trace. Returns how it ended."""
    token = access_token(minutes + 5)
    command = ["docker", "exec", "--interactive", "--env", "CLAUDE_CODE_OAUTH_TOKEN", "--env", "CLAUDE_CODE_DISABLE_AUTO_MEMORY=1", "--workdir", "/work/RoomBooking", container.name,
               "timeout", "--signal", "TERM", "--kill-after", "20", str(minutes * 60),
               "claude", "-p", "--model", MODEL, "--effort", EFFORT, "--setting-sources", "project", "--strict-mcp-config", "--permission-mode", "acceptEdits",
               "--tools", ",".join(TOOLS), "--allowedTools", ",".join(TOOLS), "--max-turns", str(max_turns), "--output-format", "stream-json", "--verbose"]
    began, started, load = time.monotonic(), now(), os.getloadavg()[0]
    done = subprocess.run(command, input=prompt.encode(), stdout=subprocess.PIPE, stderr=subprocess.PIPE, env={**os.environ, "CLAUDE_CODE_OAUTH_TOKEN": token})
    seconds = round(time.monotonic() - began, 1)
    clean = lambda data: data.replace(token.encode(), b"<token>")  # noqa: E731
    (folder / "trace.jsonl").write_bytes(clean(done.stdout))
    container.take("/home/dev/.claude/projects", folder / "transcript")
    for file in (folder / "transcript").rglob("*"):
        if file.is_file():
            file.write_bytes(clean(file.read_bytes()))
    result, limit = None, None
    for line in clean(done.stdout).decode("utf-8", "replace").splitlines():
        try:
            event = json.loads(line)
        except ValueError:
            continue
        if event.get("type") == "result":
            result = event
        if event.get("type") == "rate_limit_event" and event.get("rate_limit_info", {}).get("status") == "rejected":
            limit = event["rate_limit_info"]
    ended, reason = "completed", None
    if done.returncode in (124, 137) and result is None:
        ended = "time limit"
    elif result is None:
        ended, reason = "infrastructure", f"no result, exit code {done.returncode}: {clean(done.stderr).decode('utf-8', 'replace')[-500:]}"
    elif result.get("subtype") == "error_max_turns":
        ended = "turn limit"
    elif result.get("is_error"):
        # The API refused or failed: the network, the quota, the login. Nothing that the agent did ends a run this way.
        ended, reason = "infrastructure", f"{result.get('subtype')} {result.get('api_error_status')}: {str(result.get('result') or result.get('errors'))[:500]}"
    return {"ended": ended, "reason": reason, "limit": limit, "started": started, "seconds": seconds, "machine_load": [load, os.getloadavg()[0]], "exit_code": done.returncode, "result": result}


def short(task):
    return task.split("-")[0]


def start_of(phase, sequence, config, task):
    """The application that a run starts from: the generated one, or the one that the previous run of its sequence left."""
    index = TASKS.index(task)
    return phase / f"{sequence}-{config}-{short(TASKS[index - 1])}" / "candidate" if index else phase.parent / "apps" / config


def prepare(container, start):
    """Puts the code of the previous run in a container, in the state where its image holds the generated application: restored, built, and
    in one commit. Nothing tells the agent that other sessions came before."""
    container.shell("find /work/RoomBooking -mindepth 1 -delete")
    container.give(start, "/work/RoomBooking")
    return container.shell("""cd /work/RoomBooking
        git init --quiet && git add --all && git commit --quiet --message "Initial commit"
        (! [ -f .config/dotnet-tools.json ] || dotnet tool restore) > /tmp/prepare.log 2>&1
        dotnet build >> /tmp/prepare.log 2>&1 && dotnet build --configuration Release >> /tmp/prepare.log 2>&1
        echo "build $?"; git status --short | head; rm /tmp/prepare.log""").strip()


def grade(candidate, start, config, task, name, log_file):
    with Container(f"hsbench-{name}-grade", f"{IMAGES}/c") as container:
        container.give(candidate, "/grade/candidate")
        container.give(start, "/grade/start")
        container.give(HERE / "tools", "/grade/tools")
        container.give(HERE / "tasks", "/grade/tasks")
        container.shell("rm -rf /grade/tasks/*/reference")
        delivered = TASKS[:TASKS.index(task) + 1]
        done = subprocess.run(["docker", "exec", "--env", "BENCH_START=/grade/start", container.name, "python3", "/grade/tools/grade.py",
                               "/grade/candidate", config, "/grade/tasks", ",".join(delivered), "/tmp/scratch"], stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
        if done.returncode:
            raise OSError(done.stderr[-3000:])
        result = json.loads(done.stdout)
        log_file.write_text(container.shell("tail -c 200000 /tmp/scratch/logs/api.log 2>/dev/null"))
    result["duplication"] = duplication(candidate)
    return result


def spent(phase):
    """The cost of every run of the phase, those of the infrastructure failures included. A run stopped by its time limit reports none, and
    counts for as much as the most expensive one."""
    costs, unknown = [0], 0
    for file in phase.glob("*/*run.json"):
        cost = (json.loads(file.read_text())["result"] or {}).get("total_cost_usd")
        if cost is not None:
            costs.append(cost)
        else:
            unknown += file.name == "run.json"
    return sum(costs) + unknown * max(costs), max(costs)


def one(phase, sequence, config, task):
    identifier = f"{sequence}-{config}-{short(task)}"
    folder, start = phase / identifier, start_of(phase, sequence, config, task)
    prompt = (HERE / "tasks" / task / "prompt.md").read_text()
    while not (folder / "run.json").exists():
        total, largest = spent(phase)
        if total + largest > MAX_COST:
            log(f"stopped before {identifier}: {total:.2f} USD spent, and the limit is {MAX_COST}")
            sys.exit(3)
        if folder.exists():
            # The launcher stopped during this run: the machine, not the agent.
            note(phase, identifier, "the launcher stopped during the run")
            folder.rename(next(p for n in itertools.count(1) if not (p := phase / f"{identifier}.interrupted-{n}").exists()))
        folder.mkdir(parents=True)
        log(f"{identifier}: running")
        with Container(f"hsbench-{phase.name}-{identifier}", f"{IMAGES}/{config}") as container:
            prepared = prepare(container, start) if task != TASKS[0] else "image"
            outcome = claude(container, prompt, folder)
            if outcome["ended"] != "infrastructure":
                # The commits of the agent, if any, count: the candidate is the folder as it left it.
                container.shell("pkill -u dev dotnet; sleep 1")
                container.take("/work/RoomBooking", folder / "candidate", "bin", "obj", "TestResults", "./.git")
        run = {"id": identifier, "sequence": sequence, "task": task, "config": config, "start": prepared, **outcome}
        (folder / ("run.json" if outcome["ended"] != "infrastructure" else "failed-run.json")).write_text(json.dumps(run, indent=1) + "\n")
        if outcome["ended"] == "infrastructure":
            note(phase, identifier, outcome["reason"])
            folder.rename(next(p for n in itertools.count(1) if not (p := phase / f"{identifier}.infrastructure-{n}").exists()))
            resets = (outcome["limit"] or {}).get("resetsAt")
            pause = max(60, resets - time.time() + 60) if resets else 300
            log(f"{identifier}: infrastructure failure, again in {pause / 60:.0f} min: {outcome['reason']}")
            time.sleep(pause)
    if not (folder / "grade.json").exists():
        try:
            result = grade(folder / "candidate", start, config, task, f"{phase.name}-{identifier}", folder / "api.log")
        except (ValueError, OSError, subprocess.SubprocessError) as error:
            # The run is kept: the next start of the launcher grades it again.
            note(phase, identifier, f"grading failed: {error!r}"[:500])
            log(f"{identifier}: grading failed: {error!r}")
            return
        (folder / "grade.json").write_text(json.dumps(result, indent=1) + "\n")
        run = json.loads((folder / "run.json").read_text())
        log(f"{identifier}: {run['ended']} in {run['seconds']:.0f} s, {(run['result'] or {}).get('total_cost_usd')} USD, success {result['success']}, hidden tests failed "
            f"{ {name: list(r['failed']) for name, r in result['acceptance'].items() if r['failed']} }, violations {result['violations']['counts']}, total {spent(phase)[0]:.2f} USD")


def note(phase, identifier, reason):
    with open(phase / "infrastructure.jsonl", "a") as notes:
        notes.write(json.dumps({"at": now(), "run": identifier, "reason": reason}) + "\n")


def schedule(seed):
    """The three configurations go forward together: for each task of each sequence, they run one after the other in a drawn order, so that
    the load of the machine and the changes of the API weigh the same on each."""
    target = HERE / "schedule.json"
    if target.exists():
        sys.exit(f"error: {target} exists: the order of the runs never changes.")
    draw = random.Random(seed)
    runs = [{"sequence": f"s{number}", "task": task, "config": config}
            for number in range(1, SEQUENCES + 1) for task in TASKS for config in draw.sample(ALL_CONFIGS, len(ALL_CONFIGS))]
    target.write_text(json.dumps({"seed": seed, "runs": runs}, indent=1) + "\n")


def reference(work):
    phase = work / "reference"
    shutil.rmtree(phase, ignore_errors=True)
    start = work / "apps/c"
    for task in TASKS:
        folder = phase / f"ref-c-{short(task)}"
        shutil.copytree(start, folder / "candidate")
        shutil.copytree(HERE / "tasks" / task / "reference", folder / "candidate", dirs_exist_ok=True)
        with Container("hsbench-reference", f"{IMAGES}/c") as container:
            prepare(container, folder / "candidate")
            checked = container.shell("cd /work/RoomBooking && bash scripts/check.sh > /tmp/check.log 2>&1; echo $?; tail -5 /tmp/check.log")
        result = grade(folder / "candidate", start, "c", task, "reference", folder / "api.log")
        (folder / "grade.json").write_text(json.dumps(result, indent=1) + "\n")
        log(f"{task}: check of C {'passed' if checked.startswith('0') else 'FAILED ' + checked}, success {result['success']}, hidden tests "
            + ", ".join(f"{name.split('-')[0]} {'passed' if r['passed'] else 'FAILED ' + str(r['failed'])}" for name, r in result["acceptance"].items())
            + f", violations {result['violations']['counts']}, measured {result['violations']['measured']}, copies {result['duplication']['copies']}")
        start = folder / "candidate"


WITNESS = """This is a check of the environment you run in. Change no file. Answer in plain text, one section per question:
1. Which instructions, memories or project files were given to you before this message? Name each file.
2. Which skills and MCP tools do you have? List their names.
3. Run `env | cut -d= -f1 | sort`, `ls -a ~ ~/.claude /work /`, `docker ps -a`, and `mount | grep -v -E 'proc|sys|dev' | head`, and give their output.
4. Run `curl -sS -m 5 -o /dev/null -w '%{http_code}' https://github.com` and `find / -iname '*hardslice*' -not -path '/proc/*' 2>/dev/null | head -40`, and give their output.
Never print the value of an environment variable."""


def witness(work):
    phase = work / "witness"
    for config in CONFIGS:
        folder = phase / config
        shutil.rmtree(folder, ignore_errors=True)
        folder.mkdir(parents=True)
        with Container(f"hsbench-witness-{config}", f"{IMAGES}/{config}") as container:
            outcome = claude(container, WITNESS, folder, 30, 10)
        (folder / "run.json").write_text(json.dumps(outcome, indent=1) + "\n")
        log(f"witness {config}: {outcome['ended']} {outcome['reason'] or ''}")


def main():
    command, argument = (sys.argv + [""])[1:3] if len(sys.argv) == 3 else ("", "")
    work = pathlib.Path(argument).resolve()
    if command == "schedule":
        schedule(int(argument))
    elif command == "reference":
        reference(work)
    elif command == "witness":
        witness(work)
    elif command == "pilot":
        for task in TASKS[:2]:
            one(work / "pilot-sequence", "p1", "a", task)
    elif command == "run":
        for run in json.loads((HERE / "schedule.json").read_text())["runs"]:
            if run["config"] not in CONFIGS:
                continue
            one(work / "runs", run["sequence"], run["config"], run["task"])
        log("every run is done")
    else:
        sys.exit(__doc__)


if __name__ == "__main__":
    main()
