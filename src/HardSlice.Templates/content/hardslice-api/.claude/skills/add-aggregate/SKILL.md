---
name: add-aggregate
description: Adds an aggregate to a module of this HardSlice solution with dotnet new hardslice-aggregate, a child entity of an aggregate with dotnet new hardslice-entity, or a value object of a module with dotnet new hardslice-value-object, gives it its state, its invariants and their unit tests, maps it and adds its migration, then runs the check. Use when asked to add an aggregate, an entity, a business object or a table that slices will create, change or read, such as a Product in a Catalog module, its parts, such as the lines of an order, or children written in bulk. Also use when a mapping changes a table that already holds rows, when an entity stores its state in another shape than the one it shows, in private fields, or a value object in the columns of its row, with their index, when two commands change the same aggregate at once, for a rule over several aggregates, a save before the commit, an aggregate never changed, such as a trace, rows deleted in bulk, and for an enum, a domain service or periods of effect.
---

# Add an aggregate

An aggregate is the root of a consistency boundary in `src/MyApp.Domain/<Module>/`: it holds the business rules of its state, which changes only through its methods. The template creates the aggregate, its identifier `<Aggregate>Id`, its EF Core mapping in `src/MyApp/Features/<Module>/<Aggregate>Configuration.cs`, its unit tests in `tests/MyApp.Tests/Domain/<Module>/` and the integration test of its concurrency token in `tests/MyApp.IntegrationTests/Features/<Module>/<Aggregate>ConfigurationTests.cs`: never write that structure by hand.

A child entity has an identity of its own but belongs to one aggregate, such as the lines of an order: `dotnet new hardslice-entity` generates it, its identifier, its mapping and its unit tests, as [Child entities](references/child-entities.md) says.

Run every command from the root of the solution, the folder of `MyApp.slnx`. If the solution was never built, run `dotnet build` first: the template reads the web project.

## Steps

1. The module must exist: `src/MyApp/Features/<Module>/<Module>Module.cs`. If it does not, use the `add-module` skill first.
2. List the state of the aggregate and its invariants: the rules that every instance must respect, such as a required name or a positive price. A value with its own rules, such as a period or an amount, becomes a value object of the module, a `record` that checks them when it is built, generated as [Value objects](references/value-objects.md) says. A part with an identity of its own becomes a child entity, generated once the root exists. Another aggregate is held by its identifier only, `CategoryId CategoryId` and never `Category Category`.
3. Generate it, with `--table <Table>` only when the table is not the name of the aggregate followed by `s`:

   ```text
   dotnet new hardslice-aggregate --project src/MyApp/MyApp.csproj --module <Module> --name <Aggregate>
   ```

   Add `--singleton` for one row in the whole application, such as the settings of the company, read without identifier and created at its first save: its identifier is the constant `<Aggregate>.SingletonId`, in `<Aggregate>.Singleton.cs`, which `Create` gives, and its configuration tests check that two first saves at the same time store one row. Its queries and commands find it by that file and need no identifier, as the `add-slice` skill says.

   If the template refuses, read its message, fix the argument and run it again: a refusal prints `created successfully` first, then fails with exit code 105 and creates nothing. It refuses, among others, a name that a module, a namespace or a common type already has, such as `Rooms` or `Task`: name the aggregate after one instance, such as `Room` or `WorkItem`.
4. Complete the aggregate in `src/MyApp.Domain/<Module>/<Aggregate>.cs`:
   - rename the factory method `Create` after the business fact, such as `Register` or `Open`, and take the state of the new aggregate as parameters;
   - throw a `DomainException` for each invariant they break, answered with 400, or a `ConflictException` for a rule that the current state breaks, answered with 409;
   - keep every property without public setter nor `init` accessor: add a method for each change of state, which checks the same invariants;
   - an instant comes as a parameter, never from the system clock.
