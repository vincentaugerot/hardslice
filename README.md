# HardSlice

**Your coding agent keeps your architecture, because the build fails when it doesn't.**

[![CI](https://github.com/vincentaugerot/hardslice/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/vincentaugerot/hardslice/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/HardSlice.Templates?label=NuGet)](https://www.nuget.org/packages/HardSlice.Templates)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

HardSlice is a .NET kit for APIs in vertical slices around a rich domain, made for teams that let AI coding agents write the code. Its architecture rules are not advice in a prompt: a violation fails `dotnet build` or `dotnet test`, and the error tells the agent how to repair it.

Works with Claude Code, Codex and GitHub Copilot CLI. Adds nothing to the runtime of your application.

## The problem

Give an agent a feature and it delivers the feature. The architecture is another story: a handler that calls the handler of another slice, an endpoint that queries the database itself, an entity with public setters, `DateTime.UtcNow` in the domain. Each shortcut passes the tests, and the codebase drifts one pull request at a time.

Instructions in `AGENTS.md` or `CLAUDE.md` help until the context grows long or the shortcut looks tempting. Code review catches the drift late, if at all, once agents write most of the code.

## How HardSlice stops it

The rules run as Roslyn analyzers and architecture tests, so breaking one breaks the build. Each error is written for the agent that has to fix it: it names the offending symbol, the expected fix, the skill that applies it and the sheet of the rule.

```text
HS016: 'CancelBookingHandler' in slice 'Bookings/CancelBooking' uses 'ConfirmBookingHandler' from slice 'Bookings/ConfirmBooking'. Slices never reference each other. Fix: move the shared rule into a domain aggregate, raise a domain event, or use the public contract of module 'Bookings'. Skill: extract-to-domain. Doc: 'docs/rules/HS016.md'.
```

The agent reads it and repairs the design instead of working around it. Around the rules, a generated solution sets up the whole loop:

1. **Templates.** The agent generates each module, aggregate, command or query with `dotnet new`, already in its place, with tests that fail until the business logic is written.
2. **Feedback after each edit.** A hook hands the agent the build errors of the files it just changed.
3. **No way around the rules.** The hook refuses an edit of the files that set the rules: analyzer settings, architecture tests, hooks. A suppression needs a written justification.
4. **No early hand-back.** The agent keeps working while the check fails at the end of its turn.

A pre-commit hook and a GitHub Actions workflow run the same check, so a human gets the same guarantee as the agent.

## Try it in five minutes

You need the .NET 10 SDK, a Docker-compatible container runtime for the integration tests, and Bash or PowerShell 7. The generated API runs on PostgreSQL, the only database supported for now, and its integration tests start their own in a container.

```text
dotnet new install HardSlice.Templates@0.3.0-preview.4
dotnet new hardslice-api --name Rooms
cd Rooms
bash scripts/check.sh     # or: pwsh scripts/check.ps1
```

The check builds the solution and runs its unit, architecture and integration tests around a `Bookings` sample module (`--no-sample` leaves it out). It exits 0. Now open your agent in `Rooms` and give it a feature:

```text
Read AGENTS.md, then let a guest extend a confirmed booking by a number of nights.
```

The agent generates the slice with a template, completes it, and is not done until the check passes. To see the guard rails, ask it for a shortcut, such as having `CancelBooking` call the handler of `ConfirmBooking`, and watch the build refuse it.

[Getting started](docs/getting-started.md) has every step in detail, how to run the API against PostgreSQL, and how to generate into an existing repository. [Item templates](docs/item-templates.md) lists the eight element templates and their options.

## Built with HardSlice: Ottawa vs Gatineau

[Ottawa vs Gatineau](https://ottawavsgatineau.com) compares what a household keeps each year on either side of the river, Ontario or Quebec: taxes and contributions, childcare, benefits, rent or property tax, transport, each figure with its source. It is a real public application, written largely by Claude Code and Codex, task after task, on the published HardSlice packages: 8 modules and about 1,900 tests. Its [source is on GitHub](https://github.com/vincentaugerot/ottawavsgatineau).

Every time HardSlice got in the way, the agent wrote it down in a [friction log](https://github.com/vincentaugerot/ottawavsgatineau/blob/main/docs/hardslice-friction.md): 69 entries so far, 45 of them already closed by a HardSlice ticket. That log drives the next preview.

## Evidence

- [Agent fix demonstrations](demos/agent-fix/README.md): for each blocking rule, a solution that breaks it fails with exactly the diagnostic of that rule, the reference fix passes, and every known workaround (a suppression, a lowered severity, a changed test) is rejected. Claude Code fixed four of them, guided only by the diagnostic and its rule sheet. CI replays them on every push.
- [Add-feature demonstration](demos/add-feature/README.md): Claude Code, Codex and Copilot CLI each delivered the same business request (a module, two aggregates, a command, a query and a domain event with its reaction) through the templates, with the check green and no protected file changed, as a verifier proves from their recorded traces.
- [Analyzer cost](docs/performance/analyzers.md): on a solution of 21 modules, the analyzers add about 0.2 s to an incremental build after an edit.

These are demonstrations, not a benchmark: each agent ran once. A public benchmark of agents with and without HardSlice is the next milestone.

## What you get

| Part | What it does |
|---|---|
| `hardslice-api` solution template | An ASP.NET Core API in vertical slices around a separate domain project, with PostgreSQL, EF Core, a small in-house mediator and FluentValidation, its unit, integration and architecture tests, a limit of requests by address, its OpenAPI document, a `Dockerfile` and a health check for production, and the `Bookings` sample or none. |
| Eight item templates | A module, an aggregate, a child entity, a value object, a command, a query, a domain event and the condition of a scheduled command, each generated in its place with its tests. |
| `HardSlice.Analyzers` | Roslyn analyzers that report the rules at build time and in the IDE. |
| Architecture tests | The rules that span projects, modules and test folders, in every generated solution. |
| `dotnet hardslice` | A local tool: `check` runs the whole verification, `explain` prints the sheet of a rule, `hook` runs the hooks of the agents, `protected` lists the protected files, `upgrade` brings a solution to a newer version of the template. |
| Agent kit | `AGENTS.md` and the instruction file of each agent, six skills, the hooks of Claude Code, Codex and Copilot CLI, a pre-commit hook and a GitHub Actions workflow. |

## Supported agents

| Agent | Reads | Level today |
|---|---|---|
| Claude Code | `.claude/CLAUDE.md`, which imports `AGENTS.md` | native: the hooks of `.claude/settings.json` |
| Codex | `AGENTS.md` | native: the hooks of `.codex/hooks.json`, once approved in `/hooks` |
| GitHub Copilot CLI | `AGENTS.md`, `.github/copilot-instructions.md` and `GEMINI.md` | native: the hooks of `.github/hooks/hardslice.json` |
| Gemini CLI | `GEMINI.md`, which imports `AGENTS.md` | fallback: the agent follows `AGENTS.md`, which tells it to run the check before it finishes |

[Agent loop](docs/agent-loop.md) details the hooks, the protected files and the skills.

## Rules

Twenty-two rules keep the slices apart, the domain pure and the handlers honest. Each generated solution carries their sheets in `docs/rules/`, and `dotnet hardslice explain <rule>` prints them. [Rules](docs/rules.md) explains the analysis modes and the known limits of each rule.

<details>
<summary>The twenty-two rules</summary>

| Rule | Checks | Reported by |
|---|---|---|
| [HS000](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS000.md) | Every suppression of a HardSlice rule in source, `#pragma warning disable` or `[SuppressMessage]`, carries a `// hardslice-justification: <reason>` comment of at least ten characters on its line or the line above. HS000 itself cannot be suppressed. | Analyzer at build time, test projects included |
| [HS001](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS001.md) | The domain project depends on the base class library only: no EF Core, ASP.NET Core or dependency injection. | Architecture tests |
| [HS003](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS003.md) | An endpoint never reaches the database: it sends a command or a query through `IMediator`. | Analyzer at build time |
| [HS004](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS004.md) | A slice `Features/<Module>/<Slice>/` holds one request named after it (`<Slice>Command` or `<Slice>Query`), its handler `<Slice>Handler`, its static endpoint `<Slice>Endpoint` and, if any, its validator `<Slice>Validator`, or, for a reaction slice, one domain event handler `<Slice>Handler` without request nor endpoint, and for an effect slice, one after-commit handler `<Slice>Handler`. A system command, which only the application sends, has no endpoint, and a type of its module sends it. No request, handler or validator lives outside a slice, and the folder and the namespace of a slice hold the same types. | Analyzer at build time |
| [HS005](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS005.md) | A command handler returns an identifier, a DTO of values or nothing: never an entity, directly, in a collection, an array, a tuple, a generic envelope such as `Result<T>` or a DTO. | Analyzer at build time |
| [HS006](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS006.md) | A query handler never writes through EF Core, never turns tracking back on nor reconfigures it, never calls `Find`, and starts each query that materializes an entity with `AsNoTracking()` in the handler itself, the queries it passes to a rule of the domain included. The hosted services of a slice and the conditions of a recurring command follow the same rule. | Analyzer at build time |
| [HS007](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS007.md) | An entity, root or child, has no `set` or `init` accessor reachable from outside its assembly, not even through a public interface, and no public field that is not `readonly`: its state changes through its methods. | Analyzer at build time |
| [HS008](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS008.md) | An aggregate references another aggregate by its identifier only: neither its root nor its child entities hold another root, directly, in a collection, an array or a generic type, not even another instance of the same type. A child entity may reference the roots that reach it and any child entity. | Analyzer at build time |
| [HS009](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS009.md) | A domain event, a type that implements `IDomainEvent` in any project, is a `record` or a `record struct`. | Analyzer at build time |
| [HS010](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS010.md) | The domain and the slices never read the system clock (`DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow`): handlers inject `TimeProvider` and pass the instant to the domain. A slice never waits with `Task.Delay` nor times with `new PeriodicTimer` without `TimeProvider`. | Analyzer at build time |
| [HS011](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS011.md) | Code never blocks on asynchronous work (`.Result`, `.Wait()`, `GetAwaiter().GetResult()`) and never declares `async void`, lambdas converted to `void` delegates included. | Analyzer at build time |
| [HS012](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS012.md) | A module uses another module only through its public contract. | Architecture tests |
| [HS013](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS013.md) | Every command with parameters has a validator. | Architecture tests |
| [HS014](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS014.md) | Every command handler, every domain event handler and every after-commit handler has a test at the path of its slice. | Architecture tests |
| [HS015](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS015.md) | The endpoint of a slice is mapped in its slice, on the group of its module, by a method its module calls, and returns `TypedResults`. | Analyzer at build time |
| [HS016](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS016.md) | A slice never uses a type of another slice, and its handlers, validator and endpoint stay `internal`. | Analyzer at build time, and architecture tests |
| [HS017](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS017.md) | `Shared` stays cross-cutting: it never depends on `Features`, and holds only the folders `hardslice.json` allows. | Architecture tests |
| [HS018](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS018.md) | The tests of a slice are at the same path under `tests/`, and every slice has some. | Architecture tests |
| [HS019](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS019.md) | A domain event is named as a past fact: the last word of its name ends with `ed` or is an irregular past participle of the sheet's list (`BookingPaid`). A naming convention, never blocking. | Analyzer suggestion in the `All` mode |
| [HS020](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS020.md) | Only an after-commit handler receives the port of an external effect: a command handler, a query handler or a domain event handler never takes in its constructor a type that implements `IExternalEffect`, nor `SmtpClient`, directly or held by a generic type or an array. | Analyzer at build time |
| [HS900](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS900.md) | `hardslice.json` is usable: it declares `"version": 1`, the version of its format, and the contracts `IEntity`, `IAggregateRoot`, `IDomainEvent`, `ICommand<T>`, `IQuery<T>` and `IRequestHandler<,>`, and each one exists in its declaring assembly. | Analyzer at build time |
| [HS901](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS901.md) | A type has one role: never both an entity and a domain event, a command and a query, or an entity and a request. | Analyzer at build time |
| [HS902](src/HardSlice.Templates/content/hardslice-api/docs/rules/HS902.md) | Every domain type EF Core maps as an entity implements `IEntity` or `IAggregateRoot`. | Analyzer at build time |

</details>

## Status and limitations

**Preview.** The latest preview on NuGet.org is `0.3.0-preview.4`. A preview may change its rules, its templates and its commands from one preview to the next, but a generated solution keeps the versions it was generated with, and `dotnet hardslice upgrade` moves it to a newer one. The three packages, `HardSlice.Templates`, `HardSlice.Analyzers` and `HardSlice.Tool`, share one version. The [changelog](CHANGELOG.md) says what each version brings. To try the code of `main` before the next preview, [build the packages locally](CONTRIBUTING.md#try-a-local-build-of-the-packages).

- Only solutions generated by `hardslice-api` are supported. Adding HardSlice to an existing solution is planned for v0.5.
- PostgreSQL is the only database for now, and the template relies on it: an exclusion constraint keeps two confirmed bookings of a room from overlapping, even under concurrent requests, and the `xmin` system column carries the concurrency token of each aggregate. SQL Server is planned for v1.0 as a choice at generation, with its own way to keep these guarantees. Aspire comes in the same version. Document databases, such as Cosmos DB or MongoDB, are not planned before v1.0: an aggregate fits a document well, but the template draws its guarantees from one relational transaction per command, the reactions to domain events included.
- Domain events are handled inside the transaction of the command, without outbox nor bus: an external effect that a rollback must cancel, such as an e-mail, has no mechanism yet.
- Gemini CLI stays at the fallback level: it could not be tried, as it no longer serves personal Google accounts.
- The hooks, the pre-commit hook and the generated CI stop accidental drift, but they are not a security boundary until the branch is protected.

The limits of each rule, of the item templates and of the agent loop are in [Rules](docs/rules.md), [Item templates](docs/item-templates.md#limitations) and [Agent loop](docs/agent-loop.md#limitations).

## Roadmap

| Version | Brings |
|---|---|
| v0.4 | A public, reproducible benchmark of agents with and without HardSlice. |
| v0.5 | Adoption of an existing solution, layered or in slices: `init`, `map`, `baseline` with a ratchet, `report`. |
| v0.6 | A benchmark of layers against vertical slices for agents. |
| v1.0 | Stable packages, a documentation site, a choice of database at generation (PostgreSQL or SQL Server), an Aspire option, Azure Pipelines. |
| After v1.0 | Document databases, Cosmos DB first, in a second solution template. They need an outbox first, which also gives external effects a mechanism under PostgreSQL, and wait for a real project that asks for them. |

The [delivery plan](docs/design/plan.md), in French, details each version.

## Contributing, security and license

Feedback from a real project is what shapes each preview: open an issue when HardSlice gets in your way, the way Ottawa vs Gatineau does.

- [Contributing](CONTRIBUTING.md): build, test, conventions, and how to try a local build of the packages.
- [Security](SECURITY.md): how to report a way around the protections in private.
- [Documentation](docs/README.md): every page, in English, and the design documents, in French.
- License: [MIT](LICENSE).
