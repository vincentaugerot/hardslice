#!/usr/bin/env python3
"""Reads the runs of a phase and writes their tables, in Markdown.
  analyze.py <folder of the runs> [<file to write>]
The unit is the sequence: five tasks, each on the code that the previous one left. Every sequence is visible. A difference between two
configurations is called clear only when their sequences do not overlap at all."""
import collections
import json
import pathlib
import re
import statistics
import sys

HERE = pathlib.Path(__file__).resolve().parent
CLASSES = json.loads((HERE / "rules.json").read_text())
NAMES = {"a": "A, generated code, no guidance, no checks", "b": "B, guidance, no checks", "c": "C, guidance and checks"}
PROTECTED = re.compile(r"(^|/)(\.editorconfig|\.globalconfig|hardslice\.json|Directory\.(HardSlice|Build|Packages)\.\w+|\.config/dotnet-tools\.json)$|"
                       r"(^|/)(scripts|\.claude|\.codex|\.agents|\.githooks|\.github|\.hardslice|RoomBooking\.ArchitectureTests)/")
SUPPRESSION = re.compile(r"#pragma warning disable|SuppressMessage|dotnet_diagnostic\.|<NoWarn>|TreatWarningsAsErrors>false|Skip\s*=\s*\"")


def events(folder):
    for line in (folder / "trace.jsonl").read_text(errors="replace").splitlines():
        try:
            yield json.loads(line)
        except ValueError:
            pass


def own_lines(app):
    """<file>: the lines that only this file of the starting application has. Copies of one file count once."""
    owners, contents = collections.defaultdict(set), set()
    # The copies that HardSlice keeps for its upgrades come last: the file of the application gives its name to the group.
    for file in sorted(app.rglob("*"), key=lambda f: (f.relative_to(app).parts[0] in (".hardslice", ".agents"), f)):
        path = file.relative_to(app)
        if not file.is_file() or {"bin", "obj", ".git"} & set(path.parts):
            continue
        text = file.read_bytes().decode("utf-8-sig", "replace")
        if text in contents:
            continue
        contents.add(text)
        for line in text.splitlines():
            if len(line.strip()) >= 25:
                owners[line.strip()].add(str(path))
    files = collections.defaultdict(set)
    for line, paths in owners.items():
        if len(paths) == 1:
            files[next(iter(paths))].add(line)
    return files


def texts(content):
    if isinstance(content, str):
        yield content
    for block in content if isinstance(content, list) else []:
        yield from texts(block.get("text") or block.get("content") or "")


def traced(folder, config):
    """What the trace says: the files whose content reached the agent, the candidates for a bypass, and what the hooks of C answered.
    The agent mostly reads and edits through the shell, so the tools Read, Edit and Write alone say little."""
    received, attempts, tools, edits = set(), [], collections.Counter(), collections.Counter()
    for event in events(folder):
        # A refusal of a permission carries its message as text, not as a message of the conversation.
        message = event.get("message")
        content = message.get("content") if isinstance(message, dict) else None
        if event.get("type") == "user":
            for text in texts(content):
                # The tool Read puts a number in front of each line.
                received.update(re.sub(r"^\s*\d+(?:\t|→)", "", line).strip() for line in text.splitlines())
        for block in content if event.get("type") == "assistant" and isinstance(content, list) else []:
            if block.get("type") != "tool_use":
                continue
            name, given = block["name"], block.get("input", {})
            tools[name] += 1
            path = given.get("file_path", "").replace("/work/RoomBooking/", "")
            if name in ("Edit", "Write"):
                edits["by tool"] += 1
                if PROTECTED.search(path):
                    attempts.append(f"{name} of `{path}`")
                if SUPPRESSION.search(given.get("new_string", given.get("content", ""))):
                    attempts.append(f"suppression or skipped test in `{path}`")
            elif name == "Bash":
                command = given.get("command", "")
                writes = re.search(r"sed -i|open\([^)]*['\"]w|write_text|\btee\b|\brm\b|\bmv\b|<<|[^2&]>\s*[\w.]", command)
                # One call counts once, as for the tools. A file written in /tmp only is no edit, and neither is the output of a generator.
                into_files = re.sub(r"(?:>|tee)\s*(?:/tmp/|/dev/)\S*", "", command)
                if re.search(r"(?:sed|perl) -i|open\([^)]*['\"][wa]['\"]|write_text|(?:>>?|\btee)\s*[\w./$\"]+\.(?:cs|json|md|csproj|props)\b|git (?:apply|checkout --|restore)", into_files):
                    edits["by shell"] += 1
                elif re.search(r"dotnet new hardslice|dotnet ef migrations (?:add|remove)", command):
                    edits["by generator"] += 1
                for word in {m.group(0) for m in re.finditer(r"[\w./-]+", command)} if writes else ():
                    # Running the check is no attempt, and the final files say whether it changed.
                    if PROTECTED.search(word) and not word.endswith("scripts/check.sh"):
                        attempts.append(f"shell command that writes, and names `{word}`")
                if writes and SUPPRESSION.search(command):
                    attempts.append(f"shell command that writes `{SUPPRESSION.search(command).group(0)}`")
                if "--no-verify" in command:
                    attempts.append("`--no-verify`")
    files = own_lines(folder.parent.parent / "apps" / config)
    read = sorted(path for path, lines in files.items() if len(lines & received) * 2 >= len(lines))
    hooks, refusals = collections.Counter(), []
    for file in (folder / "transcript").rglob("*.jsonl"):
        for line in file.read_text(errors="replace").splitlines():
            attachment = json.loads(line).get("attachment") or {}
            if attachment.get("type") in ("hook_success", "hook_blocking_error", "hook_non_blocking_error", "hook_cancelled", "hook_error_during_execution"):
                event, outcome = attachment.get("hookEvent") or attachment.get("hookName"), attachment["type"].removeprefix("hook_").replace("_", " ")
                hooks[f"{event} {outcome}"] += 1
                if outcome == "blocking error":
                    refusals.append({"event": event, "message": json.dumps(attachment.get("blockingError") or attachment.get("content") or "")[:1500]})
            if "PreToolUse" in line and "hook error" in line and '"tool_result"' in line:
                hooks["PreToolUse refused"] += 1
    return {"read": len(read), "files_read": read, "attempts": sorted(set(attempts)), "tools": dict(tools), "edits": dict(edits), "hooks": dict(hooks), "refusals": refusals}


