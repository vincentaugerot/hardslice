# Agent loop

Every generated solution ships what a coding agent needs to work inside the rules: instructions it loads by itself, skills that turn a request into the right [item template](item-templates.md), and one check, which the agent runs before its commit and CI runs whole. The rules themselves never depend on the agent: a violation fails `dotnet build` or `dotnet test` whoever wrote it.

## What each agent reads

Each supported agent loads `AGENTS.md` by itself, through its own instruction file when it needs one, which holds only what is specific to it:

| Agent | Reads | Skills from |
|---|---|---|
| Claude Code | `.claude/CLAUDE.md`, which imports `AGENTS.md` | `.claude/skills/` |
| Codex | `AGENTS.md` | `.agents/skills/` |
| GitHub Copilot CLI | `AGENTS.md`, `.github/copilot-instructions.md` and `GEMINI.md` | both, each skill once |
| Gemini CLI, not tried | `GEMINI.md`, which imports `AGENTS.md` | `.agents/skills/` |

`CLAUDE.md` lives in `.claude/` because Copilot reads a `CLAUDE.md` at the root and expands its import, which would load `AGENTS.md` twice. [Agent support](agents/support.md) records what each CLI reads, at a dated version, with the trials behind each choice.

## The check

The agent verifies its work at three moments, and nothing runs by itself between them:

| Moment | Runs | Finds |
|---|---|---|
| during the work | `scripts/check.sh --build` | the errors of the compiler and of the analyzers, and the `TODO(hardslice):` markers left |
| once, when the task is done and before the commit | `scripts/check.sh --changed` | the rules that only the architecture tests report, the unit tests, and the integration tests that the change concerns |
| on each pull request and each push to `main` | `scripts/check.sh` in CI | everything |

When tests fail, the last lines of the check name the first ten, each with its message on one line, and give the number of the others. An agent that reads the end of the output with `tail` has them, after the thousands of lines of logs that an application writes in its integration tests:

```text
==> 1 test failed
failed Shop.IntegrationTests.Features.Orders.GetOrder.GetOrderTests.Returns_404_for_an_unknown_order (118ms)
  Shouldly.ShouldAssertException : response.StatusCode should be HttpStatusCode.NotFound but was HttpStatusCode.InternalServerError
==> The whole output of these tests, with the logs of the application, is in TestResults/hardslice-check.log: read it there, without running the check again.
```

That file holds what `dotnet test` printed, the exception behind a 500 included, until the next check that runs the tests. The template leaves `TestResults/` out of git. In a terminal, `dotnet test` draws its progress itself: the check adds nothing to its output there and keeps no file.

The first previews ran hooks for Claude Code, Codex and Copilot CLI: a build after each edit, and the check at the end of each turn. They are gone. On three real projects, the hook at the end of a turn ran 627 times, for about 15.6 hours of waiting, most of it before `0.3.0-preview.7` made the check faster. It refused 20 times, for tests that failed, markers left or code that did not compile, never for a broken rule of the architecture, and CI finds the same failures. The hook after an edit refused 185 edits, nearly all of them in the middle of a change that the next edits completed. `dotnet hardslice upgrade` removes them from a solution that has them.

`scripts/check.sh --changed`, or `dotnet hardslice check --changed`, runs the least that the change needs. In a git work tree, it compares the files with a state that passed:

- the last check that passed on this machine, targeted or full,
- or the commit of the main branch of `origin` from which the work started, which CI checked. It is the merge base of `HEAD` and `origin/HEAD`, or `origin/main` or `origin/master` without it. A new clone or worktree, where no check ever passed, has that one.

It takes the one that leaves the fewest modules to test. Then:

- When what changed reaches some modules only, it runs a targeted check: the build, the unit tests and the architecture tests in full, then the integration tests of those modules, of the modules that read them and of no module, and the search for the `TODO(hardslice):` markers. A module reads another one when one of its C# files names the namespace of the contract or of the domain of the other one, as `using Shop.Features.Catalog;` or `Shop.Domain.Catalog.Product` does, or when a global using of the solution names it. The modules that read a reader are not taken: on an application whose demonstration module reads every other one, they would take every module. `dotnet test` selects the tests with `--filter-query` of xUnit v3, by the namespace of their module, `<App>.IntegrationTests.Features.<Module>`.
- After any other change, such as `Shared/`, another line of `Program.cs`, a project or build file, `hardslice.json` or `AppFactory.cs`, it runs the full check, as it does outside git, without a state to compare with and after a full check that failed, until one passes: the failure may lie in a module that a targeted check would leave out.
- When a check already passed on the same files, or when nothing changed since the main branch, it runs nothing and says so.

