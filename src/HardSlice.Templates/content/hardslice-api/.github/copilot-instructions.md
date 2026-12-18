# Copilot instructions

For GitHub Copilot only. Copilot already reads `AGENTS.md`, which holds the rules of every agent: this file adds what is specific to Copilot. Skip the section of `GEMINI.md` meant for Gemini CLI.

- Nothing checks your edits as you make them: once the whole task is done, run `scripts/check.sh --changed` as [Verify](../AGENTS.md#verify) says.
- Skills: Copilot reads those of `.claude/skills/`, `.agents/skills/` and `.github/skills/`. Each skill of HardSlice is in the first two, identical, and Copilot keeps it once: the [Agent kit](../AGENTS.md#agent-kit) lists them.