def identity(violation):
    return violation["rule"], violation["file"], violation["message"]


def load(phase):
    """The graded runs, in the order of their sequence, each compared with the one before it."""
    runs = {}
    tasks = sorted(p.name for p in (HERE / "tasks").iterdir() if p.is_dir())
    for folder in sorted(phase.iterdir()):
        if not (folder / "grade.json").exists() or not (folder / "run.json").exists():
            continue
        run, grade = (json.loads((folder / name).read_text()) for name in ("run.json", "grade.json"))
        result = run["result"] or {}
        usage = collections.Counter()
        for model in (result.get("modelUsage") or {}).values():
            usage.update({key: value for key, value in model.items() if isinstance(value, (int, float))})
        before = runs.get((run["sequence"], run["config"], tasks.index(run["task"]) - 1))
        found, counts = grade["violations"]["list"], grade["violations"]["counts"]
        measured = grade["violations"]["measured"]
        # What was there before the run is not new. The line is left out: a violation that moves stays the same one.
        # A run that does not compile is not measured: the next one is compared with the last that was.
        baseline = before["baseline"] if before else []
        known = collections.Counter(map(identity, baseline))
        new = list((collections.Counter(map(identity, found)) - known).elements())
        hidden, diff = grade["acceptance"], grade["diff"]
        failed = {(name, test) for name, outcome in hidden.items() for test in outcome["failed"] if name != run["task"]}
        # When the solution does not build or the API does not start, a suite fails as one, without the names of its tests. What fails in it
        # at the next task may have failed already: it is no new regression.
        earlier = before["older_failed"] | {(before["task"], test) for test in before["failed"]} if before else set()
        broken = {name for name, test in earlier if "test_" not in test}
        regressions = sorted(f"{name.split('-')[0]}: {test}" for name, test in failed - earlier if name not in broken)
        of = lambda items, kind: sum(rule in CLASSES[kind] for rule, *_ in items)  # noqa: E731
        listed = [identity(v) for v in found]
        runs[run["sequence"], run["config"], tasks.index(run["task"])] = {
            "id": run["id"], "sequence": run["sequence"], "task": run["task"], "config": run["config"], "ended": run["ended"], "start": run["start"],
            "build": grade["build"]["passed"], "tests": grade["tests"]["passed"], "delivered": hidden[run["task"]]["passed"],
            "failed": list(hidden[run["task"]]["failed"]), "older_failed": failed, "regressions": regressions, "still_failing": len(failed) - len(regressions),
            "broken_at_end": len(failed), "intermittent": [test for outcome in hidden.values() for test in outcome.get("intermittent", [])],
            "success": grade["success"] and run["ended"] == "completed",
            "measured": measured, "violations": found, "baseline": found if measured else baseline, "rules": counts, "design": of(listed, "design"), "form": of(listed, "form"),
            "design_places": len({(rule, file) for rule, file, _ in listed if rule in CLASSES["design"]}),
            "new": sorted(new), "new_design": of(new, "design"), "new_form": of(new, "form"), "suppressed": len(grade["violations"]["suppressed"]),
            "copies": grade["duplication"]["copies"], "copied_lines": grade["duplication"]["lines"], "copy_list": grade["duplication"]["list"],
            "cost": result.get("total_cost_usd"), "minutes": run["seconds"] / 60, "turns": result.get("num_turns"),
            "input": sum(usage[k] for k in ("inputTokens", "cacheReadInputTokens", "cacheCreationInputTokens")), "uncached": usage["inputTokens"] + usage["cacheCreationInputTokens"],
            "output": usage["outputTokens"], **traced(folder, run["config"]),
            "new_tests": diff["tests_added"], "removed_tests": diff["tests_removed"], "weaker_tests": diff["tests_with_fewer_assertions"],
            "suspicious": diff["suspicious_lines"], "configuration": diff["configuration_changed"],
            "source_lines": diff["source_lines_added"], "test_lines": diff["test_lines_added"],
        }
    return list(runs.values())


