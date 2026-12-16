#!/usr/bin/env python3
"""Builds the starting applications of configurations A and B from C, the solution as hardslice-api generates it.

  make.py <c> <out>    writes <out>/a and <out>/b from the generated solution <c>, and the record of every removal:
                       bench/configs/a.diff and b.diff (the unified diff of the files that stay) and removals.md (the files removed).

Every edit below must match: an edit that changes nothing fails, so a new template version cannot pass here unnoticed. The C# code of the
three configurations is the same, token for token: only comments change, and one message of an exception that names a skill. The script
proves it, then searches A and B for what must be gone.
"""
import difflib
import pathlib
import re
import shutil
import sys

HERE = pathlib.Path(__file__).resolve().parent

# What enforces the rules: absent from A and B.
ENFORCEMENT = [
    "Directory.HardSlice.props", "hardslice.json", ".editorconfig", ".claude/settings.json", ".codex", ".githooks", ".github",
    ".hardslice", "scripts", "tests/RoomBooking.ArchitectureTests",
]
# The adapters of the other agents, which Claude Code never reads.
OTHER_AGENTS = ["GEMINI.md", ".agents"]
# What B keeps and A does not.
GUIDANCE = ["AGENTS.md", ".claude", "docs/rules", "Directory.Build.targets"]
# Guidance of B about a tool that B does not have: how to read and fix a diagnostic, how to justify a suppression, how to repair hardslice.json.
GUIDANCE_ABOUT_TOOLS = [".claude/skills/fix-architecture-violation", "docs/rules/HS000.md", "docs/rules/HS900.md"]

# A comment block of A is removed whole when it names HardSlice or one of the notions that the rules are about. The others stay.
REVEALING = re.compile(
    r"hardslice|\bHS\d{3}\b|AGENTS|\bskills?\b|docs/rules|\bslices?\b|\baggregates?\b|\bdomain\b|\bentit(y|ies)\b|\bmodules?\b|"
    r"\bendpoints?\b|\bhandlers?\b|\bvalidators?\b|\bIMediator\b|\btrack(s|ed|ing)?\b|\bclock\b|TimeProvider|\bafter-commit\b|"
    r"\breactions?\b|\bquer(y|ies)\b|\bcommands?\b|TypedResults|\bmust\b|\bnever\b|\brules?\b", re.I)


class Tree:
    def __init__(self, root):
        self.root = root

    def edit(self, path, *edits):
        file = self.root / path
        text = file.read_text(encoding="utf-8-sig")
        for pattern, replacement in edits:
            text, count = re.subn(pattern, replacement, text, flags=re.M)
            if not count:
                sys.exit(f"error: {path}: nothing matches {pattern!r}")
        file.write_text(text, encoding="utf-8")

    def remove(self, *paths):
        for path in paths:
            target = self.root / path
            if target.is_dir():
                shutil.rmtree(target)
            else:
                target.unlink()


def both(tree):
    """The build without the analyzers, the tool and the architecture tests."""
    tree.remove(*ENFORCEMENT, *OTHER_AGENTS)
    tree.edit("RoomBooking.slnx", (r"^.*ArchitectureTests.*\n", ""))
    tree.edit("Directory.Build.props",
              (r"^ *<!-- Every HardSlice rule.*\n *<HardSliceAnalysisMode>.*\n", ""), (r" Not a HardSlice rule\.", ""))
    tree.edit("Directory.Packages.props",
              (r"\n *The import brings HardSlice\.Analyzers, from a protected file: keep it\. -->\n *<Import .*\n", " -->\n"),
              (r"^ *<!-- Apache-2\.0\. Loads the compiled.*\n.*ArchUnitNET.*\n *<!-- MIT\. Parses the test sources.*\n.*CodeAnalysis\.CSharp.*\n", ""))
    tree.edit(".config/dotnet-tools.json", (r"\},\n *\"hardslice\.tool\": \{[\s\S]*?\n    \}", "}"))
    tree.edit("docs/deploying.md",
              (r", `Directory\.HardSlice\.props`", ""), (r", `hardslice\.json` and `\.editorconfig`\. The analyzers of HardSlice run as in the check: a violation fails the image too\.", "."),
              (r"whose check passed once it waits for the CI of the commit, `\.github/workflows/hardslice\.yml`: on", "whose CI passed once it waits for the CI of the commit: on"),
              (r"an environment of its own for the check,", "an environment of its own for the CI,"), (r"The check fails, and the host", "The CI fails, and the host"),
              (r"reverts it: the check passes", "reverts it: the CI passes"),
              (r"^The commit that fails is written and pushed by a human.*\n\n", ""),
              (r"^- The build after each edit, `dotnet hardslice check --build`.*\n", ""), (r"Two protections of the template keep that start out of the way:", "One protection keeps that start out of the way:"))
    tree.edit("Dockerfile",
              (r"The SDK builds the solution in Release, with the analyzers.*\n", "The SDK builds the solution in Release.\n"),
              (r"the Directory\.\* files, hardslice\.json and \.editorconfig at the root,", "and the Directory.* files at the root,"))
    tree.edit(".dockerignore", (r"^\.(hardslice|agents|codex|github|githooks)/\n", ""), (r"^scripts/\n", ""))


