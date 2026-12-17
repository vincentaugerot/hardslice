# Agent loop

Every generated solution ships what a coding agent needs to work inside the rules: instructions it loads by itself, skills that turn a request into the right [item template](item-templates.md), hooks that check its edits as it makes them, and a check that runs again before each commit and in CI. The rules themselves never depend on the agent: a violation fails `dotnet build` or `dotnet test` whoever wrote it.

## What each agent reads

Each supported agent loads `AGENTS.md` by itself, through its own instruction file when it needs one, which holds only what is specific to it:

| Agent | Reads | Level today |
|---|---|---|
| Claude Code | `.claude/CLAUDE.md`, which imports `AGENTS.md` | native: the hooks of `.claude/settings.json` |
| Codex | `AGENTS.md` | native: the hooks of `.codex/hooks.json`, once approved in `/hooks` |
| GitHub Copilot CLI | `AGENTS.md`, `.github/copilot-instructions.md` and `GEMINI.md` | native: the hooks of `.github/hooks/hardslice.json` |
| Gemini CLI | `GEMINI.md`, which imports `AGENTS.md` | fallback |

A native adapter runs the check through the hooks of the agent, after each edit and before it hands back. With the fallback, nothing checks an edit as it is made: the agent follows `AGENTS.md`, which tells it to run `scripts/check.sh --changed` before it finishes. Gemini CLI has hooks too, but no adapter is shipped until one is tried, and no `.gemini/settings.json` either: Gemini CLI could not be tried, as it no longer serves personal Google accounts.

`CLAUDE.md` lives in `.claude/` because Copilot reads a `CLAUDE.md` at the root and expands its import, which would load `AGENTS.md` twice. [Agent support](agents/support.md) records what each CLI reads, at a dated version, with the trials behind each choice.

## Hooks

Each hook runs `dotnet hardslice hook <cli> <event>`, which reads the payload of the CLI on its standard input, the same command on Linux, macOS and Windows, and answers the way the CLI hands it to its agent:

| Step | Runs | Budget | On failure |
|---|---|---|---|
| before an edit | the list of protected files | none | the edit is refused with the reason and a pointer to "Forbidden" of `AGENTS.md` |
| after the edit of a `.cs` file | the check of `scripts/check.sh --build` | 10 s | the errors of the build reach the agent, which fixes them. Those of the edited files come in full, those of the other files only as a count, since the next edits of a change may fix them. When no error is in an edited file, every error comes in full |
| the end of a turn | the check of `scripts/check.sh --changed`: nothing when nothing that it reads changed since it last passed, only the integration tests of the modules changed and of their readers when only module folders changed, the full check otherwise | 60 s at [the level `standard`](#the-level-of-the-end-of-a-turn), the default, past which integration tests are left to the full check | the agent goes on with the failure. After three relaunches for the same failure, or eight in a session, it hands back and says that the check fails. A missing or mismatched protected HardSlice file, which only a maintainer can fix, reaches the agent once in the session, which then hands back and tells the user what a maintainer must do |

| CLI | Configuration | Before an edit | After an edit | End of a turn | Answer |
|---|---|---|---|---|---|
| Claude Code | `.claude/settings.json` | `PreToolUse` on `Edit`, `Write` | `PostToolUse` on `Edit`, `Write` | `Stop` | code 2 and the standard error |
| Codex | `.codex/hooks.json` | `PreToolUse` on `apply_patch` | `PostToolUse` on `apply_patch`, every file of the patch | `Stop` | code 2 and the standard error |
| Copilot CLI | `.github/hooks/hardslice.json` | `preToolUse` on `edit`, `create` | `postToolUse` on `edit`, `create` | `agentStop` | JSON with code 0: `permissionDecision`, `additionalContext`, `decision: "block"` |

When the end check passes, Claude Code and Codex show the user `HardSlice: the check passed.`: the agent wrote its last message before the check ran. Copilot CLI has no message for the user: it finishes without a word.

In a git work tree, the end hook does not run the check again when nothing that it reads changed since it last passed on the solution, as after a turn that answered a question or changed only the documentation or a front end, or whose agent ran `scripts/check.sh --changed` itself before it finished. The check that passed counts whoever ran it: the end hook, the agent or a human with a check script or `dotnet hardslice check`, or the pre-commit hook. Claude Code and Codex then show the user `HardSlice: nothing that the check reads changed since it last passed.` What the check reads is every file that git sees, tracked or untracked but not ignored, by its path and its content, a deleted one included, at the root of the solution, in `.config/`, `scripts/` and `.hardslice/`, and in every top-level folder that holds a project of the `.slnx`, such as `src/`, `tests/` or `packages/`, with the build files of the folders above the solution (`Directory.Build.props`, `Directory.Packages.props`, `global.json`, `nuget.config` and the like), `hardslice.json` and the `TODO(hardslice):` markers, even in a file that git ignores, and the version of the tool. Any other folder, such as `web/`, `docs/` or `.github/`, is outside. A check that fails is never remembered, and makes the tool forget the one that passed before it. One during which a file of that scope changed is not remembered either. Outside git, when git fails or when the record cannot be written, the end hook runs the check every time, and the check keeps its verdict and its exit code. The record lives beside the counts of the relaunches, in `hardslice/hooks` of the local application data of the user, one file per solution.

The record also tells which files changed since the full check last passed. When each of them lies in a module folder, `src/<App>/Features/<Module>/`, `src/<App>.Domain/<Module>/`, `tests/<App>.Tests/Features/<Module>/`, `tests/<App>.Tests/Domain/<Module>/` or `tests/<App>.IntegrationTests/Features/<Module>/`, the end hook runs a targeted check, at the levels `standard` and `strict`: the build, the unit tests and the architecture tests in full, then the integration tests of those modules, of the modules that read them and of no module, and the `TODO(hardslice):` markers. A module reads another one when one of its C# files names the namespace of the contract or of the domain of the other one, as `using Shop.Features.Catalog;` or `Shop.Domain.Catalog.Product` does, or when a global using of the solution names it. The modules that read a reader are not taken: on an application whose demonstration module reads every other one, they would take every module. The integration tests of a module are those of its namespace, `<App>.IntegrationTests.Features.<Module>`, and those of no module are every namespace outside `<App>.IntegrationTests.Features`, which `dotnet test` selects with `--filter-query` of xUnit v3. Claude Code and Codex then show the user `HardSlice: targeted check passed for module Catalog, at the level standard of the end of a turn. The integration tests of the other modules did not run. Run scripts/check.sh to run them. The full check runs in CI.`, or `The full check runs before the commit.` when the pre-commit hook is on in the clone: `core.hooksPath` designates the `.githooks` folder of the solution, at any level of the configuration of git, and `.githooks/pre-commit` is executable. Any file outside a module folder, such as `Shared/`, `Program.cs`, a migration, a project or build file, `hardslice.json` or a test outside a module folder, runs the full check, as does the first end of a turn while no full check passed. A targeted check that passes is remembered apart, for the files on which it passed: the next end of a turn without a change does not run it again, and Claude Code and Codex show the user `HardSlice: nothing that the check reads changed since the targeted check last passed.`, then the same sentence on the full check. It never counts as the full check, and a full check that fails afterwards makes the tool forget it. One that fails keeps the record of the full check, so that the next end stays targeted. `dotnet hardslice check` and the check scripts without argument, the check of the pre-commit hook and the CI stay full: a test that calls a module by a route written as text, which the targeted check does not see as a reader, fails there, as does a test of a module that reads a reader.

The agent runs the same check itself with `scripts/check.sh --changed`, or `dotnet hardslice check --changed`, which `AGENTS.md`, the skills and the rule sheets ask for during the work and before it hands back. It takes the decision of the end hook, from the same record: the targeted check when only module folders changed since the full check last passed, the full check after any other change, outside git or while no full check passed, and nothing when a check already passed on the same files. Once it passed, the end hook does not repeat it. Its first line says which check it runs, and its last one, after a targeted check, where the full check runs. `scripts/check.sh` without argument always runs every step.

### The level of the end of a turn

`endOfTurn.level` of `hardslice.json` says what the end hook and `scripts/check.sh --changed` run before the agent finishes. Every rule keeps its severity at every level, and CI always runs every test: the level only decides when a failing test is found.

| Level | Runs before the agent finishes | Lets through until the full check, in CI or before the commit |
|---|---|---|
| `light` | the build with its rules and the search for the `TODO(hardslice):` markers. No test, so no container runtime | any regression that only a test sees, and the six rules that only the architecture tests report: HS001, HS012, HS013, HS014, HS017 and HS018 |
| `standard`, the default, also without the key | the same, then the unit tests, the architecture tests, the other test projects and the integration tests that fit in `endOfTurn.maxSeconds` | a regression that only a left out integration test sees. The message names the modules |
| `strict` | the same, with every integration test that the check planned, to its end and without a limit | after a targeted check, a regression that only an integration test of another module sees |

The level is chosen when the solution is created, `dotnet new hardslice-api --name Rooms --end-of-turn light`, and changed later in `hardslice.json`, a protected file that only a maintainer edits:

```json
"endOfTurn": { "level": "standard", "maxSeconds": 60 }
```

`dotnet hardslice upgrade` keeps the level of the solution. An unknown level, or `maxSeconds` at another level than `standard`, stops the check before the build with the value to fix. After the level goes up, the next end of a turn runs what the last one left out, even when nothing else changed. `scripts/check.sh` without argument, `--commit` and CI run every step at every level.

Which one to choose is a matter of taste and of the length of your integration tests, not of the model that writes the code: no measure says yet that a cheaper model needs `strict`. `light` gives the turn back soonest and leans on CI, `strict` suits a solution whose integration tests are short, or a repository without CI. At every level, `AGENTS.md` asks the agent to run the tests that it wrote or changed.

`endOfTurn.maxSeconds`, at the level `standard` only, is the time that the whole check may take, 60 seconds without the key, stopping the tests included. `0` runs no integration test. The other steps always run to their end, whatever the value, and their failure keeps the agent working. The limit only decides on the integration tests, with the time that those steps left:

- Every check that passes, `scripts/check.sh` and the pre-commit hook included, measures how long the integration tests of each module took, from the report that xUnit v3 writes. The measures live beside the record of the check that passed.
- When the tests planned are known to take longer than what is left, the check leaves out the tests outside every module first, then those of the modules that only read the ones changed, then all of them.
- While no full check passed, the check plans every test, and git tells which modules changed since the last commit: those and their readers run when the rest does not fit.
- Without a measure, the tests start and are stopped at the limit, with the processes that they started. Testcontainers then removes their containers within about fifteen seconds. Tests stopped once give way to fewer tests at the next end of a turn. The smallest selection starts a second time, since the first run may have waited for the image of the database, then none starts for a day, unless more time is left or a run measured them.
- A test that failed before the limit keeps the agent working, as any failure.

When a level or the limit leaves tests out, the check exits with `0`, the agent may finish, and Claude Code and Codex show the user the level, what did not run and the command that runs it:

```text
HardSlice: The build, the unit tests, the architecture tests and the integration tests of module Catalog passed. The integration tests of module Orders and those outside every module did not run: the end of a turn is at the level standard, limited to 60 s (endOfTurn of hardslice.json). Run scripts/check.sh to run them. The full check runs in CI.
```

Nothing is recorded as passed: the pre-commit hook runs the full check. The next end of a turn without a change does not run the same steps again, and shows the same message after `HardSlice: nothing that the check reads changed since it last ran.`

The budgets hold on a generated solution with 20 extra modules of 10 slices each, as [measured](performance/analyzers.md) on every push to `main`.

### Approving the hooks of Codex

Codex runs the hooks of a project only once it is trusted and each hook is approved: start `codex` in the solution, open `/hooks`, review the three hooks of `.codex/hooks.json` and trust them. Codex records the approval for this clone in `~/.codex/config.toml`. Until then, it skips the hooks without a message, and only the check that `AGENTS.md` asks for applies. The commands never change from one version of HardSlice to the next, so an upgrade keeps the approval. Copilot CLI runs the hooks of a trusted folder only.

## Protected files

The protected files are `.editorconfig`, `.globalconfig`, `Directory.Build.props`, `Directory.Build.targets` and `Directory.Build.rsp` in any folder, `hardslice.json`, `Directory.HardSlice.props`, `.config/dotnet-tools.json`, `Directory.Solution.props`, `Directory.Solution.targets` and `nuget.config` at the root, `scripts/`, `tests/<App>.ArchitectureTests/`, the hooks and skills in `.claude/`, `.agents/`, `.codex/` and `.github/hooks/`, the pre-commit hook in `.githooks/`, the CI in `.github/workflows/hardslice.yml`, and `.hardslice/generation/`, the files of the application as the template generated them, which `dotnet hardslice upgrade` merges from. They are the files that set the rules, or that the upgrade writes, so an agent that changes one could turn a rule off instead of fixing the code, or change what the next upgrade merges.

`Directory.Packages.props` belongs to the application: an agent adds a package there, with its version, and references it from the project that uses it. It imports `Directory.HardSlice.props`, which references `HardSlice.Analyzers` for every project. `check` fails, naming the file, when the import is gone, and after the restore, naming the project, when a project no longer receives the package, for example through a `Remove` or an `ExcludeAssets` of its reference or another `Directory.Packages.props` in a folder of the project.

"Forbidden" of `AGENTS.md` holds this list for agents, and the skills link to it. `dotnet hardslice protected` reads paths on its standard input, one per line or separated by NUL characters, lists the protected ones and exits 1 when there is one.

`dotnet hardslice upgrade` rewrites the protected files and the rule sheets from the template of a newer version of the tool, and merges the files of the application in three ways from `.hardslice/generation/`, listing the conflicts to resolve and the files left to merge, as [Upgrading a generated solution](getting-started.md#upgrading-a-generated-solution) describes. A maintainer runs it, or an agent only when its task asks for it, as "Forbidden" of `AGENTS.md` says: from a git tree without changes, its conflicts resolved in the files of the application alone, no protected file edited by hand, and the result in a commit of its own that lists every protected file it changed, for a maintainer to review. Its pull request needs the label `hardslice-approved`. "Forbidden" writes its paragraph of the protected files one sentence per line, so that a project that changed one sentence meets at its upgrade a conflict of that sentence alone.

The hooks run in the process of the local tool, restored by the check script or `dotnet tool restore`. Until then, `dotnet hardslice` only prints that the tool must be restored, with code 0, and the agent goes on unchecked. Copilot CLI also runs the hooks of `.claude/settings.json`, without handing their failures to the agent: they exit 0 at once there (`COPILOT_CLI`).

The hooks only shorten the loop. A file written through the shell escapes the edit hooks, and an agent or a human who turns them off is stopped by the check script and CI, which fails a pull request that changes a protected file without the label `hardslice-approved`.

## Skills

Six skills, in the Agent Skills format (`SKILL.md`), are shipped. Four turn a business request into the template that generates its element, the code that completes it and the check:

| Skill | Adds | Template |
|---|---|---|
| `add-module` | a module, registered in `Program.cs` and the map of `AGENTS.md` | `hardslice-module` |
| `add-aggregate` | an aggregate with its invariants, their unit tests, its mapping and its migration, its child entities and its value objects | `hardslice-aggregate`, `hardslice-entity`, `hardslice-value-object` |
| `add-slice` | a command or a query, its business rule in the aggregate, its registration and its tests, and the condition of a scheduled command | `hardslice-command`, `hardslice-query`, `hardslice-condition` |
| `add-domain-event` | a domain event raised by its aggregate, and the reaction that handles it with its tests | `hardslice-event` |

Two fix the code that a failure names. `extract-to-domain` moves a business rule that slices share, or that a slice writes into an entity, into its aggregate with its unit tests, and makes each slice call it. `fix-architecture-violation` reads the diagnostic, applies the first fix of the sheet of its rule, runs the check again, and stops to explain the conflict when only a workaround would pass.

Every HardSlice diagnostic and every architecture test failure names its skill between `Fix:` and `Doc:`:

| Skill | Named by |
|---|---|
| `add-slice` | HS004, HS013, HS014, HS015, HS018 |
| `extract-to-domain` | HS007, HS016 |
| `add-aggregate` | HS008, HS902 |
| `add-domain-event` | HS009, HS012, HS019, HS020 |
| `fix-architecture-violation` | HS000, HS001, HS003, HS005, HS006, HS010, HS011, HS017, HS900, HS901 |

Their source is `.claude/skills/`, which Claude Code and Copilot read. The template package copies them into `.agents/skills/`, which Codex and Gemini CLI read. Copilot reads both and keeps one skill per name. Each skill recalls the forbidden workarounds and never edits a protected file.

## Before a commit and in CI

The solution also runs the check before each commit, with `scripts/check.sh --commit`, and in CI, with `scripts/check.sh` without argument, which always runs it whole:

- `.githooks/pre-commit` refuses a commit while the check fails. In a git work tree, it does not run the check again when the full check already passed on the same files, whoever ran it, and says so. A targeted check never counts, and `git add` changes nothing to what the check reads. Nothing turns it on for you: in a clone of the solution, run `git config core.hooksPath .githooks`. `dotnet new` makes the hook executable on macOS and Linux. A clone that lost the bit, such as one of a solution generated on Windows, needs `chmod +x .githooks/pre-commit` first. It checks the working tree, changes left out of the commit included, and `git commit --no-verify` skips it.
- `.github/workflows/hardslice.yml` runs the check on GitHub Actions on every push to `main` and every pull request, with the SDK of `global.json` and the Docker of the runner, its actions pinned by commit SHA. A push or a pull request that changes only the paths of `ci.pathsIgnore` in `hardslice.json`, git pathspecs in glob form such as `docs/**`, the default, passes its job `check` without the check: the job still runs, so a pull request never waits for a required check that `paths-ignore` would never start. A push whose previous commit the job cannot read, such as the first push of a branch, runs the check. A pull request also fails while it changes a [protected file](#protected-files), unless a maintainer adds the label `hardslice-approved` to it: this protects the rules from every agent and every human, whatever their CLI. The job pipes `git diff --name-only -z` of the merge commit into `dotnet hardslice protected`.

## Limitations

- Gemini CLI has no hooks adapter: it stays at the fallback level, without a trial possible on a personal Google account.
- Codex skips its hooks until a human approves them in `/hooks`.
- Copilot CLI ends a turn after eight blocks in a row, whatever the hook says, and cuts the errors handed after an edit at 10 KB.
- Outside a git work tree, the end hook runs the full check at the end of every turn, even one that changed nothing. In one, a file that the build reads outside the files that git sees in the folders of the projects, such as a file that git ignores or one that a project includes from another folder, does not run it again.
- An agent whose sandbox refuses to write in the application data of the user, as Codex does when it may write only in its workspace, cannot leave a record of the check that it runs itself: the end hook, which runs outside the sandbox, runs it again.
- Copilot CLI has no message for the user: when the level of the end of a turn leaves tests out, only `scripts/check.sh --changed` says so there, to the agent that runs it.
- The containers of integration tests stopped at the limit are removed by Ryuk, the cleaner of Testcontainers. Where it is turned off (`TESTCONTAINERS_RYUK_DISABLED`), they stay until someone removes them: set `endOfTurn.maxSeconds` to `0`, or `endOfTurn.level` to `light` or `strict`, there.
- The integration tests of each module are measured with xUnit v3 only, and not in a project that gives its own `TestingPlatformCommandLineArguments` to its tests: at the level `standard`, they then start without knowing whether they fit, and fewer of them, or none, once they were stopped at the limit.
- The pre-commit hook checks the working tree, not the commit alone, and is skipped by `git commit --no-verify`.
- The CI of the solution runs on GitHub Actions only, its push trigger on `main` only. Azure Pipelines is planned for v1.0. A pull request runs its own version of `.github/workflows/hardslice.yml`, and anyone who can label it can set `hardslice-approved`, which then also approves every commit pushed to it afterwards: only the protection of the branch (required checks, code owners), planned for v1.0, makes these checks binding. The local guards stop accidental drift, but they are not a security boundary.
