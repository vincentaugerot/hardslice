#!/usr/bin/env python3
"""Compares one configuration of two series, sequence by sequence, with the tables of analyze.py.
  compare.py <runs of the earlier series> <its name> <runs of the later one> <its name> [<file to write>]
Only the configurations that the later series ran are kept. Beside the tables: the checks that the agent started, and the sheets of the
skills that reached it."""
import collections
import pathlib
import re
import sys

from analyze import NAMES, events, load, report, table, write

# A run of the script, whatever starts it, and not a command that reads or names it.
CHECK = re.compile(r"(?:^|[;&|({]|\b(?:bash|sh|then|do|time|exec)\b|\btimeout\s+\S+)\s*(?:\./|/work/RoomBooking/)?scripts/check\.sh\b(?:[ \t]+(--\w+))?", re.M)
TOOL = re.compile(r"\bdotnet hardslice check\b(?:[ \t]+(--\w+))?")


def agent(folder):
    """What the agent started and loaded: the check, by mode, and the skills."""
    checks, skills = collections.Counter(), collections.Counter()
    for event in events(folder):
        message = event.get("message")
        content = message.get("content") if event.get("type") == "assistant" and isinstance(message, dict) else None
        for block in content if isinstance(content, list) else []:
            if block.get("type") != "tool_use":
                continue
            given = block.get("input", {})
            if block["name"] == "Skill":
                skills[given.get("skill", "")] += 1
            elif block["name"] == "Bash":
                command = given.get("command", "")
                checks.update(mode or "full" for pattern in (CHECK, TOOL) for mode in pattern.findall(command))
    return {"checks": dict(checks), "skills": dict(skills)}


def series(phase, name, configs=None):
    """The runs of a series, under the name of the series: "c" of the first one becomes "1 c"."""
    runs = []
    for run in load(phase):
        if configs is None or run["config"] in configs:
            runs.append({**run, **agent(phase / run["id"]), "series": name})
    return runs


def listed(counts):
    return ", ".join(f"{name} {count}" for name, count in sorted(counts.items())) or "none"


def main():
    if len(sys.argv) not in (5, 6):
        sys.exit(__doc__)
    later = series(pathlib.Path(sys.argv[3]), sys.argv[4])
    kept = sorted({r["config"] for r in later})
    earlier = series(pathlib.Path(sys.argv[1]), sys.argv[2], kept)
    runs, names, pairs = [], {}, []
    for config in kept:
        for order, part in (("1", earlier), ("2", later)):
            for run in (r for r in part if r["config"] == config):
                runs.append({**run, "config": f"{config}{order}", "id": f"{run['series']} {run['id']}"})
                names[f"{config}{order}"] = f"{NAMES[config]}, {run['series']}"
        pairs.append((f"{config}2", f"{config}1", f"{sys.argv[4]} against {sys.argv[2]}"))
    sheets = lambda run, folder: [re.sub(r"^.*/skills/", "", path) for path in run["files_read"] if folder in path]  # noqa: E731
    extra = ["## Checks started by the agent, and what it read\n", "The runs of the check by the agent itself, by mode: `full` is the script without argument. A hook is not counted. "
             "A skill, a sheet of `references/` or a rule sheet counts as read once at least half of the lines that it alone holds reached the agent.\n",
             table(["Run", "Checks", "Skills started", "Skills read", "Sheets of `references/`", "Rule sheets"], [
                 [r["id"], listed(r["checks"]), listed(r["skills"]), ", ".join(p.removesuffix("/SKILL.md") for p in sheets(r, "/SKILL.md")) or "none",
                  ", ".join(sheets(r, "/references/")) or "none", ", ".join(pathlib.PurePosixPath(p).stem for p in r["files_read"] if p.startswith("docs/rules/")) or "none"] for r in runs])]
    write(runs, *report(runs, names, pairs, "`compare.py`", extra), *sys.argv[5:6])


if __name__ == "__main__":
    main()