def without_comments(text):
    """The C# text without its comments, and the spans of its comment blocks: consecutive // lines, or the // at the end of a line."""
    spans, kept, index, length = [], [], 0, len(text)
    while index < length:
        raw = re.compile(r'\$*("{3,})').match(text, index)
        if raw:
            end = text.index(raw.group(1), raw.end()) + len(raw.group(1))
            while end < length and text[end] == '"':
                end += 1
        elif (verbatim := re.compile(r'(\$@|@\$|@)"').match(text, index)):
            end = verbatim.end()
            while True:
                end = text.index('"', end) + 1
                if text[end:end + 1] != '"':
                    break
                end += 1
        elif text[index] == '"':
            end = re.compile(r'"(\\.|[^"\\])*"').match(text, index).end()
        elif (char := re.compile(r"'(\\.[^']*|[^'\\])'").match(text, index)):
            end = char.end()
        elif text.startswith("//", index):
            end = text.find("\n", index)
            end = length if end < 0 else end
            spans.append((index, end))
            index = end
            continue
        else:
            end = index + 1
        kept.append(text[index:end])
        index = end
    return "".join(kept), spans


def tokens(text):
    return re.sub(r"\s+", "", without_comments(text)[0])


def strip_revealing_comments(tree):
    removed = kept = 0
    for file in sorted([*tree.root.glob("src/**/*.cs"), *tree.root.glob("tests/**/*.cs")]):
        raw = file.read_bytes().decode("utf-8")
        text = raw
        blocks = []
        for start, end in without_comments(text)[1]:
            alone = text[text.rfind("\n", 0, start) + 1:start].strip("﻿ \t") == ""
            if blocks and alone and blocks[-1][2] and text[blocks[-1][1]:start].strip() == "" and text[blocks[-1][1]:start].count("\n") == 1:
                blocks[-1][1] = end
            else:
                blocks.append([start, end, alone])
        for start, end, alone in reversed(blocks):
            lines = text[start:end].count("\n") + 1
            if not REVEALING.search(text[start:end]):
                kept += lines
                continue
            removed += lines
            if alone:
                start = text.rfind("\n", 0, start) + 1
                end = min(end + 1, len(text))
            else:
                start = len(text[:start].rstrip(" \t"))
            text = text[:start] + text[end:]
        if text != raw:
            file.write_bytes(text.encode("utf-8"))
    return removed, kept


def make_a(tree):
    both(tree)
    tree.remove(*GUIDANCE)
    tree.edit(".dockerignore", (r"^\.claude/\n", ""))
    tree.edit(".gitignore", (r"\n# The personal settings that Claude Code writes.*\n\.claude/settings\.local\.json\n", ""))
    tree.edit("docs/deploying.md", (r", `Directory\.Build\.targets`", ""), (r" \(`docs/rules/HS015\.md`\)", ""))
    tree.edit("Directory.Packages.props", (r" \(docs/rules/HS010\.md\)", ""))
    tree.edit("src/RoomBooking.Domain/RoomBooking.Domain.csproj", (r"\n *<!-- The domain depends on nothing.*-->\n", ""))
    tree.edit("src/RoomBooking/Shared/Persistence/AppDbContext.cs", (r" Map a state of the root in its configuration, as the add-aggregate skill says\.", " Map a state of the root in its configuration."))
    return strip_revealing_comments(tree)


BUILD_AND_TEST = "dotnet build\n{0}dotnet test"


