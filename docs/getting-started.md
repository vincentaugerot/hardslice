# Getting started

From nothing to a running API in five steps: install the templates, generate a solution, verify it, run it, then hand it to your agent. `scripts/test-template.sh` runs these commands in CI on every push, on the packages built from the commit, in temporary folders and on free ports, with and without the sample. Each release runs steps 1 to 3 again from NuGet.org on a fresh runner.

## Prerequisites

- .NET SDK 10.0.100 or a later 10.0 feature band (pinned by `global.json`).
- A Docker-compatible container runtime (Docker Desktop, Docker Engine, Podman, Colima...): the integration tests and the local database run in containers.
- Bash for `scripts/check.sh` (Git Bash on Windows), or PowerShell 7 for `scripts/check.ps1`.
- `curl` to try the API.

## 1. Install the templates

```text
dotnet new install HardSlice.Templates@0.3.0-preview.7
```

This installs the `hardslice-api` solution template and the seven [item templates](item-templates.md) from NuGet.org. They pin `HardSlice.Analyzers` and `HardSlice.Tool` at the same version, in `Directory.HardSlice.props` and `.config/dotnet-tools.json`: the generated solutions restore both from NuGet.org, with their other packages.

To try a build of this repository instead, see [Try a local build of the packages](../CONTRIBUTING.md#try-a-local-build-of-the-packages).

## 2. Generate an application

In the folder of your choice:

```text
dotnet new hardslice-api --name Rooms
```

The name becomes one safe .NET namespace that names every folder, project, assembly and namespace, `hardslice.json` included: `Acme.Rooms` stays `Acme.Rooms`, `my-app` becomes `my_app` and `1Rooms` becomes `_1Rooms`. Only the output folder keeps the name as typed.

`Rooms` holds the `Bookings` sample: a `Booking` aggregate whose bookings of a room never overlap, guaranteed by PostgreSQL, and three slices, `ConfirmBooking`, `CancelBooking` and `GetBooking`, with their unit, integration and architecture tests. Its `AGENTS.md` maps the solution for an agent.

Booking dates accept timezone offsets and are normalized to UTC. Fractions smaller than a microsecond are truncated before validating the period and checking overlaps, matching PostgreSQL precision. A period whose end is no longer after its start returns 400 and is not stored.

To start from the same foundation without the sample:

```text
dotnet new hardslice-api --name Rooms --no-sample
```

`--end-of-turn` chooses what an agent waits for before it hands back, `endOfTurn.level` of `hardslice.json`, which a maintainer may change later: `light` (the build with its rules, no test), `standard`, the default (then the tests, with the integration tests that fit in 60 seconds) or `strict` (every test that the check planned). CI runs every test at each [level](agent-loop.md#the-level-of-the-end-of-a-turn).

```text
dotnet new hardslice-api --name Rooms --end-of-turn light
```

### Generating into an existing repository

A repository that already holds its documentation or other files takes the solution at its root, from that root:

```text
dotnet new hardslice-api --name Rooms --output .
```

`dotnet new` changes no file that the template does not write, so `docs/`, a `README.md` and the other files stay as they are. When a file of the template already exists, such as `AGENTS.md`, `GEMINI.md`, `.gitignore` or `.editorconfig`, it lists each one as `Overwrite`, exits with code 73 and writes nothing. Never pass `--force`, which would overwrite them: move them aside, generate, then merge what they held into the files that the application owns, such as `.gitignore`.

The instructions that another tool wrote for the agents, such as an `AGENTS.md` or a `GEMINI.md`, give way to those of the template. Move them to a file that the agent also reads, such as `AGENTS.override.md` for Codex, and keep it out of git through `.git/info/exclude` when it belongs to one machine.

`.claude/` stays protected as a whole: a file of its own there, such as an agent, a skill or the local settings, can declare hooks or turn them off, which would let an agent around the check. A file that another tool writes there, such as its command, stays out of git through `.git/info/exclude`, as the generated `.gitignore` keeps out `.claude/settings.local.json`, the personal settings of Claude Code.

## 3. Verify it

```text
cd Rooms
bash scripts/check.sh     # macOS, Linux, Git Bash
pwsh scripts/check.ps1    # Windows, PowerShell
```

Both scripts restore the local tools of `.config/dotnet-tools.json`, then run `dotnet hardslice check`. It builds the solution, then runs the unit tests, the architecture tests, every other test project of the `.slnx` whose name ends with `Tests`, and the integration tests, which start PostgreSQL with Testcontainers. Without a reachable container runtime, it stops before the integration tests and says so. Last, it fails while a `TODO(hardslice):` marker that an item template left is still in `src/` or `tests/`, and lists each file and line: replacing a failing generated test with a trivial assertion does not pass it.

It exits with `0` when the check passes, `1` when a step fails, its output left as is, and `2` on a wrong argument only: an agent must bring it back to green, with `--changed`, before it is done. The diagnostics are those of `dotnet build` and `dotnet test`, as they print them.

The tool has the version of the analyzers: `check` fails before building if `Directory.HardSlice.props` references another version of `HardSlice.Analyzers` or if `Directory.Packages.props` no longer imports it, and after building if a project did not receive the package. `Directory.Packages.props` belongs to the application: add its packages there. It has no option to skip a step. `bash scripts/check.sh --changed` (or `check.ps1 --changed`, `dotnet hardslice check --changed`) is the check of an agent, during its work and before it hands back: in a git work tree, when only module folders changed since the full check last passed, it leaves out the integration tests of the modules that neither changed nor read one that did, as [the hook at the end of a turn](agent-loop.md#hooks) does. It runs what [the level of the end of a turn](agent-loop.md#the-level-of-the-end-of-a-turn) says, `endOfTurn.level` of `hardslice.json`: at the level `standard`, the default, it holds in 60 seconds. It names the tests that it leaves to the full check. `bash scripts/check.sh --build` (or `check.ps1 --build`, `dotnet hardslice check --build`) is the verification for a hook after an edit: the incremental build of the solution with `--no-restore`, after a restore only when a project has never been restored or a file its restore reads changed since its last restore, printing the errors alone as the compiler wrote them, then the `TODO(hardslice):` markers. It builds with the MSBuild property `HardSliceCheck=build`, under which `Directory.Build.targets` skips what adds nothing to the verdict of an edit, such as an OpenAPI document written at build time, and which a target of the application reads the same way (`Condition="'$(HardSliceCheck)' != 'build'"`): the check without argument builds everything. It runs no test, says so, and never decides that the work is done. Any other argument exits with code 2. Both fit the budgets of the hooks, 10 seconds after an edit and 60 seconds before an agent hands back, as [measured](performance/analyzers.md).

To read the sheet of a rule without leaving the terminal:

```text
dotnet hardslice explain HS016
```

An unknown rule exits with code 2 and lists the rules that have a sheet.

The solution also runs the check before each commit, unless it already passed on the same files, and in CI: see [the pre-commit hook and the generated CI](agent-loop.md#before-a-commit-and-in-ci).

### When check stops on a HardSlice file

Before building, `check` reads the HardSlice files of the solution, as the templates of its own version generate them:

- `.config/dotnet-tools.json`, protected, at the root of the solution: it pins `hardslice.tool`, the version of `dotnet hardslice`.
- `Directory.HardSlice.props`, protected: one `GlobalPackageReference` to `HardSlice.Analyzers`, at the version of the tool.
- `Directory.Packages.props`, which the application owns: the versions of its packages, and the import of `Directory.HardSlice.props`.
- `hardslice.json`, protected: what the end of a turn runs, `endOfTurn`. An unknown [level](agent-loop.md#the-level-of-the-end-of-a-turn), or a limit at another level than `standard`, is an error that a maintainer fixes in the file, as `Fix:` says.

Each error that `check` prints on one of these files ends with `Fix:` and `Doc:`, a link to this section. A file that is missing, or that holds another version, usually means that the solution was generated by another template or another version of the tool: the layout of these files changed between previews, and a tool updated alone expects the layout of its own templates. Two fixes, both made by a maintainer, since they touch protected files, which the hooks of the agents refuse to edit and the generated CI refuses in a pull request without the label `hardslice-approved`:

- Bring the solution to the tool with `dotnet hardslice upgrade`, as [Upgrading a generated solution](#upgrading-a-generated-solution) describes.
- Bring the tool back to the solution. Set the `hardslice.tool` entry of `.config/dotnet-tools.json` to the version that generated the solution, the one that `Directory.HardSlice.props` references, then run `dotnet tool restore`.

An agent can make neither fix when the file is protected. When the check stops on `.config/dotnet-tools.json`, `Directory.HardSlice.props` or `hardslice.json`, the hook at the end of its turn hands it the error once in the session, then lets it hand back, so that it tells the user what a maintainer must do instead of trying again. An error on `Directory.Packages.props`, which the agent may fix, keeps the relaunches of any other failure.

After a build, `check` also fails when a project did not receive `HardSlice.Analyzers` at its restore: keep the import in `Directory.Packages.props`, and remove what removes or changes the reference, such as a `Remove`, an `Update`, a `Version` or an `ExcludeAssets` of it, or another `Directory.Packages.props` in a folder of the project.

### Upgrading a generated solution

`dotnet hardslice upgrade` brings a solution to the template of the version of the tool. From a git tree without changes, update the tool, run it, then bring the item templates of `dotnet new` to the same version before generating anything:

```text
dotnet tool update hardslice.tool --version <new version>
dotnet hardslice upgrade
dotnet new install HardSlice.Templates@<new version>
```

The upgrade generates in a template hive of its own, so the item templates that `dotnet new` serves on the machine stay at the version installed before. Until you install the new one, `dotnet new hardslice-module`, `hardslice-command` and the other item templates refuse an option that this version added, and an option that already existed generates the code of the previous version without a word. The last line of the upgrade gives that `dotnet new install`, to run from the root of the solution so that its `nuget.config` files choose the source, as for the upgrade. `dotnet new` replaces the installed version without `--force`. Then `dotnet hardslice check` warns, without failing, while the item templates installed are at another version than the tool, with the same command, and says nothing when it cannot read their version, as on a CI runner that never installed them.

- It generates `hardslice-api` again at the version of the tool, under the name of the solution, in a temporary folder and a template hive of its own, from the package sources of the `nuget.config` files of the solution. It leaves out the sample when the solution has neither `src/<App>/Features/Bookings/` nor `src/<App>.Domain/Bookings/`: `--sample` or `--no-sample` says otherwise.
- It rewrites the files that the template owns, the [protected files](agent-loop.md#protected-files) and the rule sheets of `docs/rules/`, and lists them. A change that a maintainer made to one of them is gone: `git diff` shows it, to put back while it still applies. `hardslice.json` is the exception: it gains the keys of the template that it lacks and the folders of `Shared` that the template allows, keeps its values, and the upgrade lists those that differ from the template.
- It adds the files of the template that the solution lacks. A file of the solution that has the name of an added file in another folder is listed with it: the template may have moved it, as it moved the HTTP answers from `Shared/Behaviors` to `Shared/Http`. Its diff against the new file follows, and a line says when they differ only by their namespace declaration, which leaves nothing to merge. Merge what the application changed in it into the new file, then delete it.
- It merges in three ways the other files of the template, which the application owns and changes, such as `AGENTS.md`, `Program.cs`, `AppFactory.cs` and the projects. Its base is `.hardslice/generation/`, which `dotnet new hardslice-api` and each upgrade write: the files of the application as the template generated them, without the protected files, the rule sheets, `GEMINI.md` and `.github/copilot-instructions.md`, so that no agent reads an instruction twice. The folder is protected, and no project compiles it. For each file of the application:
  - One that the application did not change is updated, and listed.
  - One that the template did not change is left, and not listed.
  - One that both changed is merged with `git merge-file`, and listed: review it with `git diff`. Where both changed the same lines, the file holds both changes between the conflict markers of git, `<<<<<<< solution`, `||||||| generation <version>` before the lines as the template generated them, `=======` and `>>>>>>> template <version>`, and is listed as a conflict to resolve. The parts that the application wrote, such as its modules in `AGENTS.md` and `Program.cs`, stay.
  - One that the application deleted stays deleted, and is listed when the template changed it: `.hardslice/generation/` then holds the new one.
  - One that the template no longer generates is deleted when the application did not change it, and listed otherwise.
  - One without a base, as in a solution generated before `.hardslice/generation/` existed, is left, and listed with its diff when it differs from the new generation: merge into it what the template changed, by hand or with the agent, and keep what the application wrote. The diff goes from the solution to the template, `-` lines in the solution only and `+` lines in the template only, with the headers of git (`diff --git a/<path> b/<path>`, `--- a/<path>`, `+++ b/<path>`) and `\ No newline at end of file` after a last line without a line break. The block of one file, cut out of the output from its `diff --git` line to the next `==> ` line, applies with `git apply`: it gives the file of the template, and the parts that the application wrote are then to put back.
  - The model snapshot of EF Core, `<Context>ModelSnapshot.cs`, merges entity by entity, never line by line. It keeps the entities of the application, gains those that the template adds, such as `OutboxMessage` of the migration `AddOutbox`, takes the changes of the template to an entity that the application did not change, and drops one that the template removed and the application kept as generated. Its base is the snapshot of `.hardslice/generation/`, or the model of the last migration of the template that the solution holds, read from its `.Designer.cs`, when the generation holds no snapshot, as without the sample before `0.3.0-preview.5`, or when no generation is recorded. The version of EF Core that wrote it is not a change, and the `using` directives of the template join those of the solution. It is listed with what the template changed in it and the command that checks it, `dotnet ef migrations has-pending-model-changes --project src/<App>`, which then finds no pending model change. When it cannot merge, because both changed the same entity or the lines around the entities, or because it is no longer in the layout that `dotnet ef` writes, it is left as is and listed with the entities to bring from its copy in `.hardslice/generation/` and the same command, rather than with a diff that would remove every entity of the application.

  A project keeps its own `UserSecretsId`, which `dotnet new` draws anew at each generation: it is neither a difference nor a conflict. Last, the new generation replaces `.hardslice/generation/`, the base of the next upgrade: a solution without one, at its first upgrade, records it then.
- It lists the files of the folders of the template, such as `scripts/`, the architecture tests or `.claude/`, that the new generation does not have: delete each one that an older template generated, and keep one that a maintainer added.
- It never revisits a file that an item template generated, such as an aggregate, a slice or their tests: the application owns it from its generation. When a version changes what such a template writes, its line in [CHANGELOG.md](../CHANGELOG.md) gives the `git grep` that finds the files to change by hand.

The only change it accepts in the git tree is the one of `.config/dotnet-tools.json` by the update of the tool, so that `git diff` then shows its own changes alone, and `git checkout` and `git clean` undo them. Its last line counts each list. It exits with `0` when no conflict and no file is left to merge, the merged files listed to review, `3` when conflicts are left to resolve or files are listed to merge or to review, `1` when it fails, before writing anything unless its output says otherwise, and `2` on a wrong command line. Then run `dotnet hardslice check`: it passes, or stops on what is left to merge. The upgrade writes protected files: an agent runs it only when its task asks for it, from a git tree without changes, resolves its conflicts in the files of the application alone, never edits a protected file by hand, and commits the result alone, in a commit that lists every protected file it changed, for a maintainer to review. Its pull request needs the label `hardslice-approved`, which only a maintainer adds.

The upgrade refuses a file that git does not track as well, since `git clean` would delete it with the files that the upgrade adds. To keep such a file out of git, such as the folder of another tool at the root of the repository, put it aside before the upgrade, and bring it back once the upgrade is merged, checked and committed. The refusal names the files and gives both commands, to run from the root of the solution:

```text
git stash push --include-untracked -- <paths>
dotnet hardslice upgrade
git stash pop
```

## 4. Run the API

Start PostgreSQL with the credentials of `src/Rooms/appsettings.Development.json`, reachable from this machine only, wait until it accepts connections, apply the migrations, then start the API in Development:

```text
docker run --detach --name rooms-postgres --env POSTGRES_PASSWORD=postgres --publish 127.0.0.1:5432:5432 postgres:18-alpine
docker exec rooms-postgres sh -c 'for i in $(seq 60); do pg_isready --quiet --host 127.0.0.1 --username postgres && exit 0; sleep 1; done; echo "PostgreSQL not ready after 60 s" >&2; exit 1'
dotnet tool restore
dotnet ef database update --project src/Rooms
dotnet run --project src/Rooms -- --environment Development --urls http://localhost:5080
```

The application never migrates its database at startup: `dotnet ef database update`, with the `dotnet-ef` version pinned in `.config/dotnet-tools.json`, creates the database and applies the migrations. The wait runs `pg_isready` over TCP inside the container for at most 60 seconds: the image first initializes the database with a server that accepts no TCP connection, then restarts it. If port 5432 is taken, publish another one and set the connection string for both `dotnet ef` and `dotnet run`, for example `ConnectionStrings__Database="Host=localhost;Port=5433;Database=rooms;Username=postgres;Password=postgres"`.

Keep a local secret, such as an API key, out of the repository with `dotnet user-secrets set <Key> <value> --project src/Rooms`: the project has its own `UserSecretsId`, Development reads the secret, and the integration tests never do.

When upgrading an existing Bookings database, `AddBookingPositivePeriodConstraint` rejects legacy rows with `"End" <= "Start"` through `CK_Bookings_Period_Positive`. Inspect those rows with `SELECT "Id", "Start", "End" FROM "Bookings" WHERE "End" <= "Start";`, restore their intended periods explicitly, then retry the migration. It never deletes or changes reservations automatically.

From another terminal, confirm a booking, then read it at the address of the `Location` header:

```text
curl -i -X POST http://localhost:5080/bookings -H "Content-Type: application/json" -d '{"roomId":"3f2b8c1e-0d4a-4b6e-9a7f-1c2d3e4f5a6b","start":"2026-12-01T09:00:00Z","end":"2026-12-01T10:00:00Z"}'
curl -i http://localhost:5080/bookings/<id>
```

The first request answers `201 Created`, the second `200 OK` with the booking. The same booking posted again answers `409 Conflict`: the room is already booked. `POST /bookings/<id>/cancel` cancels it.

With `--no-sample`, the same commands create an empty database and start an API without endpoints yet.

The API describes its endpoints in its OpenAPI document, from which a client generates its types: `curl http://localhost:5080/openapi/v1.json`. Each slice is in it without a line of its own, with the 400 of its validator, which names each field as the client writes it, such as `roomId`.

Every request passes the limit of requests of the API of `src/Rooms/Shared/Http/`: 100 requests per address and per minute, 300 per signed-in user once the API signs its users in, set in the section `RateLimiting` of `src/Rooms/appsettings.json`, then `429 Too Many Requests` with `Retry-After` until the window ends. A module added later is covered without a line of its own. Behind a proxy, such as a load balancer or the edge of a hosting platform, every request comes from the address of the proxy, and all clients would share one window. Name the proxy in `ForwardedHeaders:KnownProxies`, or the network of the platform in `ForwardedHeaders:KnownNetworks`: the API then reads the address of the client in `X-Forwarded-For` from those proxies only, and trusts no proxy by default. The integration tests lift the limit, except those that keep it with `KeepRateLimits()`. `docs/rules/HS015.md` of the solution says where a stricter limit and CORS go.

When you are done, stop the API with Ctrl+C and remove the database with `docker rm --force rooms-postgres`.

## 5. Change it

Ask your agent to read `AGENTS.md`: it says where a use case goes, how to add a slice, a module or a migration, and that the work is not done until the check script exits 0. When a rule fails, its diagnostic points to its sheet in `docs/rules/` and names the skill that fixes it.

- [Item templates](item-templates.md): the `dotnet new` commands that generate a module, an aggregate, a command, a query or a domain event, which the skills call.
- [Agent loop](agent-loop.md): what each supported agent reads, its hooks, the protected files and the skills.
- [Rules](rules.md): what each rule checks, the analysis modes and the known limits of each rule.

The integration tests of a generated solution have two helpers for the hard cases. `app.HoldBeforeCommit<TCommand>()` of `AppFactory` holds a command after its handler and before its commit, for the test of the 409 of two commands that change the same aggregate. `PostgresDatabase.CreateIsolatedAsync()` gives a test a migrated database of its own, for a job over every row that matches a rule. `AddSingletonBuiltAtStart` builds a service when the application starts, such as reference data read from files, and stops the start on invalid data, under `AppFactory` too, where `app.StartFailure<TException>()` returns the exception that stopped it.

## Deploying

The solution builds its own image, from its root:

```text
docker build --tag rooms .
docker run --rm --env PORT=8080 --publish 127.0.0.1:8080:8080 rooms
curl http://127.0.0.1:8080/health
```

The `Dockerfile` publishes `src/Rooms` in Release with the analyzers of HardSlice on, so a violation fails the image as it fails the check, and `.dockerignore` keeps out the tests, the documentation and the files of the agents. The runtime is the image of ASP.NET Core, with the time zones that `TimeZoneInfo` reads and ICU, under a user without privileges. The container listens on the port of the `PORT` variable, 8080 without it, the port that a hosting platform gives, and reads its connection string in `ConnectionStrings__Database`. Give the host `GET /health` as the health check of the deployment: it answers `Healthy` once the API has started, never reads the database, and stays out of the OpenAPI document.

The API never migrates its database. The image holds `/app/migrate`, the bundle of the migrations of EF Core built from the same commit, which applies the pending migrations to the database of `ConnectionStrings__Database`. Give it to the host as the command that runs before a deployment, such as the pre-deploy command of Railway, or run it yourself before you deploy the API that needs them:

```text
docker run --rm --env ConnectionStrings__Database='<connection string of production>' rooms /app/migrate
```

The image starts the API with a `CMD` and no `ENTRYPOINT`, so the command of the host replaces it whole.

`docs/deploying.md` of the solution lists the variables of the host, the proxy to name in `ForwardedHeaders` and the order of a migration that removes what the running version still reads. The application owns that file, the `Dockerfile` and `.dockerignore`: `dotnet hardslice upgrade` merges a later template into them in three ways.