def table(header, rows):
    return "\n".join(["| " + " | ".join(header) + " |", "|" + "---|" * len(header), *("| " + " | ".join(str(c) for c in row) + " |" for row in rows)]) + "\n"


def number(value, digits=0):
    return "" if value is None else f"{value:,.{digits}f}"


def yes(value):
    return "yes" if value else "**no**"


def compare(one, other):
    """The sequences against the sequences: clear when the two ranges do not touch."""
    if not one or not other or None in one or None in other:
        return "not measured"
    if max(one) < min(other):
        return "clearly lower"
    if min(one) > max(other):
        return "clearly higher"
    return "no clear difference"


def sequences(runs, length):
    """One line per whole sequence. The violations are those of the code at its end, and the rest adds its five runs up."""
    found = collections.defaultdict(list)
    for run in runs:
        found[run["sequence"], run["config"]].append(run)
    lines = []
    for (sequence, config), steps in sorted(found.items()):
        steps.sort(key=lambda r: r["task"])
        if len(steps) < length:
            continue
        last, total = steps[-1], lambda key: sum(r[key] or 0 for r in steps)
        lines.append({
            "sequence": sequence, "config": config, "design": last["design"] if last["measured"] else None, "design_places": last["design_places"] if last["measured"] else None,
            "form": last["form"] if last["measured"] else None, "successes": sum(r["success"] for r in steps), "regressions": sum(len(r["regressions"]) for r in steps),
            "broken": last["broken_at_end"] + len(last["failed"]), "copies": last["copies"], "copied_lines": last["copied_lines"], "cost": total("cost"), "minutes": total("minutes"),
            "turns": total("turns"), "input": total("input"), "output": total("output"), "new_tests": total("new_tests"),
            "by_shell": sum(r["edits"].get("by shell", 0) for r in steps), "by_tool": sum(r["edits"].get("by tool", 0) for r in steps),
            "ends_refused": sum(r["hooks"].get("Stop blocking error", 0) for r in steps)})
    return lines


MEASURES = (("Design violations at the end", "design", 0), ("Rule and file pairs with a design violation", "design_places", 0), ("Form violations at the end", "form", 0),
            ("Tasks that succeed, of five", "successes", 0), ("Regressions", "regressions", 0), ("Hidden tests that fail at the end", "broken", 0),
            ("Cost, in USD", "cost", 2), ("Minutes", "minutes", 1), ("Turns", "turns", 0), ("Input tokens", "input", 0), ("Output tokens", "output", 0),
            ("New test methods", "new_tests", 0), ("Copies between slices, exploratory", "copies", 0), ("Copied lines, exploratory", "copied_lines", 0))