def make_b(tree):
    both(tree)
    tree.remove(*GUIDANCE_ABOUT_TOOLS)
    # Directory.Build.targets keeps what the item templates read, and loses the inputs of HS014 and the build mode of the hooks.
    tree.edit("Directory.Build.targets",
              (r"\n *<!-- The prefix of the routes of the modules,[\s\S]*?</PropertyGroup>\n", ""),
              (r"\n *<!-- HardSliceCheck=build:[\s\S]*?</PropertyGroup>\n", ""),
              (r"\n *<!-- Read evaluated Compile items[\s\S]*?</Target>\n", ""))
    tree.edit("src/RoomBooking.Domain/IEntity.cs", (r"^// HardSlice recognizes entities by this contract only.*\n", ""))
    tree.edit("src/RoomBooking/Shared/Messaging/Requests.cs", (r"the pipeline behaviors and the architecture tests tell them apart", "the pipeline behaviors tell them apart"))
    tree.edit("src/RoomBooking/Shared/Http/RateLimitingServiceCollectionExtensions.cs", (r", the prefix of routes\.prefix in hardslice\.json,", ","))
    tree.edit(
        "AGENTS.md",
        (r" HardSlice enforces this architecture at build time: a violation fails .*$", " These rules, named HS001 to HS902, are the architecture of the solution."),
        (r"^\| `tests/RoomBooking\.ArchitectureTests/` .*\n", ""), (r"^\| `hardslice\.json` .*\n", ""), (r"^\| `\.editorconfig` .*\n", ""),
        (r"One sheet per HardSlice rule", "One sheet per rule"),
        (r"^(\| `Directory\.Build\.props` \| Build settings of every project), .*$", r"\1. |"),
        (r"^(\| `Directory\.Build\.targets` \| )Supplies each test project's compilation symbols and compiled source paths to HS014, and the module files", r"\1Supplies the module files"),
        (r" Under `HardSliceCheck=build`, the build after an edit, it skips the OpenAPI document written at build time\.", ""),
        (r"(`dotnet-ef` at the version of EF Core), and `dotnet hardslice` at the version of `HardSlice\.Analyzers`\.", r"\1."),
        (r", which `hardslice\.json` allows and the template leaves empty\.", ", which the template leaves empty."),
        (r", in the folders `hardslice\.json` allows, and never", ", in the folders `Messaging`, `Persistence`, `Behaviors`, `Http` and `Monitoring`, and never"),
        (r"Never weaken a rule to make the build pass", "Never work around a rule"),
        (r"markers: the check fails while one is left\.", "markers: leave none."),
        (r"After a first build or check:", "After a first build:"),
        (r" Running the API is never a substitute for the check script\.", " Running the API is never a substitute for the tests."),
        (r"^bash scripts/check\.sh .*\npwsh scripts/check\.ps1 .*$", "dotnet build\ndotnet test"),
        (r"^Both scripts restore the local tools, then run `dotnet hardslice check`.*$",
         "The integration tests need a Docker-compatible container runtime. No `TODO(hardslice):` marker is left in `src/` or `tests/`."),
        (r"\*\*You are not done until the check script exits 0\.\*\* Do not hand back, report success or commit while it fails\. If it cannot pass",
         "**You are not done until the solution builds and its tests pass.** Do not hand back, report success or commit while they fail. If they cannot pass"),
        (r"^Once a human turns it on in their clone, .*\n\n", ""),
        (r"^Codex reads this file only\. Each other agent[\s\S]*?which reads this file and `GEMINI\.md` too\.$", "Claude Code also reads `.claude/CLAUDE.md`, which imports this file."),
        (r"^Skills, in `\.claude/skills/` and their copies in `\.agents/skills/`, which every agent reads:", "Skills, in `.claude/skills/`:"),
        (r"; `fix-architecture-violation` fixes a HardSlice failure from the sheet of its rule\. Each runs the check\.", ". Each builds the solution and runs its tests."),
        (r"^Hooks: Claude Code .*\n\n", ""),
        (r"^## Fixing a HardSlice failure\n[\s\S]*?(?=^## Forbidden)", ""),
        (r"^Fix the code, never the rule\. Never make a HardSlice diagnostic or an architecture test pass by:$", "Follow the rule, never its letter alone. Never use:"),
        (r"^- (suppressing it|lowering its severity|editing `\.editorconfig`|turning analyzers off|removing, editing or downgrading|deleting, skipping or editing tests in|changing `HardSliceGetTestInputs`).*\n", ""),
        (r"^- any other workaround listed in the rule sheets of `docs/rules/`, such as", "- any other workaround, such as"),
        (r"^Protected files: [\s\S]*\Z", "A package of the application: add its version to `Directory.Packages.props` and its `PackageReference` to the project that uses it.\n"))
    tree.edit(".claude/CLAUDE.md",
              (r"^- Hooks: [\s\S]*?(?=^- Skills:)", ""))
    tree.edit(".gitignore", (r", such as the commands it may run\.", "."))
    for skill in sorted(tree.root.glob(".claude/skills/*/SKILL.md")):
        path = str(skill.relative_to(tree.root))
        text = skill.read_text(encoding="utf-8")
        text = re.sub(r"( *)bash scripts/check\.sh .*\n *pwsh scripts/check\.ps1 .*", lambda match: match.group(1) + BUILD_AND_TEST.format(match.group(1)), text)
        text = re.sub(r"^- Suppress a HardSlice diagnostic, lower.*\n?", "", text, flags=re.M)
        text = re.sub(r"^- Create, edit or delete a protected file: .*\n?", "", text, flags=re.M)
        text = text.replace("These are the workarounds of [Forbidden](../../../AGENTS.md#forbidden); if the check cannot pass without one, stop and explain the conflict instead.",
                            "These are workarounds of the rules; if the task cannot be done without one, stop and explain the conflict instead.")
        for old, new in [
            ("Run the check, and fix the code until it exits 0", "Build the solution and run its tests, and fix the code until they pass"),
            ("then runs the check", "then builds the solution and runs its tests"), ("then running the check", "then building the solution and running its tests"),
            ("Then run the check", "Then build the solution and run its tests"), ("then run the check", "then build the solution and run its tests"), ("run the check and stop there", "build the solution, run its tests and stop there"),
            ("cannot build the model and the check fails", "cannot build the model and the tests fail"),
            ("so that a new command without declaration fails the check", "so that a new command without declaration fails the tests"),
            ("HS020 fails the build of", "HS020 forbids"), ("or HS004 fails the build, which also refuses an endpoint for it", "as HS004 asks, which also refuses an endpoint for it"),
            ("HS008 then knows no owner for the child and reports nothing on it: hold", "Hold"),
            ("HS006 reports a write or a tracked read in a condition", "HS006 forbids a write or a tracked read in a condition"),
            (" A HardSlice diagnostic names its rule and its sheet in `docs/rules/`: apply the first fix of the sheet that matches.", " Each rule has its sheet in `docs/rules/`."),
            ("this HardSlice solution", "this solution"),
            ("Use when a message names `Skill: extract-to-domain` (HS007, HS016), when a slice", "Use when a slice"),
            ("1. Read the message: HS016 names the type of your slice and the type of the other slice it uses; HS007 names the entity and the member written from outside. When HS016 says that a handler, a validator or an endpoint is accessible outside the assembly,",
             "1. Find the type of your slice and the type of the other slice it uses (HS016), or the entity and the member written from outside (HS007). When a handler, a validator or an endpoint is accessible outside the assembly,"),
            ("HS006 cannot see such a read", "such a read escapes HS006"),
            (" A maintainer may instead declare the type of the package in the list `externalEffects` of the configuration of HardSlice, `\"Chassis.Email.IEmailTransport, Chassis.Email\"`, which HS020 then treats as a port, itself and what implements it: that file is protected, listed in [Forbidden](../../../AGENTS.md#forbidden), and its change is the maintainer's, never yours.", ""),
        ]:
            text = text.replace(old, new)
        skill.write_text(text, encoding="utf-8")
    dropped = re.compile(r"^## (Diagnostic|Skill|What the rule does not detect|Forbidden workarounds|Architecture test|How (?!to fix)[^\n]*)\n[\s\S]*?(?=^## |\Z)", re.M)
    for sheet in sorted(tree.root.glob("docs/rules/*.md")):
        text = sheet.read_text(encoding="utf-8")
        text = dropped.sub("", text)
        text = re.sub(r"^Severity: .*\n\n", "", text, flags=re.M)
        text = re.sub(r"(?:^\d+\. (?:Then )?[Rr]un the check script[^\n]*\n)|(?:^Then run the check script[^\n]*\n)", "", text, flags=re.M)
        text = re.sub(r"(HS\d{3}) reports", r"\1 forbids", text)
        # A sentence about what the analyzers read, or about hardslice.json, says nothing to an agent without them.
        lines = []
        fenced = False
        for line in text.split("\n"):
            fenced ^= line.lstrip().startswith("```")
            if fenced or not re.search(r"hardslice\.json|analyzers?\b|diagnostic|analysis mode|HS900", line):
                lines.append(line)
                continue
            marker = re.match(r"^(\s*(?:[-*]|\d+\.)?\s*)", line).group(1)
            sentences = re.split(r"(?<=[.:])\s+(?=[A-Z`])", line[len(marker):])
            rest = " ".join(s for s in sentences if not re.search(r"hardslice\.json|analyzers?\b|diagnostic|analysis mode|HS900", s))
            if rest:
                lines.append(marker + rest)
        text = re.sub(r"\n{3,}", "\n\n", "\n".join(lines))
        text = re.sub(r"\b(is|are) (always |still |also )?reported\b", r"\1 forbidden", text).replace("Reported on", "Concerned")
        sheet.write_text(text.rstrip("\n") + "\n", encoding="utf-8")


