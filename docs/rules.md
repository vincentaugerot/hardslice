# Rules

The [table of the rules](../README.md#rules) says what each rule checks and what reports it. This page says how they are reported, how to choose which analyzer rules are on, and what each rule cannot see.

## How a rule is reported

- **Analyzer rules** (HS000, HS003 to HS008, HS010, HS011, HS015, HS016, HS020, HS900 and HS902) come from the `HardSlice.Analyzers` package. They fail `dotnet build`, and show in the IDE as you type.
- **Architecture tests** (HS001, HS012, HS013, HS016 to HS018) live in `tests/<App>.ArchitectureTests/` of every generated solution. They fail `dotnet test` and the check scripts, not `dotnet build`, and do not depend on the analysis mode.
- HS900 and HS902 report a `hardslice.json` that the analyzers cannot use, or a domain type mapped by EF Core that it does not classify. They are reported only when an active rule depends on the classification of types.

Every message names the offending symbol, the rule in one sentence, the expected fix, the [skill](agent-loop.md#skills) that fixes it and the sheet of the rule:

```text
HS016: 'CancelBookingHandler' in slice 'Bookings/CancelBooking' uses 'ConfirmBookingHandler' from slice 'Bookings/ConfirmBooking'. Slices never reference each other. Fix: move the shared rule into a domain aggregate, raise a domain event, or use the public contract of module 'Bookings'. Skill: extract-to-domain. Doc: 'docs/rules/HS016.md'.
```

Each generated solution carries the sheets in `docs/rules/`, at the path its diagnostics announce, and `dotnet hardslice explain <rule>` prints them. A sheet says what the rule forbids, how to fix a violation, and which workarounds are forbidden.

## Analysis modes

The MSBuild property `HardSliceAnalysisMode` chooses which analyzer rules are on: `Minimum`, `Recommended` (when it is not set) or `All`. A generated solution sets `All` in its `Directory.Build.props`. A mode turns a rule on or off, never changes its severity, and a `dotnet_diagnostic.<rule>.severity` line of `.editorconfig` takes precedence over it, except for HS000. Any other value fails the build with the list of modes.

| Rule | `Minimum` | `Recommended` | `All` |
|---|---|---|---|
| HS000 | error | error | error |
| HS003 | error | error | error |
| HS004 | – | error | error |
| HS005 | – | error | error |
| HS006 | – | error | error |
| HS007 | error | error | error |
| HS008 | – | error | error |
| HS010 | error | error | error |
| HS011 | error | error | error |
| HS015 | – | error | error |
| HS016 | error | error | error |
| HS020 | – | error | error |
| HS900, HS902 | error | error | error |

A dash means the mode turns the rule off: `Minimum` keeps the rules that assume neither the shape of a slice, the messaging of the template nor its aggregates referenced by identifier, plus HS016. `All` and `Recommended` hold the same rules today: a rule that does not suit every solution would be in `All` alone. HS000 is not configurable: no mode, `.editorconfig` line or `<NoWarn>` turns it off.

## Why each rule is here

A rule costs friction to every agent and every developer, so it stays only when what it catches would break the application or the isolation of its modules, or when another rule cannot work without it. The evidence comes from the [benchmark](../bench/), where two models each wrote the same features in 15 runs without guidance, and from the sessions of agents on three real applications. With the guidance, with or without the checks of the time, none of the 60 other runs broke a rule: the rules are there for the day when the guidance is not followed.

| Rules | What they prevent |
|---|---|
| HS016, HS012 | slices and modules that depend on each other, the first design violation of the agents without guidance, new in 6 runs with Claude Sonnet 5.5 and 5 with Claude Haiku 5.5 |
| HS018 | a use case without a test, new in 4 and 2 runs |
| HS004 | a slice whose request, handler or endpoint is named or placed another way, new in 3 and 3 runs: the registration, the tests and the other rules find each piece by its place |
| HS015 | an endpoint written and never mapped, met 41 times during real work, which nothing else reports before a client calls it |
| HS001, HS003, HS005, HS007, HS008, HS017 | business rules that leave the domain, and entities that leave it through a response, a setter or another aggregate |
| HS006, HS010, HS011, HS013, HS020 | defects at run time that the tests often miss: a query that writes, a clock that no test controls, a thread blocked, an input without validation, an e-mail sent by a command that then fails |
| HS902, HS900, HS000 | rules that go silent: an entity mapped without its contract, met in 1 run with Haiku, a broken `hardslice.json` and a suppression that nobody justified hide the violations of the others |

Four rules of the first previews are gone. HS009 (a domain event is a record), HS019 (the name of an event) and HS901 (a type has one role) caught nothing in any of these runs nor sessions. HS014 (each handler has a test) reported the missing tests that HS018 reports, which now asks for a test and no longer for a file alone. Their numbers are never used again.

## Known limitations, rule by rule

- `HardSlice.Analyzers` is supported only in a solution generated by `hardslice-api`, whose `docs/rules/` holds the sheets its diagnostics point to. A solution keeps the template it was generated from, and the versions of `HardSlice.Analyzers` and `HardSlice.Tool` it pins.
- HS900, HS004 for a system command that its module never sends, and HS015 for an endpoint its module never maps, are reported at the end of the analysis of a project: the IDE shows them with full solution analysis only.
- **HS000** checks the suppressions written in source only: `<NoWarn>`, `<WarningsNotAsErrors>` and the severities of `.editorconfig` and `.globalconfig` are not detected, since the analysis modes turn rules off through a global config themselves. Review and the CI of the solution protect these files. It checks the form and the length of a justification, never whether the reason is true.
- **HS003** reads the body of the endpoint only: the methods it calls are not followed, and a delegate stored in a variable or declared in another assembly is not analyzed.
- **HS004** checks the slices of the project that declares them, by the namespaces `<Assembly>.Features.<Module>.<Slice>` and the folders below the project directory: the name and the number of the files of a slice are free, and generated code is not checked. A reaction slice is recognized by its domain event handler, and an effect slice by its after-commit handler, once `hardslice.json` declares the contract `afterCommitHandler`. A system command counts as sent when a type of its module creates it or names it as a generic argument: whether that type runs, a hosted service its module registers for example, is not checked. That part of the rule is reported at the end of the analysis of a project.
- **HS005** follows the declared types of the response: an entity typed `object` or `dynamic`, held by a non-public member or reached through the members of a library type is not detected, and a generic handler whose response is an unconstrained type parameter is not analyzed.
- **HS006** analyzes only the code of the query handlers, and of the hosted services and the conditions of recurring commands declared in a slice, without control flow. A hosted service or a condition declared in `Shared` or at the root of a module is not examined, and a condition is recognized only through the `IRecurringCommandCondition<TCommand>` declared beside the `requestHandler` contract. In that code, a query obtained from a field, a parameter or a helper that receives no query, a local reassigned other than as `query = query.<operators>`, a compiled query and a write made in a helper or through another library are not analyzed. A composition, such as a rule of the domain from `IQueryable<T>` to `IQueryable<TResult>`, is followed through the queries the handler passes to it, never through its body: one that creates its own source or ignores the queries it receives is not detected. An `AsNoTracking()` added by a conditional reassignment guarantees nothing, and the global `UseQueryTrackingBehavior` is not read.
- **HS007** checks each entity in the project that declares it, by the accessibility of its accessors and fields: a write by reflection, through a public mutable collection the entity exposes, or by a public method that only assigns its parameter is not detected.
- **HS008** checks each entity in the project that declares it, by the declared types of its properties and fields: a root held through `object`, an unclassified interface, a type parameter or the members of another type is not detected. The owners of a child entity are the roots of the same project that reach its type: a child that no root reaches, or a reference from a child to a root of another project, is not reported, and the rule reads types, not instances.
- **HS010** checks the domain project, recognized by its entity contract in `hardslice.json`, and the slices only, and reports a `Task.Delay` or a `new PeriodicTimer` without `TimeProvider` in the slices only: the module, `Shared` and `Program.cs` are not checked, and the methods they declare that a slice calls are not followed. `TimeProvider.System` is not reported.
- **HS011** recognizes the blocking members of tasks and their awaiters only: `Thread.Sleep`, `SemaphoreSlim.Wait`, synchronous APIs and the methods the code calls in other assemblies are not followed, and a task never awaited is not reported.
- **HS015** checks the endpoints mapped under `Features` only, and accepts the result types of `Microsoft.AspNetCore.Http.HttpResults` only: a custom `IResult` is reported. The module must call the method of the slice that maps the endpoint, not a helper of it.
- **HS016** is analyzed within one assembly: slices and modules are folders of the web project.
- **HS020** reads the parameters of the constructors of the command, query and domain event handlers only. An effect that goes through no port marked `IExternalEffect` is not detected, such as a `POST` by an `HttpClient`, which is never reported since a command may read from outside, and neither is a port resolved from a service provider or received through another service. Without the contract `externalEffect` in `hardslice.json`, only `SmtpClient` is reported.

## Limitations of the generated application

- PostgreSQL is the only database. SQL Server and Aspire orchestration are planned for v1.0.
- A domain event has two kinds of reactions. A domain event handler runs inside the transaction of the command, before its commit, and its failure cancels the command. An after-commit handler produces an external effect once the command has committed, through the outbox: one message per handler, written in the transaction of the command, then published by a background service of the application, at least once and in no guaranteed order, so the effect passes the key of its message to the external service for its idempotency. There is no bus, and no asynchronous reaction inside the application. A handler that sends a request through `IMediator` fails at runtime. An external effect inside the transaction is detected only when it goes through a port marked `IExternalEffect`, or `SmtpClient` (HS020).
- The generated application has a Development configuration only: no production settings, authentication or deployment.
- CI runs on Linux: `scripts/check.ps1` is verified with PowerShell 7 on Linux, not on Windows.
- The adoption of existing solutions (`dotnet hardslice init`, `map`, `baseline`, `report` and `verify`) is planned for v0.5.