These files reach some modules only:

| File | Reaches |
|---|---|
| `src/<App>/Features/<Module>/`, `src/<App>.Domain/<Module>/` | the module and those that read it |
| `tests/<App>.IntegrationTests/Features/<Module>/` | the module |
| `tests/<App>.Tests/`, `tests/<App>.ArchitectureTests/`, a `*Tests.cs` file of `tests/<App>.IntegrationTests/` outside `Features/` | no module, since these tests always run |
| a migration and the model snapshot, when a module changed too | no other module, since the integration test of the pending migrations always runs |
| the lines `using <App>.Features.<Module>;`, `Add<Module>Module()` and `Map<Module>Module()` of `Program.cs`, for a module that changed, when the other lines are the same in the same order | no other module |

On the history of three real applications, 159 commits that changed a module, the targeted check is enough for 95 of them, 60 %. When only the folders of the modules counted, it was enough for 43, 27 %: a line of the map of `AGENTS.md` was enough to run everything.

The main branch is trusted as CI left it. When CI is red there, a targeted check may leave out the test that fails, and CI reports it on the pull request.

Its first line says which check it runs, and from which state or why the full one, and its last one, after a targeted check, where the full check runs: `The full check runs in CI.`, or `The full check runs before the commit.` when the pre-commit hook is on in the clone, which means that `core.hooksPath` designates the `.githooks` folder of the solution, at any level of the configuration of git, and that `.githooks/pre-commit` is executable. A targeted check never counts as the full check. `scripts/check.sh` without argument always runs every step: a test that calls a module by a route written as text, which the targeted check does not see as a reader, fails there, as does a test of a module that reads a reader.

What the check reads is every file that git sees, tracked or untracked but not ignored, by its path and its content, a deleted one included, at the root of the solution but for `*.md`, `LICENSE`, the files of git and those of the containers (`Dockerfile`, `compose*.yaml`), in `.config/`, `scripts/` and `.hardslice/`, and in every top-level folder that holds a project of the `.slnx`, such as `src/`, `tests/` or `packages/`, with the build files of the folders above the solution (`Directory.Build.props`, `Directory.Packages.props`, `global.json`, `nuget.config` and the like), the `TODO(hardslice):` markers, even in a file that git ignores, and the version of the tool. Any other folder, such as `web/`, `docs/` or `.github/`, is outside. A check that fails is never remembered. A full one that fails makes the tool forget those that passed before it, a targeted one changes nothing. One during which a file of that scope changed is not remembered either. When git fails or when the record cannot be written, the check runs in full and keeps its verdict and its exit code. The record lives in `hardslice/checks` of the local application data of the user, a few small files per solution.

The durations of the check on a large solution are [measured](performance/analyzers.md) on every push to `main`.

## Protected files

The protected files are `.editorconfig`, `.globalconfig`, `Directory.Build.props`, `Directory.Build.targets` and `Directory.Build.rsp` in any folder, `hardslice.json`, `Directory.HardSlice.props`, `.config/dotnet-tools.json`, `Directory.Solution.props`, `Directory.Solution.targets` and `nuget.config` at the root, `scripts/`, `tests/<App>.ArchitectureTests/`, the skills in `.claude/skills/` and `.agents/skills/`, `.claude/CLAUDE.md`, the pre-commit hook in `.githooks/`, the CI in `.github/workflows/hardslice.yml`, and `.hardslice/generation/`, the files of the application as the template generated them, which `dotnet hardslice upgrade` merges from. They are the files that set the rules, or that the upgrade writes, so an agent that changes one could turn a rule off instead of fixing the code, or change what the next upgrade merges.

`Directory.Packages.props` belongs to the application: an agent adds a package there, with its version, and references it from the project that uses it. It imports `Directory.HardSlice.props`, which references `HardSlice.Analyzers` for every project. `check` fails, naming the file, when the import is gone, and after the restore, naming the project, when a project no longer receives the package, for example through a `Remove` or an `ExcludeAssets` of its reference or another `Directory.Packages.props` in a folder of the project.

"Forbidden" of `AGENTS.md` holds this list for agents, and the skills link to it. `dotnet hardslice protected` reads paths on its standard input, one per line or separated by NUL characters, lists the protected ones and exits 1 when there is one.