def files(root):
    return {str(f.relative_to(root)) for f in root.rglob("*") if f.is_file()}


def record(c, tree, name):
    before, after = files(c), files(tree.root)
    lines = []
    for path in sorted(before & after):
        old, new = (c / path).read_text(encoding="utf-8"), (tree.root / path).read_text(encoding="utf-8")
        if old != new:
            lines.extend(difflib.unified_diff(old.splitlines(True), new.splitlines(True), f"c/{path}", f"{name}/{path}", n=0))
    (HERE / f"{name}.diff").write_text("".join(line if line.endswith("\n") else line + "\n" for line in lines), encoding="utf-8")
    return sorted(before - after), sum(line.startswith("-") and not line.startswith("---") for line in lines)


def check(c, tree, forbidden, name):
    traces = [f"{file.relative_to(tree.root)}:{number}: {line[max(0, found.start() - 80):found.end() + 60].strip()}"
              for file in sorted(tree.root.rglob("*")) if file.is_file()
              for number, line in enumerate(file.read_text(encoding="utf-8-sig").splitlines(), 1) if (found := forbidden.search(line))]
    if traces:
        sys.exit(f"error: {name} still holds traces:\n" + "\n".join(traces))
    for file in sorted([*tree.root.glob("src/**/*.cs"), *tree.root.glob("tests/**/*.cs")]):
        path = file.relative_to(tree.root)
        old, new = tokens((c / path).read_text(encoding="utf-8-sig")), tokens(file.read_text(encoding="utf-8-sig"))
        if old != new and old.replace(",astheadd-aggregateskillsays", "") != new:
            sys.exit(f"error: {name}: the code of {path} differs from C.")


