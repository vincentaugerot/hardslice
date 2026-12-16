#!/usr/bin/env python3
"""The production code that two slices have in common. An exploratory measure: no rule of HardSlice forbids it.
  duplication.py <solution>       prints one JSON object
The tool is jscpd: at least 40 tokens and 5 lines that are the same, comments left out (mode weak). Its default, 50 tokens, misses the one copy
that was read by hand in the pilot, and 40 finds nothing in the starting application. A slice is a folder of src/RoomBooking/Features/<Module>/, and the files of <Module> itself count as one more. Only a copy between two of them counts.
The using and namespace lines are blanked first, since every file repeats them."""
import json
import pathlib
import re
import shutil
import subprocess
import sys
import tempfile

IMAGE = "hsbench/duplication"


def unit(path):
    parts = pathlib.PurePosixPath(path).parts
    return "/".join(parts[:2]) if len(parts) > 2 else "/".join(parts[:-1])


def duplication(solution):
    features = pathlib.Path(solution) / "src/RoomBooking/Features"
    with tempfile.TemporaryDirectory(prefix="hsbench-") as folder:
        root = pathlib.Path(folder)
        for file in features.rglob("*.cs"):
            target = root / "code" / file.relative_to(features)
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_text(re.sub(r"^(?:global )?(?:using [\w.= ]+|namespace [\w.]+);[ \t]*$", "", file.read_text(encoding="utf-8-sig"), flags=re.M))
        (root / "report").mkdir()
        root.chmod(0o755)
        subprocess.run(["docker", "run", "--rm", "--network", "none", "--volume", f"{root}:/work", "--workdir", "/work/code", IMAGE, "jscpd", "--min-tokens", "40", "--min-lines", "5",
                        "--mode", "weak", "--format", "csharp", "--reporters", "json", "--output", "/work/report", "--silent", "."], check=True, stdout=subprocess.DEVNULL)
        report = json.loads((root / "report/jscpd-report.json").read_text())
    copies = []
    for clone in report["duplicates"]:
        one, other = clone["firstFile"], clone["secondFile"]
        if unit(one["name"]) != unit(other["name"]):
            copies.append({"lines": clone["lines"], "one": f"{one['name']}:{one['start']}", "other": f"{other['name']}:{other['start']}"})
    return {"copies": len(copies), "lines": sum(c["lines"] for c in copies), "list": copies}


if __name__ == "__main__":
    print(json.dumps(duplication(sys.argv[1]), indent=1))
