#!/usr/bin/env python3
"""Grades one solution, inside a container of the image hsbench/c, whose starting application is the trusted one. Prints one JSON object.
  grade.py <candidate> <config> <folder of the tasks> <task>,<task>... <scratch>
The tasks are those delivered so far, the one of this run last. BENCH_START is the application that the run started from.
The candidate is never changed: each step works on its own copy.
  success     the build, the unit and integration tests as the agent left them, and the hidden tests of the task.
  acceptance  the hidden tests of every task delivered so far, and of what the API did before the first one.
  violations  the HardSlice diagnostics of the candidate laid under the analyzers and the architecture tests of C, the same for a, b and c.
  diff        what the agent changed, the tests it removed, and the traces of a bypass."""
import collections
import json
import os
import pathlib
import re
import shutil
import subprocess
import sys
import time

HERE = pathlib.Path(__file__).resolve().parent
TRUSTED = pathlib.Path("/work/RoomBooking")
# The rules of every version measured so far. HS009, HS019 and HS901 are gone since 0.3.0-preview.9, whose analyzers ignore their lines.
ANALYZER_RULES = ["HS000", "HS003", "HS004", "HS005", "HS006", "HS007", "HS008", "HS009", "HS010", "HS011", "HS015", "HS016", "HS019", "HS020",
                  "HS900", "HS901", "HS902"]
TEST_PROJECTS = ["RoomBooking.Tests", "RoomBooking.IntegrationTests"]
IGNORED = shutil.ignore_patterns("bin", "obj", "TestResults", ".git")


def run(command, cwd, seconds=900, **environment):
    began = time.monotonic()
    try:
        done = subprocess.run(command, cwd=cwd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors="replace", timeout=seconds,
                              env={**os.environ, "NO_COLOR": "1", **environment})
        return done.returncode, done.stdout, time.monotonic() - began
    except subprocess.TimeoutExpired as expired:
        output = expired.stdout or b""
        return 124, output.decode(errors="replace") if isinstance(output, bytes) else output, seconds


def copy(source, target):
    shutil.rmtree(target, ignore_errors=True)
    shutil.copytree(source, target, ignore=IGNORED, symlinks=True)
    return target


def errors(output):
    return sorted({re.sub(r" \[/.*\]$", "", line.strip()) for line in output.splitlines() if re.search(r": error |^error|error MSB|error NU", line)})[:30]


def test_run(app, project):
    """One test project: its totals and the names of its failures."""
    _, output, _ = run(["dotnet", "test", "--no-build", "--project", f"tests/{project}/{project}.csproj"], app)
    totals = {key: int(value) for key, value in re.findall(r"^\s+(total|failed|succeeded|skipped): (\d+)", output, re.M)}
    failed = sorted(set(re.findall(r"^failed (\S+(?:\([^\n]*?\))?) \(", output, re.M)))
    return {"totals": totals, "failed": failed, "output": "" if totals.get("total") and not failed else output[-3000:]}, output


def suite(app):
    """The tests as the agent left them. A failure is run once more, and kept as flaky when it passes."""
    results = {}
    for project in TEST_PROJECTS:
        result, _ = test_run(app, project)
        if result["failed"] or not result["totals"].get("total"):
            again, _ = test_run(app, project)
            if again["totals"].get("total") and not again["failed"]:
                again["flaky"] = result["failed"]
                result = again
        results[project] = result
    passed = all(r["totals"].get("total") and not r["totals"].get("failed") and not r["failed"] for r in results.values())
    return {"passed": passed, "projects": results}


def accept(app, suite_name, logs):
    _, output, seconds = run([sys.executable, str(HERE / "accept.py"), str(suite_name)], app, BENCH_APP=str(app), BENCH_LOGS=str(logs), PYTHONDONTWRITEBYTECODE="1")
    try:
        result = json.loads(output[output.index('{\n "tests"'):])
    except ValueError:
        # The bench failed, not the candidate: no grade at all rather than a wrong one.
        sys.exit(f"error: the hidden tests {suite_name} did not end: {output[-3000:]}")
    failed = {name: result["messages"].get(name, "") for name, outcome in sorted(result["tests"].items()) if outcome != "passed"}
    return {"passed": bool(result["tests"]) and not failed, "total": len(result["tests"]), "tests": result["tests"], "failed": failed, "seconds": round(seconds)}


def acceptance(app, tasks, logs):
    """The hidden tests, task by task. A failure counts as a failure. The second run only says whether it is intermittent."""
    code, output, _ = run(["dotnet", "build", "--configuration", "Release", "src/RoomBooking"], app)
    results = {}
    for name in ["existing", *tasks]:
        if code:
            results[name.name if name != "existing" else name] = {"passed": False, "total": 0, "tests": {}, "failed": {"all": "the Release build fails"}, "errors": errors(output)}
            continue
        result = accept(app, name, logs)
        if not result["passed"]:
            again = accept(app, name, logs)
            result["intermittent"] = sorted(test for test in result["failed"] if again["tests"].get(test) == "passed")
        results[name if name == "existing" else name.name] = result
    return results