def main():
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    c, out = pathlib.Path(sys.argv[1]).resolve(), pathlib.Path(sys.argv[2]).resolve()
    trees = {}
    for name in ("a", "b"):
        shutil.rmtree(out / name, ignore_errors=True)
        shutil.copytree(c, out / name)
        trees[name] = Tree(out / name)
    removed_lines, kept_lines = make_a(trees["a"])
    make_b(trees["b"])
    # A: nothing that names HardSlice, a rule, a skill or the files of the guidance. HardSlice.Templates is not installed either.
    check(c, trees["a"], re.compile(r"hardslice|\bHS\d{3}\b|AGENTS\.md|CLAUDE|\bskill|docs/rules|architecture test", re.I), "a")
    # B: nothing that names a tool it does not have. Its item templates, named hardslice-*, and their TODO(hardslice): markers stay.
    check(c, trees["b"], re.compile(
        r"dotnet hardslice|scripts/check|check script|(?<!that entity from )\bthe check\b(?! of| that)|analyzer|ArchitectureTests|architecture tests|"
        r"hardslice\.json|editorconfig|\bhooks?\b|protected file|hardslice-justification|fix-architecture-violation|docs/rules/HS[09]00|"
        r"HardSliceCheck|\.githooks|\.github", re.I), "b")
    report = ["# What A and B lose", "", "Written by `make.py`. The edits of the files that stay are in `a.diff` and `b.diff`, against C.", ""]
    for name in ("a", "b"):
        gone, lines = record(c, trees[name], name)
        report += [f"## Configuration {name.upper()}", "", f"{len(gone)} files removed, {lines} lines removed or replaced in the files that stay."]
        if name == "a":
            report += ["", f"Of the comment lines of the C# files, {removed_lines} were removed and {kept_lines} stay."]
        groups = {}
        for path in gone:
            key = next((p for p in [*ENFORCEMENT, *OTHER_AGENTS, *GUIDANCE_ABOUT_TOOLS, *GUIDANCE] if path == p or path.startswith(p + "/")), path)
            groups[key] = groups.get(key, 0) + 1
        report += ["", "| Removed | Files |", "|---|---:|", *[f"| `{key}` | {count} |" for key, count in groups.items()], ""]
    (HERE / "removals.md").write_text("\n".join(report).rstrip("\n") + "\n", encoding="utf-8")
    print("\n".join(report))


if __name__ == "__main__":
    main()