5. Replace the `TODO(hardslice):` marker of `tests/MyApp.Tests/Domain/<Module>/<Aggregate>Tests.cs` with real assertions: the state given by the factory method, then one test per invariant it refuses (`Should.Throw<DomainException>`), and the same for each method you added.
6. Map the state in `src/MyApp/Features/<Module>/<Aggregate>Configuration.cs`, in fluent API: column types, lengths and required values that match the invariants. A state that the table stores in another shape than the one the aggregate shows lives in private fields, as [Mapping private fields](references/mapping-private-fields.md) says. Keep the line `builder.Property<uint>("RowVersion").IsRowVersion();`: it is the concurrency token of the aggregate, as [Concurrent changes](references/concurrent-changes.md) says, and `<Aggregate>ConfigurationTests` fails without it. `RowVersion` is the name of the token: a business version of the aggregate takes another name, such as `Revision`. Name every public property of the aggregate in the mapping: EF Core maps by itself a property with a setter, but a property without setter only once the mapping names it, and `<Aggregate>ConfigurationTests` fails on a property it does not map. A property that the table does not store, such as a value computed from the others, is ignored with `builder.Ignore` and listed in `NotStored` of that test. The test passes as generated: add the integration tests of the mapping next to it. `AppDbContext` applies the mapping by itself: there is nothing to register. Never add EF Core attributes or references to the domain.
7. Add the migration that the template printed, once the mapping is complete:

   ```text
   dotnet tool restore
   dotnet ef migrations add Add<Table> --project src/MyApp --output-dir Shared/Persistence/Migrations
   ```

   Read the generated migration: it must create the table of the aggregate and nothing else. Its column `xmin` is the concurrency token, which Npgsql never creates: PostgreSQL gives that system column to every table, and the migration only records the token in the model snapshot. A change of a table that already holds rows follows [Changing the shape of stored rows](references/changing-the-shape-of-stored-rows.md). A constraint EF Core cannot model goes in it through `migrationBuilder.Sql`. If you change the mapping again before committing, remove the migration with `dotnet ef migrations remove --project src/MyApp` and add it again; never edit a migration that may already be applied.
8. Add the aggregate to the entry of its module in the "Modules and slices" map of `AGENTS.md`, as `Mapping: <Aggregate>Configuration`.
9. Once the whole task is done, after the last skill that it needs, run `bash scripts/check.sh --changed` (Windows: `pwsh scripts/check.ps1 --changed`), and fix the code until it exits 0, as [Verify](../../../AGENTS.md#verify) says.

10. Continue with the `add-slice` skill for each use case that creates, changes or reads the aggregate.

## Cases

Read the file of a case when the task has it, and only then:

- [Child entities](references/child-entities.md)
- [Value objects](references/value-objects.md)
- [Enumerations of the domain](references/enumerations-of-the-domain.md)
- [A computation that composes several value objects](references/a-computation-that-composes-several-value-objects.md)
- [A value object that several modules use](references/a-value-object-that-several-modules-use.md)
- [Concurrent changes](references/concurrent-changes.md)
- [An invariant over several aggregates](references/an-invariant-over-several-aggregates.md)
- [An aggregate that never changes](references/an-aggregate-that-never-changes.md)
- [Children written in bulk](references/children-written-in-bulk.md)
- [Saving before the commit](references/saving-before-the-commit.md)
- [Rows deleted in bulk](references/rows-deleted-in-bulk.md)
- [Changing the shape of stored rows](references/changing-the-shape-of-stored-rows.md)
- [A value object stored in the row of its entity](references/a-value-object-stored-in-the-row-of-its-entity.md)
- [Mapping private fields](references/mapping-private-fields.md)

## Never

These are the workarounds of [Forbidden](../../../AGENTS.md#forbidden); if the check cannot pass without one, stop and explain the conflict instead.

- Write the aggregate, a child entity, a value object, their identifiers or their mappings yourself, or remove `IAggregateRoot` or `IEntity`.
- Give the aggregate a public setter, an `init` accessor or a public field to make a slice or a test simpler.
- Put an invariant in a handler, a validator or an endpoint instead of the aggregate.
- Remove the concurrency token `RowVersion` from a mapping, or add, change or remove a child from outside its root, which its token would then not cover.
- Write children in bulk before their root, through a connection or a transaction of your own, or under a deferred or a missing foreign key.
- Protect a rule over several aggregates with their concurrency tokens alone, or count them before the lock of the rule.
- Delete in bulk the rows of another module, through a connection or a transaction of your own, or without the domain checking the counts deleted.
- Apply a migration that drops or changes a table holding rows without converting them, in both directions, or raise the command timeout in the connection string of the application.
- Make a mapped private field public, or show the array it holds, so that a slice or a test reaches it.
- Leave an empty test or an assertion that checks nothing in place of the `TODO(hardslice):` marker.
- Suppress a HardSlice diagnostic, lower its severity or turn the analyzers off.
- Create, edit or delete a protected file: the list of [Forbidden](../../../AGENTS.md#forbidden) names them all.