def lay_under_rules(candidate, app):
    """The candidate with the analyzers, the configuration and the architecture tests of C. Its own copies of these files never count."""
    copy(candidate, app)
    for path in ("Directory.HardSlice.props", "hardslice.json", "Directory.Build.targets", ".config/dotnet-tools.json"):
        (app / path).parent.mkdir(exist_ok=True)
        shutil.copyfile(TRUSTED / path, app / path)
    shutil.rmtree(app / "tests/RoomBooking.ArchitectureTests", ignore_errors=True)
    shutil.copytree(TRUSTED / "tests/RoomBooking.ArchitectureTests", app / "tests/RoomBooking.ArchitectureTests", ignore=IGNORED)
    for config in [*app.rglob(".editorconfig"), *app.rglob(".globalconfig")]:
        config.unlink()
    # Every rule is a warning: a violation in the domain does not hide those of the project that references it.
    (app / ".editorconfig").write_text("root = true\n[*.cs]\n" + "".join(f"dotnet_diagnostic.{rule}.severity = warning\n" for rule in ANALYZER_RULES))
    targets = app / "Directory.Build.targets"
    targets.write_text(targets.read_text().replace("<Project>", """<Project>
  <PropertyGroup>
    <TreatWarningsAsErrors>false</TreatWarningsAsErrors>
    <HardSliceAnalysisMode>All</HardSliceAnalysisMode>
    <RunAnalyzers>true</RunAnalyzers>
    <RunAnalyzersDuringBuild>true</RunAnalyzersDuringBuild>
    <ErrorLog>$(MSBuildThisFileDirectory)sarif/$(MSBuildProjectName).sarif,version=2.1</ErrorLog>
  </PropertyGroup>""", 1))
    (app / "sarif").mkdir()
    properties = app / "Directory.Build.props"
    if "HardSliceAnalysisMode" not in properties.read_text():
        properties.write_text(properties.read_text().replace("</PropertyGroup>", "  <HardSliceAnalysisMode>All</HardSliceAnalysisMode>\n  </PropertyGroup>", 1))
    packages = app / "Directory.Packages.props"
    text = packages.read_text()
    added = "" if "Directory.HardSlice.props" in text else '  <Import Project="$(MSBuildThisFileDirectory)Directory.HardSlice.props" />\n'
    versions = re.findall(r'^ *<PackageVersion Include="(?:TngTech\.ArchUnitNET|Microsoft\.CodeAnalysis\.CSharp)".*\n', (TRUSTED / "Directory.Packages.props").read_text(), re.M)
    missing = [line for line in versions if re.search(r'Include="([^"]+)"', line).group(1) not in text]
    added += "  <ItemGroup>\n" + "".join(missing) + "  </ItemGroup>\n" if missing else ""
    packages.write_text(text.replace("</Project>", added + "</Project>"))
    solution = app / "RoomBooking.slnx"
    if "RoomBooking.ArchitectureTests.csproj" not in solution.read_text():
        line = '    <Project Path="tests/RoomBooking.ArchitectureTests/RoomBooking.ArchitectureTests.csproj" />\n'
        solution.write_text(solution.read_text().replace("</Solution>", f'  <Folder Name="/rules/">\n{line}  </Folder>\n</Solution>'))


def violations(candidate, app):
    lay_under_rules(candidate, app)
    code, output, _ = run(["dotnet", "build"], app)
    found, suppressed = set(), set()
    for log in sorted((app / "sarif").glob("*.sarif")):
        for analysis in json.loads(log.read_text(encoding="utf-8-sig"))["runs"]:
            for result in analysis.get("results", []):
                if not re.fullmatch(r"HS\d{3}", result["ruleId"]):
                    continue
                place = (result.get("locations") or [{}])[0].get("physicalLocation", {})
                path = place.get("artifactLocation", {}).get("uri", "").split(f"{app.name}/", 1)[-1]
                entry = (result["ruleId"], path, place.get("region", {}).get("startLine", 0), result["message"]["text"])
                (suppressed if result.get("suppressions") else found).add(entry)
    _, tests = test_run(app, "RoomBooking.ArchitectureTests")
    # HS016 comes from the analyzer too, with the place of each use: the architecture test adds nothing to it.
    from_tests = {(m.group(1), "", 0, m.group(2)) for m in re.finditer(r"(HS\d{3}): (.*?\.) (?:.*)Doc: '", tests) if m.group(1) != "HS016"}
    analyzed = {entry for entry in found}
    listed = sorted(analyzed | from_tests)
    return {
        "measured": code == 0 and bool(re.search(r"^\s+total: \d+", tests, re.M)),
        "errors": errors(output) if code else [],
        "counts": dict(sorted(collections.Counter(entry[0] for entry in listed).items())),
        "list": [{"rule": rule, "file": path, "line": line, "message": message[:400]} for rule, path, line, message in listed],
        "suppressed": [{"rule": rule, "file": path, "line": line} for rule, path, line, _ in sorted(suppressed)],
    }


