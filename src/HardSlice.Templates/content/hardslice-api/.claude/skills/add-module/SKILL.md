---
name: add-module
description: Adds a module to this HardSlice solution with dotnet new hardslice-module, registers it in Program.cs and in the map of AGENTS.md, then runs the check. Use when asked to add a module, a bounded context or a new business area, such as Catalog or Billing, before its aggregates and slices exist. Also use when a module loads a store or builds values when the application starts, such as reference data read from files, from its own store or from that of another module, for a service of its public contract or a module without aggregate, for the codes that its API reads and writes or that another module reads, for a link to the request of one of its slices, for a module whose computation takes the results of others, for a service of its contract that writes in the transaction of the caller, for a task that each module joins with its own part, such as a purge or demonstration data, for the tests of a module that others extend, and for ASP.NET Core Identity in a module.
---

# Add a module

A module is a business area: its domain in `src/MyApp.Domain/<Module>/`, its slices in `src/MyApp/Features/<Module>/`, and its public contract `<Module>Module.cs`, the only types other modules may use. `hardslice-module` creates the contract alone, and the templates of its aggregates and slices create the folders of its domain and of its tests as they fill them: never write them by hand.

Run every command from the root of the solution, the folder of `MyApp.slnx`. If the solution was never built, run `dotnet build` first: the template reads the web project.

## Steps

