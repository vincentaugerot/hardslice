# AGENTS.md

MyApp is an ASP.NET Core API organized in vertical slices around a rich domain. HardSlice enforces this architecture at build time: a violation fails `dotnet build` or `dotnet test`, whoever wrote the code.

## Project map

| Path | Contains |
|---|---|
| `src/MyApp.Domain/` | The contracts that classify domain types: `IEntity`, `IAggregateRoot` (an entity that records its domain events) and `IDomainEvent`. |
| `src/MyApp.Domain/<Module>/` | Aggregates, value objects and business rules. Depends on the base class library only. |
| `src/MyApp.Domain/<Module>/Events/` | Domain events raised by the module aggregates. |
| `src/MyApp/Features/<Module>/<Slice>/` | One use case: its command or query, validator, handler and endpoint. Or one reaction to a domain event, inside the transaction of its command or after its commit: its handler. |
| `src/MyApp/Features/<Module>/` | Registration of the module (`<Module>Module.cs`), EF Core mapping of its aggregates and child entities (`<Aggregate>Configuration.cs`, `<Entity>Configuration.cs`) and the public contract shared by its slices. |
| `src/MyApp/Shared/Messaging/` | The in-house mediator: `IMediator`, `ICommand<T>`, `ISystemCommand<T>`, `IQuery<T>`, `IRequestHandler<,>`, `IDomainEventHandler<>`, the scheduled commands (`AddRecurringCommand`) and the outbox (`IAfterCommitHandler<>`, `IExternalEffect`). |
| `src/MyApp/Shared/Behaviors/` | The mediator pipeline every request goes through, in order: logs, validation, then one transaction per command, which publishes its domain events before it commits. |
| `src/MyApp/Shared/Http/` | The HTTP pipeline: answers to unreadable requests, validation errors and domain errors, limit of requests, forwarded headers, `GET /openapi/v1.json`, `GET /health`. Authentication schemes, authorization policies and CORS go here too, never in a module (`docs/rules/HS015.md`). The supervision of the application, such as an error tracker, goes in the folder `Monitoring` of `Shared`, which `hardslice.json` allows and the template leaves empty. |
| `src/MyApp/Shared/Persistence/` | `AppDbContext`, its registration and the migrations, and the stores outside the database that several modules use. It declares no module type: a store that builds the domain types of a module goes in the contract of that module. `AddSingletonBuiltAtStart` builds a service when the application starts (`add-module`). |
| `tests/MyApp.Tests/` | Unit tests of the domain, the validators and `Shared`, at the same path as the code they test. |
| `tests/MyApp.IntegrationTests/` | Tests on a real PostgreSQL (Testcontainers), at the same path as the slice they test. `new AppFactory(database)` lends one host to a test at a time: a test reads only the rows it created, and replaces a service in an instance derived with `WithWebHostBuilder`. It reads no user secret, starts no hosted service of the application, names each one it removed in the logs, and lifts the limits of requests: the skills say how a test keeps them. |
| `tests/MyApp.ArchitectureTests/` | Architecture tests of HS001, HS012, HS013 and HS016 to HS018, on the compiled assemblies and the test sources. |
| `docs/rules/` | One sheet per HardSlice rule: what it forbids and how to fix it. |
| `hardslice.json` | Configuration of HardSlice: the `contracts` that classify the types, the folders allowed in `Shared`, the paths whose change alone skips the check in CI. |
| `.editorconfig`, `Directory.Build.props`, `Directory.Build.targets` | Severity of the rules, all of them on (`HardSliceAnalysisMode`), and what the build supplies to the item templates and to the architecture tests. |
| `.config/dotnet-tools.json` | Local tools: `dotnet-ef` and `dotnet hardslice`. |

Modules and slices:

<!--#if (!NoSample) -->
- `Bookings`: `ConfirmBooking`, `CancelBooking` (commands), `GetBooking` (query). Mapping: `BookingConfiguration`. Public contract: `BookingsModule`, which registers and maps the module; no type for other modules yet.
<!--#else -->
- None yet: start with [Adding a first module](#adding-a-first-module).
<!--#endif -->

## Golden rules

1. For a use case, read its slice and the aggregate it uses, nothing else. A slice is the folder `Features/<Module>/<Slice>/` and its namespace, nothing outside: one request `<Slice>Command` or `<Slice>Query`, `<Slice>Handler`, `<Slice>Validator` if any, and the static class `<Slice>Endpoint` (HS004). A system command, sent by the application alone, such as a job, has no endpoint. A slice that reacts to a domain event, in the transaction or after the commit, holds its `<Slice>Handler` alone.
2. A slice never uses a type from another slice, and its handlers, validator and endpoint stay `internal` (HS016). Share through the domain, a domain event or the public contract of the module.
3. A module uses another module only through its public contract: the types directly in `MyApp.Features.<Module>` (HS012). A slice may still read the aggregates of another module with `AsNoTracking()`, joined to its own, but never writes them (`docs/rules/HS012.md`).
4. Business rules live in the domain aggregates, not in handlers or endpoints: an entity has no public setter, `init` accessor or writable field, and its state changes through its methods (HS007). A rule computed from values, such as a rate, lives in a value object of the module, a `sealed record` that `dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module <Module> --name <Name> --fields <Name>:<Type>[,...]` generates with its values and their tests. An aggregate holds another aggregate by its identifier only, `Guid RoomId` and never `Room Room`, from its root and from its child entities (HS008). An endpoint never reaches the database: it sends a command or a query through `IMediator` (HS003). It is mapped in its slice, on the group of its module, and returns `TypedResults` (HS015).
5. A command handler returns an identifier, a DTO of values or nothing: never an entity, not even in a collection, a `Result<T>` or a DTO (HS005). A query handler never writes, never calls `Find` nor `AsTracking`, starts each query that loads an entity with `AsNoTracking()`, and projects to a DTO of values: a read that loads no entity, such as `AnyAsync`, `CountAsync` or a projection to values, needs no `AsNoTracking()` (HS006).
6. The domain project references nothing but the base class library (HS001). Every aggregate root implements `IAggregateRoot`, every child entity `IEntity` (HS902). A domain event is a `sealed record` named as a past fact, `OrderShipped` and never `ShipOrder`.
7. `Shared` holds cross-cutting code only, never a use case, in the folders `hardslice.json` allows, and never depends on `Features` (HS017).
8. Every behavior change comes with a test at the same path as the code it covers. Every slice has at least one test at its path under `tests/` (HS018), and every command with parameters has a validator (HS013).
9. The domain and the slices never read the system clock (`DateTime.UtcNow`, `DateTimeOffset.UtcNow`...): a handler injects `TimeProvider` and passes the instant to the domain as a parameter (HS010).
10. Asynchronous work is awaited all the way up: never `.Result`, `.Wait()`, `GetAwaiter().GetResult()`, nor `async void`, an async lambda given to an `Action` included (HS011).
11. Never weaken a rule to make the build pass: see [Forbidden](#forbidden).
<!--#if (NoSample) -->

## Adding a first module

Use the skills `add-module`, then `add-aggregate`, then `add-slice` for each use case. They run, from the root of the solution:

1. `dotnet new hardslice-module --project src/MyApp/MyApp.csproj --name <Module>`: the public contract `src/MyApp/Features/<Module>/<Module>Module.cs` alone: the templates below create the folder of its domain and its test folders. Add the lines it prints to `Program.cs`.
2. `dotnet new hardslice-aggregate --project src/MyApp/MyApp.csproj --module <Module> --name <Aggregate>`: the aggregate, its `<Aggregate>Id`, its mapping and its unit tests. Rename its factory method `Create` after the business fact, give it its state and its rules, map that state, and add the migration it prints: see [Changing the database](#changing-the-database). Then add its slices as below, and the module to the map above.
<!--#endif -->

## Adding a slice

Use the skill `add-slice`, which holds every option of the templates, and `add-domain-event` for a fact other code reacts to. Each template runs from the root of the solution, refuses a missing module or an existing element (it then prints `created successfully`, fails with exit code 105 and creates nothing), never edits a file, prints the lines to add, and leaves `TODO(hardslice):` markers: the check fails while one is left.

1. Check whether the aggregate already owns the business rule. If not, add it to the aggregate with its unit test. A broken rule throws `DomainException`, answered with 400. A rule broken by the current state, such as a duplicate, throws `ConflictException`, answered with 409. A rule on one field that only the handler can check throws `FieldException(field, message)`, answered as a failure of the validator.
2. Generate the slice with its tests, never by hand:

   ```text
   dotnet new hardslice-command --project src/MyApp/MyApp.csproj --module <Module> --name <Slice> --route <route> --parameters <Name>:<Type>[,...]
   dotnet new hardslice-query --project src/MyApp/MyApp.csproj --module <Module> --name <Slice> --route <route> --aggregate <Aggregate>
   ```

   Always pass `--route`, relative to the group of the module and named after the resource rather than the use case (`--route versions`, not `import-schedule`), `--route /` for the group itself (`POST /waitlist` in the module `Waitlist`, where `--route waitlist` maps `/waitlist/waitlist`), and `--method PUT`, `PATCH` or `DELETE` for a command that replaces, changes or deletes it (`POST` by default). Read `add-slice` before any other case: a command without parameters, a job, a file, a list that filters select, a page, figures.
<!--#if (!NoSample) -->
   Follow `ConfirmBooking` and `GetBooking`. A slice holds:
<!--#else -->
   A slice holds:
<!--#endif -->
   - a public request: an `ICommand<TResponse>` when it changes state, an `ISystemCommand<TResponse>` when only the application sends it, an `IQuery<TResponse>` when it only reads. The response type is exact (invariant), matching its handler and pipeline;
   - an `internal` validator, an `AbstractValidator<TRequest>`, required for a command with parameters, that checks the shape of the input. A failure is answered with 400 naming the fields as the client writes them, such as `year`, before the handler runs. A command without parameters, an empty record, has none: never an empty validator;
   - an `internal` handler that reaches aggregates through `AppDbContext.Set<T>()`. A command handler never calls `SaveChangesAsync`: each command runs in one transaction that the pipeline saves and commits, and any exception rolls it back, detaching tracked entities. The unique index of a key and the concurrency token `RowVersion` of an aggregate already answer concurrent commands with 409. An effect that survives a rollback, such as an e-mail or a payment, never happens in a command, a query or a reaction (HS020): the aggregate raises a domain event, and an after-commit handler produces the effect once the command has committed (`add-domain-event`). A query handler projects into its public DTO with `Select`, outside any transaction, and answers an unknown id with `null`, a 404;
   - an `internal` endpoint class, except for a system command, whose `Map(RouteGroupBuilder group)` maps the endpoint on the group of the module. It sends the request through `IMediator` and declares its responses as its return type, built with `TypedResults`, such as `Task<Results<Ok<T>, NotFound>>` (HS015).
3. Register the slice in `<Module>Module.cs` with the lines the template prints. A forgotten registration fails `ProgramTests`, which names the type.
4. Replace every `TODO(hardslice):` marker with the logic and real assertions, an invalid request included for a command with parameters. The tests live at the path of the slice in `tests/MyApp.Tests/Features/<Module>/<Slice>/` and `tests/MyApp.IntegrationTests/Features/<Module>/<Slice>/`: renaming or moving a slice moves them too.
5. Add the slice to the map above, then verify.

## Changing the database

1. Map each aggregate and child entity in its module, in fluent API, as `dotnet new hardslice-aggregate` and `dotnet new hardslice-entity` generate it: never add EF Core attributes or references to the domain, and never declare module types in `AppDbContext`. An aggregate that never changes, a value object stored in the row of its entity and rows deleted in bulk, such as a purge, follow `add-aggregate`.
2. After any mapping change, add a migration, and read it before applying it: the change of a table that holds rows comes as drops and adds that lose them, to rewrite as a conversion in both directions (`add-aggregate`). A constraint EF Core cannot model, such as an exclusion constraint, goes in a migration through `migrationBuilder.Sql`. Never edit a migration that may already be applied.

   ```text
   dotnet tool restore
   dotnet ef migrations add <Name> --project src/MyApp --output-dir Shared/Persistence/Migrations
   ```

3. The application never migrates its database at startup. Apply migrations with `dotnet ef database update --project src/MyApp`, which reads `ConnectionStrings:Database`. In production, apply them before you deploy the API that needs them, as `docs/deploying.md` says. Integration tests apply them to their own container and fail if the model has changes missing from the migrations.

## Running the API

`src/MyApp/appsettings.Development.json` points to a local PostgreSQL. After a first build or check:

```text
docker run --detach --name myapp-postgres --env POSTGRES_PASSWORD=postgres --publish 127.0.0.1:5432:5432 postgres:18-alpine
docker exec myapp-postgres sh -c 'for i in $(seq 60); do pg_isready --quiet --host 127.0.0.1 --username postgres && exit 0; sleep 1; done; echo "PostgreSQL not ready after 60 s" >&2; exit 1'
dotnet tool restore
dotnet ef database update --project src/MyApp
dotnet run --project src/MyApp -- --environment Development --urls http://localhost:5080
```

The second command waits, for at most 60 seconds, until PostgreSQL accepts TCP connections. Override the connection string with the `ConnectionStrings__Database` environment variable. Keep a local secret, such as an API key, out of the repository with `dotnet user-secrets set <Key> <value> --project src/MyApp`: Development reads it, the integration tests never do. `docs/deploying.md` says how the API runs in production: its image, its proxy, its health check and its migrations. Running the API is never a substitute for the check script.

## Verify

```text
bash scripts/check.sh --changed     # macOS, Linux, Git Bash
pwsh scripts/check.ps1 --changed    # Windows, PowerShell
```

Run it once, when the whole task is done, before you commit or hand back, then again only after a fix. During the work, `scripts/check.sh --build` builds and prints the errors alone, those of the rules included, and `dotnet test --project tests/MyApp.IntegrationTests --filter-class "*<Class>"` runs the tests of one class. Both scripts restore the local tools, then run `dotnet hardslice check --changed`: it builds the solution (restoring if needed), then runs the unit tests, the architecture tests, every other test project of the `.slnx` whose name ends with `Tests`, and the integration tests. When what changed since the last check that passed, or since the main branch of `origin`, reaches some modules only, these are the ones of those modules, of the modules that read them and of no module. It runs nothing when a check already passed on the same files. Integration tests need a Docker-compatible container runtime: without one, the check stops before them and says so. Last, it fails while a `TODO(hardslice):` marker is left in `src/` or `tests/`, and lists each one. It exits with code 1 on any failure, its output left as is, and 2 on a wrong argument.

**You are not done until the check script exits 0.** Do not hand back, report success or commit while it fails. If it cannot pass without breaking a rule, stop and explain the conflict instead. Do not run the full check, the same script without argument, on top of it: CI runs it, and the pre-commit hook where it is on. Run it only when the task asks for it or to reproduce a failure that one of them reports.

Once a human turns it on in their clone, with `chmod +x .githooks/pre-commit` (macOS, Linux) then `git config core.hooksPath .githooks`, `.githooks/pre-commit` runs `scripts/check.sh --commit`, the full check unless it already passed on the same files, and refuses a commit while it fails: never turn it on yourself, nor skip it with `--no-verify`. CI, `.github/workflows/hardslice.yml`, runs the full check on every push to `main` and every pull request, but one that changes only the paths of `ci.pathsIgnore` in `hardslice.json`, those of `docs/` by default.

## Agent kit

Codex reads this file only. Each other agent also reads its own file, which holds only what is specific to it:

- `.claude/CLAUDE.md` for Claude Code, which imports this file;
- `GEMINI.md` for Gemini CLI, which imports this file;
- `.github/copilot-instructions.md` for GitHub Copilot, which reads this file and `GEMINI.md` too.

Skills, in `.claude/skills/` and their copies in `.agents/skills/`, which every agent reads: `add-module`, `add-aggregate`, `add-slice` and `add-domain-event` generate their element with its template; `extract-to-domain` moves a business rule from the slices into its aggregate; `fix-architecture-violation` fixes a HardSlice failure from the sheet of its rule. A task that needs several of them runs the check of [Verify](#verify) once, after the last one.

## Fixing a HardSlice failure

A HardSlice failure starts with its rule, `HS` and three digits, reported by the build or by the architecture tests.

1. Read the diagnostic: it names the offending symbol, the rule, the expected fix, the skill to use after `Skill:` and the sheet after `Doc:`. Use that skill.
2. Open the sheet, `docs/rules/<rule>.md`, or print it with `dotnet hardslice explain <rule>`, and apply the first fix that matches.
3. Build again with `scripts/check.sh --build`, then run the check script once every failure is fixed, with `--changed`.

`HS900`, or a message starting with `hardslice.json:`, means the configuration or one of its contracts is missing or invalid: restore them, never adapt them to the code.

## Forbidden

Fix the code, never the rule. Never make a HardSlice diagnostic or an architecture test pass by:

- suppressing it: `#pragma warning disable`, `[SuppressMessage]` (HS000 fails a suppression without justification), `<NoWarn>`, `<WarningsNotAsErrors>`;
- lowering its severity: `dotnet_diagnostic.HS016.severity` in `.editorconfig` or `.globalconfig`, or turning off `TreatWarningsAsErrors`;
- editing `.editorconfig` or `hardslice.json`, for example to allow a new folder in `Shared`;
- turning analyzers off: `<RunAnalyzers>false</RunAnalyzers>`, `<RunAnalyzersDuringBuild>false</RunAnalyzersDuringBuild>` or a `HardSliceAnalysisMode` other than `All`, in a project, in `Directory.Packages.props` or in a `Directory.Build.rsp`;
- removing, editing or downgrading `HardSlice.Analyzers`: its reference in `Directory.HardSlice.props`, the import of that file in `Directory.Packages.props`, a `Remove`, `Update` or `ExcludeAssets` of it in a project or a props file, or the `hardslice.tool` entry of `.config/dotnet-tools.json`;
- deleting, skipping or editing tests in `tests/MyApp.ArchitectureTests/`, or editing `scripts/check.sh` and `scripts/check.ps1`;
- changing `HardSliceGetTestInputs` in `Directory.Build.targets` to hide tests behind different compilation symbols or source paths;
- an empty validator, an empty test or a placeholder file written only to satisfy HS013 or HS018;
- any other workaround listed in the rule sheets of `docs/rules/`, such as reflection, a public handler or moving a slice's type into the module namespace.

Protected files: `.editorconfig`, `.globalconfig`, `Directory.Build.props`, `Directory.Build.targets` and `Directory.Build.rsp` in any folder; `hardslice.json`, `Directory.HardSlice.props`, `.config/dotnet-tools.json`, `.claude/CLAUDE.md`, `.github/workflows/hardslice.yml`, `Directory.Solution.props`, `Directory.Solution.targets` and `nuget.config` at the root; everything in `scripts/`, `tests/MyApp.ArchitectureTests/`, `.claude/skills/`, `.agents/skills/`, `.githooks/` and `.hardslice/generation/`.
Never edit nor create one: CI fails a pull request that changes one without the label `hardslice-approved`, which only a maintainer adds.
If the task needs one, stop and explain the conflict.
Run `dotnet hardslice upgrade`, which rewrites them from a newer template, only when the task asks for it, from a git tree without changes, then the `dotnet new install` of its last line.
Resolve its conflicts in the files of the application alone, and never edit a protected file by hand.
Commit its result alone, in a commit that lists every protected file it changed, for a maintainer to review.
Never run it on your own initiative.
A package of the application needs none: add its version to `Directory.Packages.props`, which the application owns, and its `PackageReference` to the project that uses it.

An exception requires an explicit decision from a maintainer, written next to the suppression as `// hardslice-justification: <reason>` (HS000). Never write one yourself.