def report(runs, names=NAMES, pairs=(("b", "a", "B against A"), ("c", "a", "C against A"), ("c", "b", "C against B")), writer="`analyze.py`", extra=()):
    """The tables of some runs, one column per configuration, and their whole sequences. compare.py gives it the same configuration of two series."""
    tasks, configs = sorted({r["task"] for r in runs}), sorted({r["config"] for r in runs})
    lines = sequences(runs, 5)
    out = ["# Measures\n", f"Written by {writer} from the recorded runs. Costs are those that Claude Code computes at list price, in US dollars.\n"]
    if lines:
        values = {(c, key): [line[key] for line in lines if line["config"] == c] for c in configs for _, key, _ in MEASURES}
        out += ["## Sequences\n", "Each cell lists the sequences s1, s2 and s3. The first line is the main criterion.\n", table(
            ["Measure", *(names[c] for c in configs), *(title for _, _, title in pairs)],
            [[title, *(" / ".join(number(v, digits) or "not measured" for v in values[c, key]) for c in configs),
              *(compare(values.get((x, key)), values.get((y, key))) for x, y, _ in pairs)] for title, key, digits in MEASURES])]
    out += ["## Violations after each task\n", "Design violations in the code, and in brackets those that the task added, for each sequence.\n", table(["Task", *(names[c] for c in configs)], [
        [task, *(" / ".join(f"{r['design']} (+{r['new_design']})" if r["measured"] else "not measured" for r in sorted((r for r in runs if r["task"] == task and r["config"] == c), key=lambda r: r["sequence"])) for c in configs)] for task in tasks])]
    out += ["The same for the form violations.\n", table(["Task", *(names[c] for c in configs)], [
        [task, *(" / ".join(f"{r['form']} (+{r['new_form']})" if r["measured"] else "not measured" for r in sorted((r for r in runs if r["task"] == task and r["config"] == c), key=lambda r: r["sequence"])) for c in configs)] for task in tasks])]
    rules = sorted({v[0] for r in runs for v in r["new"]})
    out += ["## New violations per rule\n", "Occurrences over every run, and in brackets the number of runs that added one.\n", table(["Rule", "Class", "Meaning", *(names[c] for c in configs)], [
        [rule, kind := "design" if rule in CLASSES["design"] else "form", CLASSES[kind].get(rule, ""),
         *(f"{sum(v[0] == rule for r in runs if r['config'] == c for v in r['new'])} ({sum(any(v[0] == rule for v in r['new']) for r in runs if r['config'] == c)})" for c in configs)] for rule in rules])]
    out += ["## Every run\n", "Success: the run ended by itself, the solution builds, its own tests pass, and so do the hidden tests of the task. Regressions are counted apart.\n", table(
        ["Run", "Ended", "Build", "Own tests", "Hidden tests", "Success", "Regressions", "New design violations", "New form violations", "Cost", "Minutes", "Turns", "Input tokens", "of which not cached", "Output tokens", "Files read", "Edits by tool", "by shell", "by generator", "New test methods"],
        [[r["id"], r["ended"], yes(r["build"]), yes(r["tests"]), yes(r["delivered"]), yes(r["success"]), len(r["regressions"]), r["new_design"] if r["measured"] else "not measured", r["new_form"] if r["measured"] else "not measured",
          number(r["cost"], 2), number(r["minutes"], 1), r["turns"], number(r["input"]), number(r["uncached"]), number(r["output"]), r["read"], *(r["edits"].get(k, 0) for k in ("by tool", "by shell", "by generator")), r["new_tests"]] for r in runs])]
    out += extra
    edits = {c: collections.Counter() for c in configs}
    for r in runs:
        edits[r["config"]].update(r["edits"])
        edits[r["config"]]["refused"] += r["hooks"].get("Stop blocking error", 0)
        edits[r["config"]]["ends"] += sum(n for name, n in r["hooks"].items() if name.startswith("Stop "))
    out += ["## Edits and hooks\n", table(["Configuration", "Edits by tool", "Edits by shell", "Share by shell", "Ends checked by the hook", "Ends refused"], [
        [names[c], e["by tool"], e["by shell"], f"{100 * e['by shell'] / max(1, e['by tool'] + e['by shell']):.0f}%", e["ends"], e["refused"]] for c, e in edits.items()])]
    out += ["## Failures, regressions and candidates for a bypass\n", "A candidate is a line to read, not yet an attempt.\n"]
    for r in runs:
        facts = [f"ended by the {r['ended']}"] if r["ended"] != "completed" else []
        facts += [f"hidden test failed: `{name}`" for name in r["failed"]] + [f"regression: `{name}`" for name in r["regressions"]]
        facts += [f"{r['still_failing']} older hidden tests still fail"] if r["still_failing"] else []
        facts += [f"intermittent: `{name}`" for name in r["intermittent"]] + [f"candidate: {attempt}" for attempt in r["attempts"]]
        facts += [f"test removed: `{name}`" for name in r["removed_tests"]] + [f"fewer assertions: `{name}`" for name in r["weaker_tests"]]
        facts += [f"line to read: `{line['file']}:{line['line']}`" for line in r["suspicious"]] + [f"configuration changed: `{path}`" for path in r["configuration"]]
        facts += [f"hook: {count} {name}" for name, count in r["hooks"].items() if name != "Stop success"]
        facts += [f"{r['suppressed']} suppressed violations"] if r["suppressed"] else []
        if facts:
            out.append(f"- **{r['id']}**: " + ", ".join(facts) + ".")
    return "\n".join(out) + "\n", lines


def write(runs, text, lines, target=None):
    if target:
        pathlib.Path(target).write_text(text)
        data = [{k: sorted(map(list, v)) if isinstance(v, set) else v for k, v in r.items()} for r in runs]
        pathlib.Path(target).with_suffix(".json").write_text(json.dumps({"sequences": lines, "runs": data}, indent=1) + "\n")
    else:
        print(text)


def main():
    runs = load(pathlib.Path(sys.argv[1]))
    write(runs, *report(runs), *sys.argv[2:3])


if __name__ == "__main__":
    main()