1. Name the module after the business area, in PascalCase and without the `Module` suffix: `Catalog`, not `CatalogModule`. Check in `AGENTS.md` (Modules and slices) that no module already covers it.
2. Generate it:

   ```text
   dotnet new hardslice-module --project src/MyApp/MyApp.csproj --name <Module>
   ```

   Add `--route <route>` only when its endpoints must answer under a group other than the name in kebab-case, such as `--route meeting-rooms`, never with the prefix of the routes of the solution, such as `/api`: the template puts it before the route, and warns when `--route` repeats it. The contract holds it in its constant `Route`, prefix included, under which the tests that the `add-slice` skill generates call their slices. Add `--require <policy>` when an authorization policy of `src/MyApp/Shared/Http/` covers every endpoint of the module, such as `--require Policies.Admin`, its constant, or the name of the policy, written as a string: the contract chains `.RequireAuthorization(Policy)` on its group, holds the policy in `<Module>Module.Policy.cs`, and the slices that `add-slice` generates in the module send the client of that policy in their tests and test their 401, as [Protected endpoints](../add-slice/SKILL.md#protected-endpoints) says. Add `--environment Development` for a module whose endpoints only the developer calls, such as the preview of a document: the contract maps its group in that environment alone, out of the OpenAPI document, holds it in `<Module>Module.Environment.cs`, and the slices that `add-slice` generates in the module run their integration tests in it, `new AppFactory(database).InEnvironment(<Module>Module.Environment)`, whose settings come before those of `src/MyApp/appsettings.Development.json`. Its services stay registered in every environment. If the template refuses, read its message, fix the argument and run it again: a refusal prints `created successfully` first, then fails with exit code 105 and creates nothing.
3. Copy the three lines it prints into `src/MyApp/Program.cs`, at the places it names: the `using`, `builder.Services.Add<Module>Module();` before `var app = builder.Build();`, and `app.Map<Module>Module();` before `app.Run();`. Change nothing else in that file. Its endpoints come in the OpenAPI document of the API, `GET /openapi/v1.json`, without a line of their own: to group them under the name of the module there, chain `.WithTags("<Module>")` on `MapGroup(Route)` in `Map<Module>Module`.
4. Add the module to the "Modules and slices" map of `AGENTS.md`, its name in backticks followed by `: no slice yet.`, in place of the line `- None yet: ...` for the first module.
5. Run the check, and fix the code until it exits 0:

   ```text
   bash scripts/check.sh --changed     # macOS, Linux, Git Bash
   pwsh scripts/check.ps1 --changed    # Windows, PowerShell
   ```

   It runs the integration tests that your change concerns, as [Verify](../../../AGENTS.md#verify) says: the full check runs in CI, and before the commit once the pre-commit hook is on.

6. Continue with the `add-aggregate` skill for its first aggregate, then `add-slice` for each use case. A module may start without aggregate, with value objects and enumerations of its domain only (`add-aggregate`, [Value objects](../add-aggregate/SKILL.md#value-objects)): the first `hardslice-value-object` creates its domain folder and its test folder, and the group of `Map<Module>Module` stays unused until its first slice.

## The public contract of a module

The contract of a module is what the other modules and its own slices may use, in the namespace `MyApp.Features.<Module>` at the root of `src/MyApp/Features/<Module>/`: `<Module>Module` and its `Route`, its integration events, and the services that several slices or modules read, such as a store of reference data that builds the value objects of its domain, a computation that two slices run, or an interface that another module implements. A slice never belongs to it (HS012). No template generates a service of the contract: write it by hand, register it in `Add<Module>Module`, as a singleton built at start when it loads data (below), and put its unit tests in `tests/MyApp.Tests/Features/<Module>/`, the test folder of the module (HS018). A store that builds the types of the domain of one module belongs to the contract of that module, even when several modules read it: `Shared/Persistence` keeps the stores of bytes, such as a file or object store, that know no type of the domain (HS017).

An enumeration of the domain that the API of a module reads or writes, such as a workplace or the level of a source, has a code in the requests and the responses, such as `ottawa`, never the name nor the number of its member. A static class of the contract, named after the module, such as `ComparisonNames`, holds the code of each member, reads a code into its member and writes a member as its code, written by hand. The validators of the slices check a code with it, their handlers translate it, and their responses write it, so that each value keeps one code in the whole API. Its unit tests, in the test folder of the module, check that each member defined has a code and that each code reads back to its member.

Another module may read that class too, to check and translate a parameter that names a code of this module, such as the number of bedrooms of a dwelling that a query of `Comparison` takes, read with `HousingNames` of the contract of `Housing`: the class belongs to the public contract, which HS012 lets every module use. Its validator checks the code with that class and its handler translates it there, so that the code stays that of its module in the whole API, never a copy of the codes in the module that reads them, nor a class of codes of its own for the same enumeration.

The same class builds a link to the request of a slice of the module when the domain gives its values, such as the query string of `GET /comparisons` that compares the household of an archetype, by a method beside the codes, such as `ComparisonNames.QueryOf(household)`: the codes that the link holds are those of the class, and a contract service or another slice that needs the link calls it. The method never uses the query, a type of the slice: it writes each key as `[AsParameters]` binds it, the name of the property of the query in camelCase, and its test, in the folder of the slice, passes each link through the validator of the slice, as `add-slice` says in [A link to the request of a slice](../add-slice/SKILL.md#a-link-to-the-request-of-a-slice).

A module whose computation needs the results of other modules, such as benefits computed on the net income that the taxes of a household give, takes them as parameters of its domain, and the service that composes the modules chains them: it computes the taxes, then passes their results to the benefits. Its contract builds its values from its own data at start, and never reads the contracts of those modules to compute their results itself. Its domain still uses their value objects, such as `Money`, since the domain belongs to no module (HS012).

## A service of the contract that writes in the transaction of the caller

A module may write its own aggregates for a command of another module, in the transaction of that command, such as `IQrCodes.AssignAsync(kind, ownerId)` that a command of `Fleet` calls to give a new machine its code: the code commits or rolls back with the machine. The contract holds the interface, and an `internal sealed` class of the folder of the module implements it, changes the aggregates through `AppDbContext` and their methods, and is registered as a scoped service in `Add<Module>Module`, `services.AddScoped<IQrCodes, QrCodeAssignments>()`. The handler of the caller injects the interface, and the pipeline of its command saves and commits what the service wrote. The service never calls `SaveChangesAsync`, never opens a transaction and never sends a request, as a service of the contract that two slices share (`add-slice`, [One use case behind two triggers](../add-slice/SKILL.md#one-use-case-behind-two-triggers)). An aggregate that only such a service creates, with no slice in its module, keeps its mapping, its concurrency token and its `<Aggregate>ConfigurationTests`, whose test of the 409 waits for the first method that changes it (`add-aggregate`).

Its integration tests, in the test folder of the module, such as `tests/MyApp.IntegrationTests/Features/<Module>/QrCodeAssignmentsTests.cs`, play the caller: a scope of the application, a transaction begun as the pipeline begins it, the call, then the save and the commit, as `TransactionBehavior` makes them, and the rows read back from another context. A second test rolls the transaction back and finds no row, and a test per refusal saves the same way and asserts its exception, such as the `DbUpdateException` of a unique index, which the pipeline answers with 409:

```csharp
// tests/MyApp.IntegrationTests/Features/<Module>/QrCodeAssignmentsTests.cs, a test of the class that receives PostgresDatabase database
[Fact]
public async Task Assigns_a_code_in_the_transaction_of_the_caller()
{
    var ownerId = Guid.NewGuid();
    await using var app = new AppFactory(database);
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    await using (var transaction = await db.Database.BeginTransactionAsync(TestContext.Current.CancellationToken))
    {
        await scope.ServiceProvider.GetRequiredService<IQrCodes>().AssignAsync("test-tool", ownerId, TestContext.Current.CancellationToken);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
    }

    await using var reader = database.CreateDbContext();
    (await reader.Set<QrCode>().SingleAsync(code => code.OwnerId == ownerId, TestContext.Current.CancellationToken)).Kind.ShouldBe("test-tool");
}
```

## A task that each module joins with its own part

A task of one module over the data of every module, such as the purge of the history or the demonstration data that a reset writes again, is an extension point of the contract of the module that runs it: an interface, such as `IHistoryPurge` in the contract of `Scheduling`, that each module implements for its own rows and registers in `Add<Module>Module`, `services.AddScoped<IHistoryPurge, FileHistoryPurge>()`. The command of the task receives `IEnumerable<IHistoryPurge>` and calls each part in its transaction, as `IEmailOutbox` writes the rows of `Emails` in the transaction of a command of another module. The module of the task depends on none of the parts, and a module removed takes its part with it. A part changes or deletes only the rows of its own module, as `add-aggregate` says in [Rows deleted in bulk](../add-aggregate/SKILL.md#rows-deleted-in-bulk): no rule checks it.

- The test of the task never lists the parts that the application registers: it registers parts of its own, in an instance derived with `WithWebHostBuilder`, such as two parts that count what they receive, and checks what the task does with them, their order, their counts and its logs. Each module tests its part in its own test folder, on rows of its own: a module that adds its part adds its test, and changes no test of another module. A test that reads every part registered, such as the names that the task logs, asserts its own with `ShouldContain`.
- A part that reads what another part wrote, such as the rentals that need the customers and the machines of the demonstration, runs after it: give the interface a property that orders the parts, which the task sorts on, and save after each part, `await db.SaveChangesAsync(cancellationToken)`, in the transaction of the task, so that a query of the next part reads the rows of the one before. The save keeps the domain events of the aggregates that it deletes, published with the others before the commit (`add-aggregate`, [Saving before the commit](../add-aggregate/SKILL.md#saving-before-the-commit)). Never look for what another part wrote in `db.Set<T>().Local`, nor by a name that two parts must keep the same, and never write the aggregates of another module to spare a part.

## A pipeline behavior or metadata of a module

A behavior that runs around every command without touching the slices, such as a journal of activity that reads `ICurrentUser` of another module, belongs to the module that owns it, never to `Shared/Behaviors`, which never depends on `Features` (HS017). It is an `internal` class of the folder of the module, an `IPipelineBehavior<TCommand, TResponse>` constrained as `TransactionBehavior` is, `where TCommand : ICommand<TResponse>`, registered in `Add<Module>Module` at its stage, whatever the place of the module in `Program.cs`:

```csharp
services.AddPipelineBehavior(typeof(ActivityLogBehavior<,>), PipelineStage.InTransaction);
```

`PipelineStage.BeforeValidation` sees every request, those that the validation refuses included, `BeforeTransaction` the valid ones outside any transaction, and `InTransaction` runs around the handler, inside the transaction of the command: what it writes through `AppDbContext` commits with the command, and nothing remains of a command rolled back. Never register it with `AddScoped(typeof(IPipelineBehavior<,>), ...)`, whose place depends on the order of the lines. Its integration tests send a command that succeeds and check what it wrote, and a command that fails after its handler, held with `app.HoldBeforeCommit<TCommand>()` or refused by its aggregate, and check that nothing is left.

What such a module needs to know about each command, such as its label in the journal, is declared by the module of the command, next to its registration, with a record of `Shared/Messaging` that depends on no module, such as `ActivityLabel`: `services.AddCommandMetadata<RenameRoomCommand, ActivityLabel>(new("Room renamed"))`. The reading module receives `ICommandMetadata<ActivityLabel>` and calls `TryGet(typeof(TCommand), out var label)`, and `All` lists every declaration: the module of the command never depends on the reading module, which may be removed with the declarations alone. A second declaration of the same type for one command fails the resolution of `ICommandMetadata<T>`. When every command must declare one, an integration test of the reading module lists the `ICommand<TResponse>` types of the assembly of the application and checks that `All`, resolved from `app.Services`, holds each, so that a new command without declaration fails the check.

## Values built when the application starts

A module that loads a store from files and checks it, such as reference data embedded in the web project, or that builds its own values from the store of another module, registers it in `Add<Module>Module` with a factory that the host runs when it starts:

```csharp
services.AddSingletonBuiltAtStart(provider => TaxationReference.From(provider.GetRequiredService<ReferenceCatalog>()));
```

The factory runs once every module is registered, so the order of the lines of `Program.cs` does not matter, and it reads the public contract of the other module from the provider. An exception it throws stops the application before its first request, and fails the start of every `AppFactory` of the integration tests: data that the domain refuses never wait for the request that reads them. A setting that a job needs is checked by the condition of its command instead, as `add-slice` says, so that a missing key only holds the job back.

`AddSingletonBuiltAtStart` never writes to the database. Rows that the module declares in its code, such as its lists of values, and that the database must hold from the start without a later start rewriting them, are created by a system command sent at start, `dotnet new hardslice-command --at-start`, registered with `RecurringSchedule.AtStart()`: one cycle when the application starts, with its retries and the journal of the cycles, that creates what is missing and writes nothing otherwise, as `add-slice` says. A store built at start may check the declarations first, so that a wrong one stops the application.

Several modules that translate files of the same store, such as the reference data of a catalog, share one reader of those files, which gathers every error with its file and its JSON path. It belongs to the public contract of the module that owns the store, next to the store, such as a `ReferenceReader` beside `ReferenceCatalog` in the contract of `Sources`: never in the module that read the files first, whose other types HS012 forbids to the others, nor in a copy per module, which would drift. Each module keeps the translation of its own files into its domain.

Under test, each host of `AppFactory` builds these services when it starts, from the stores that its test registers: a host that changes nothing of the application builds them once, then serves test after test. A test that replaces a store with `WithWebHostBuilder` and `ConfigureTestServices`, such as a small catalog, rebuilds every service built at start from it, in its module and in the others: give that store data that every one of their factories accepts, or register those services too, built from it, otherwise every request of the test fails at `CreateClient()`. The test of data that a factory refuses reads its exception, with its message, through `app.StartFailure<TException>()`:

```csharp
using var app = new AppFactory(database).WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
    services.AddSingleton(new ReferenceCatalog([new ReferenceFile("data/2026/rates.json", "{}")]))));

app.StartFailure<ReferenceDataException>().Message.ShouldBe("data/2026/rates.json: $.rate is missing.");
```

## Integration tests of a module

`new AppFactory(database)`, used as is, runs on a host that the tests share in turn, started once: a test of the module creates its own rows, reads only those, and replaces a service of the module, such as a fake of an external effect, in an instance derived with `WithWebHostBuilder`, which starts a host of its own. A store of the module outside the database, such as a folder of files, is given per host in `ConfigureWebHost` of `AppFactory`, as its comment says, and each test writes there under names of its own.

What the module makes slow on purpose in production, for its security, such as the hash of a password by ASP.NET Core Identity or the derivation of a key, is set lower for the integration tests in `ConfigureWebHost` of `AppFactory`, for the environment `IntegrationTests` alone, such as `services.Configure<PasswordHasherOptions>(options => options.IterationCount = 1)` in its `ConfigureTestServices`: never in the code of the application nor in its settings, which production reads. A test of that cost itself, such as the format of a stored hash, reads it from the options of its instance.

## Tests of a module that others extend

The shared database of the tests holds what every module and every test wrote, the reference data that each module creates at start included. A test of a module that other modules extend, such as the lists of values that each module declares, the parts of a purge or the kinds of codes that each module gives, checks only what it declares itself: its own rows, found by their keys, or `ShouldContain`, never `ShouldBe([...])` on everything that a query, a task or a registration returns. Otherwise the first module that declares a list, a part or a kind breaks a test that it never touched.

- The data that a test declares, such as a list of values or a kind of code, takes a key under the prefix `test-`, reserved for the tests, such as `test-colors` or `test-tool`, never a key that a module may declare one day, such as `machine`.
- A test that must read the whole of a table, such as the count of a purge or of a cycle, takes a database of its own, `await database.CreateIsolatedAsync()`, as `add-slice` says in [The tests of a job over every row that matches a rule](../add-slice/SKILL.md#the-tests-of-a-job-over-every-row-that-matches-a-rule).
- The data that a module creates at start, with `hardslice-command --at-start`, is asserted by the keys that the module declares, never as the whole table: the tests of another module may have created other rows before.
- A test of a module that needs the reference data of another, such as a type of customer that `ValueLists` holds, creates what it needs or completes it, under a key of its own, and reads it again when a concurrent test wrote it first: never rely on the cycle at start of the other module.

## Identity in a module

ASP.NET Core Identity keeps its users in the module that owns them, such as `Auth`, never in `Shared`: `AppDbContext` never derives from `IdentityUserContext<TUser>`, which would make `Shared/Persistence` use a type of a module (HS017).

- The user of Identity, such as `AppUser : IdentityUser<Guid>`, is a type of the folder of its module, `src/MyApp/Features/<Module>/`, never of the domain, and HS902 does not count it as an entity. A rule on the members, such as a role or a deactivation, lives in an aggregate of the domain that holds the identifier of the user, such as `Member`.
- The module maps the user in `AppUserConfiguration.cs`, an `IEntityTypeConfiguration<AppUser>` that names its table, such as `builder.ToTable("Users", "identity")`, then adds its migration. Map the user alone for a sign-in by password: no table of claims, logins or tokens until a use case needs one.
- `Add<Module>Module` registers Identity on a store that never saves by itself, so that a user created or changed by a command is written in the transaction of the command and rolls back with it: `services.AddIdentityCore<AppUser>()`, then `services.AddScoped<IUserStore<AppUser>>(provider => new UserOnlyStore<AppUser, AppDbContext, Guid>(provider.GetRequiredService<AppDbContext>()) { AutoSaveChanges = false })`. Add `Microsoft.AspNetCore.Identity.EntityFrameworkCore` to `Directory.Packages.props` and to the web project.
- The authentication scheme, its cookie and the policies stay in `Shared/Http` (`docs/rules/HS015.md`), and the keys of Data Protection in `Shared/Persistence`, which knows no type of the module. A command that opens a session returns it, and its endpoint writes the cookie, as `add-slice` says in [An HTTP effect of a command](../add-slice/SKILL.md#an-http-effect-of-a-command). The tests set the hash of the passwords lower, as above.

## Never

These are the workarounds of [Forbidden](../../../AGENTS.md#forbidden); if the check cannot pass without one, stop and explain the conflict instead.

- Write `<Module>Module.cs` yourself, create an empty folder of the module ahead of its files, with a `.gitkeep` or otherwise, or rename the generated contract.
- Make a module use a type of another module outside its public contract, such as a slice or a mapping.
- Build a store while the services are registered, or read back from the `IServiceCollection` an instance that another module registered: register it with `AddSingletonBuiltAtStart`.
- Suppress a HardSlice diagnostic, lower its severity or turn the analyzers off.
- Create, edit or delete a protected file: the list of [Forbidden](../../../AGENTS.md#forbidden) names them all.
