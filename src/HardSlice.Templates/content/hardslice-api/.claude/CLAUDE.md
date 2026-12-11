# CLAUDE.md

For Claude Code only. `AGENTS.md`, imported below, holds the rules of every agent; the section after it applies to Claude Code alone.

@../AGENTS.md

## Claude Code

- Hooks: `.claude/settings.json` runs `dotnet hardslice hook claude`, the local tool that the check script restores (or `dotnet tool restore`). Until it is restored, the hooks do nothing. Each hook hands you its failure, act on it:
  - before an edit or a write, it refuses a protected file, listed in [Forbidden](../AGENTS.md#forbidden), with the reason. Never work around the refusal: stop and explain the conflict;
  - after the edit of a `.cs` file, the errors of `scripts/check.sh --build`, the incremental build alone, come back to you, within 10 seconds on a large solution. Fix them before going on. Once it builds, it names the `TODO(hardslice):` markers left: finish them before you hand back;
  - before you hand back, the check runs, within 60 seconds, and keeps you working on its failure while it fails. When you changed only module folders, its integration tests are those of these modules, of the modules that read them and of no module: the full check runs before the commit and in CI. After three relaunches for the same failure, or eight in a session, it lets you finish: then tell the user that the check fails, with its failure.
- A file written through the shell escapes the edit hooks, and the hooks never decide that the work is done: run the check script as [Verify](../AGENTS.md#verify) says.
- Skills: Claude Code reads those of `.claude/skills/`, which the [Agent kit](../AGENTS.md#agent-kit) lists.
