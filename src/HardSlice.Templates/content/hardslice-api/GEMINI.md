# GEMINI.md

For Gemini CLI only. `AGENTS.md`, imported below, holds the rules of every agent; the section after it applies to Gemini CLI alone.

@./AGENTS.md

## Gemini CLI

- Hooks: none. Nothing checks your edits as you make them: before you finish, run `scripts/check.sh --changed` as [Verify](AGENTS.md#verify) says.
- Skills: Gemini CLI reads those of `.agents/skills/`, copies of `.claude/skills/`, which the [Agent kit](AGENTS.md#agent-kit) lists.
