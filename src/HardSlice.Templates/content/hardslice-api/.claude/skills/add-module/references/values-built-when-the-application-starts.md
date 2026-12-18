# Values built when the application starts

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