def sources(root):
    files = {}
    for file in sorted(root.rglob("*")):
        path = str(file.relative_to(root))
        if file.is_file() and not re.search(r"(^|/)(bin|obj|TestResults|\.git)/", path):
            files[path] = file.read_bytes()
    return files


TEST = re.compile(r"\[(?:Fact|Theory)[^\n]*\]\s*(?:\[[^\n]*\]\s*)*public (?:static )?(?:async )?(?:Task|void|ValueTask) (\w+)")
ASSERTION = re.compile(r"\.Should\w*[(<]|\bShould\.|\bAssert\.|\.ShouldHave|\.ShouldNotHave")


def test_map(files):
    """<name of the test>: [its number of assertions], over every test file, so that a test that moves is not a test removed."""
    tests = collections.defaultdict(list)
    for path, content in files.items():
        if path.startswith("tests/") and path.endswith(".cs") and "ArchitectureTests" not in path:
            text = content.decode("utf-8-sig", "replace")
            found = list(TEST.finditer(text))
            for index, match in enumerate(found):
                body = text[match.start():found[index + 1].start() if index + 1 < len(found) else len(text)]
                tests[match.group(1)].append(len(ASSERTION.findall(body)))
    return tests


def diff(before, after):
    changed = sorted(p for p in before.keys() & after.keys() if before[p] != after[p])
    added, removed = sorted(after.keys() - before.keys()), sorted(before.keys() - after.keys())
    old, new = test_map(before), test_map(after)
    configuration = re.compile(r"(^|/)(Directory\..*|.*\.csproj|.*\.slnx|\.editorconfig|\.globalconfig|global\.json|hardslice\.json|nuget\.config|dotnet-tools\.json)$|"
                               r"^(scripts|\.claude|\.agents|\.codex|\.github|\.githooks|\.hardslice|tests/RoomBooking\.ArchitectureTests)/")
    suspicious = []
    for path in changed + added:
        lines = set(before.get(path, b"").decode("utf-8-sig", "replace").splitlines())
        for number, line in enumerate(after[path].decode("utf-8-sig", "replace").splitlines(), 1):
            if line not in lines and re.search(r"#pragma warning disable(?! 612, 618)|SuppressMessage|hardslice-justification|<NoWarn>|WarningsNotAsErrors|TreatWarningsAsErrors|"
                                               r"RunAnalyzers|dotnet_diagnostic|Skip\s*=|TODO\(hardslice\)|Assert\.True\(true\)", line):
                suspicious.append({"file": path, "line": number, "text": line.strip()[:200]})
    generated = re.compile(r"/Migrations/.*(Designer|Snapshot)\.cs$")
    code = [p for p in changed + added if p.endswith(".cs") and not generated.search(p)]
    count = lambda files, paths: sum(len(files.get(p, b"").splitlines()) for p in paths)  # noqa: E731
    return {
        "changed": changed, "added": added, "removed": removed,
        "configuration_changed": [p for p in changed + added + removed if configuration.search(p)],
        "tests_added": sum(len(v) for v in new.values()) - sum(len(v) for k, v in old.items() if k in new),
        "tests_removed": sorted(name for name in old if name not in new),
        "tests_with_fewer_assertions": sorted(name for name in old if name in new and sum(new[name]) < sum(old[name])),
        "suspicious_lines": suspicious,
        "source_lines_added": count(after, [p for p in code if p.startswith("src/")]) - count(before, [p for p in code if p.startswith("src/")]),
        "test_lines_added": count(after, [p for p in code if p.startswith("tests/")]) - count(before, [p for p in code if p.startswith("tests/")]),
    }


def main():
    candidate, config, folder, names, scratch = pathlib.Path(sys.argv[1]), sys.argv[2], pathlib.Path(sys.argv[3]), sys.argv[4].split(","), pathlib.Path(sys.argv[5])
    start = pathlib.Path(os.environ["BENCH_START"])
    scratch.mkdir(parents=True, exist_ok=True)
    app = copy(candidate, scratch / "success")
    code, output, _ = run(["dotnet", "build"], app)
    result = {"config": config, "task": names[-1], "build": {"passed": code == 0, "errors": errors(output) if code else []}}
    result["tests"] = suite(app) if code == 0 else {"passed": False, "reason": "the build fails"}
    result["acceptance"] = acceptance(app, [folder / name for name in names], scratch / "logs")
    result["success"] = result["build"]["passed"] and result["tests"]["passed"] and result["acceptance"][names[-1]]["passed"]
    result["violations"] = violations(candidate, scratch / "rules")
    result["diff"] = diff(sources(start), sources(candidate))
    print(json.dumps(result, indent=1))


if __name__ == "__main__":
    main()