`dotnet hardslice upgrade` rewrites the protected files and the rule sheets from the template of a newer version of the tool, and merges the files of the application in three ways from `.hardslice/generation/`, listing the conflicts to resolve and the files left to merge, as [Upgrading a generated solution](getting-started.md#upgrading-a-generated-solution) describes. A maintainer runs it, or an agent only when its task asks for it, as "Forbidden" of `AGENTS.md` says: from a git tree without changes, its conflicts resolved in the files of the application alone, no protected file edited by hand, and the result in a commit of its own that lists every protected file it changed, for a maintainer to review. Its pull request needs the label `hardslice-approved`. "Forbidden" writes its paragraph of the protected files one sentence per line, so that a project that changed one sentence meets at its upgrade a conflict of that sentence alone.

The settings of an agent, such as `.claude/settings.json`, `.codex/config.toml` or a hook of your own, belong to the application: HardSlice writes none and protects none.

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
| `add-slice` | HS004, HS013, HS015, HS018 |
| `extract-to-domain` | HS007, HS016 |
| `add-aggregate` | HS008, HS902 |
| `add-domain-event` | HS012, HS020 |
| `fix-architecture-violation` | HS000, HS001, HS003, HS005, HS006, HS010, HS011, HS017, HS900 |

Their source is `.claude/skills/`, which Claude Code and Copilot read. The template package copies them into `.agents/skills/`, which Codex and Gemini CLI read. Copilot reads both and keeps one skill per name. `SKILL.md` holds the steps and the common cases. Each rare case, such as a signed webhook or a job at a local time, has a file of its own in `references/`, which the agent reads only when its task has that case. Each skill recalls the forbidden workarounds and never edits a protected file.

## Before a commit and in CI

The solution also runs the check before each commit, with `scripts/check.sh --commit`, and in CI, with `scripts/check.sh` without argument, which always runs it whole:

- `.githooks/pre-commit` refuses a commit while the check fails. In a git work tree, it does not run the check again when the full check already passed on the same files, whoever ran it, and says so. A targeted check never counts, and `git add` changes nothing to what the check reads. Nothing turns it on for you: in a clone of the solution, run `git config core.hooksPath .githooks`. `dotnet new` makes the hook executable on macOS and Linux. A clone that lost the bit, such as one of a solution generated on Windows, needs `chmod +x .githooks/pre-commit` first. It checks the working tree, changes left out of the commit included, and `git commit --no-verify` skips it.
- `.github/workflows/hardslice.yml` runs the check on GitHub Actions on every push to `main` and every pull request, with the SDK of `global.json` and the Docker of the runner, its actions pinned by commit SHA. A push or a pull request that changes only the paths of `ci.pathsIgnore` in `hardslice.json`, git pathspecs in glob form such as `docs/**`, the default, passes its job `check` without the check: the job still runs, so a pull request never waits for a required check that `paths-ignore` would never start. A push whose previous commit the job cannot read, such as the first push of a branch, runs the check. A pull request also fails while it changes a [protected file](#protected-files), unless a maintainer adds the label `hardslice-approved` to it: this protects the rules from every agent and every human, whatever their CLI. The job pipes `git diff --name-only -z` of the merge commit into `dotnet hardslice protected`.

## Limitations

- Nothing forces an agent to run the check before it hands back: its instructions ask for it, and CI refuses what it let through.
- Gemini CLI could not be tried, as it no longer serves personal Google accounts.
- Outside a git work tree, `--changed` always runs the full check. In one, a file that the build reads outside the files that git sees in the folders of the projects, such as a file that git ignores or one that a project includes from another folder, does not run it again.
- An agent whose sandbox refuses to write in the application data of the user, as Codex does when it may write only in its workspace, cannot leave a record of the check that it runs: its next `--changed` runs the full check.
- The pre-commit hook checks the working tree, not the commit alone, and is skipped by `git commit --no-verify`.
- The CI of the solution runs on GitHub Actions only, its push trigger on `main` only. Azure Pipelines is planned for v1.0. A pull request runs its own version of `.github/workflows/hardslice.yml`, and anyone who can label it can set `hardslice-approved`, which then also approves every commit pushed to it afterwards: only the protection of the branch (required checks, code owners), planned for v1.0, makes these checks binding. They stop accidental drift, but they are not a security boundary.
