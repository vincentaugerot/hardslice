# CLAUDE.md

For Claude Code only. `AGENTS.md`, imported below, holds the rules of every agent; the section after it applies to Claude Code alone.

@../AGENTS.md

## Claude Code

- Hooks: `.claude/settings.json` runs `dotnet hardslice hook claude`, the local tool that the check script restores (or `dotnet tool restore`). Until it is restored, the hooks do nothing. Each hook hands you its failure, act on it:
  - before an edit or a write, it refuses a protected file, listed in [Forbidden](../AGENTS.md#forbidden), with the reason. Never work around the refusal: stop and explain the conflict;
  - after the edit of a `.cs` file, the errors of `scripts/check.sh --build`, the incremental build alone, come back to you, within 10 seconds on a large solution. Fix them before going on. Once it builds, it names the `TODO(hardslice):` markers left: finish them before you hand back;
  - before you hand back, the check of `scripts/check.sh --changed` runs, unless it just passed, and keeps you working on its failure while it fails. `endOfTurn.level` of `hardslice.json` says which tests it leaves to the full check, and it tells the user: run those that you wrote or changed yourself. The full check runs in CI, and before the commit once a human turned the pre-commit hook on. After three relaunches for the same failure, or eight in a session, it lets you finish: then tell the user that the check fails, with its failure.
- A file written through the shell escapes the edit hooks, and the hooks never decide that the work is done: run `scripts/check.sh --changed` as [Verify](../AGENTS.md#verify) says.
- Skills: Claude Code reads those of `.claude/skills/`, which the [Agent kit](../AGENTS.md#agent-kit) lists.
