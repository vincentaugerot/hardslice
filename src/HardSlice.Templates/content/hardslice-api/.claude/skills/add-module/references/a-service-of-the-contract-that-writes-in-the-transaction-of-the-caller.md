# A service of the contract that writes in the transaction of the caller

A module may write its own aggregates for a command of another module, in the transaction of that command, such as `IQrCodes.AssignAsync(kind, ownerId)` that a command of `Fleet` calls to give a new machine its code: the code commits or rolls back with the machine. The contract holds the interface, and an `internal sealed` class of the folder of the module implements it, changes the aggregates through `AppDbContext` and their methods, and is registered as a scoped service in `Add<Module>Module`, `services.AddScoped<IQrCodes, QrCodeAssignments>()`. The handler of the caller injects the interface, and the pipeline of its command saves and commits what the service wrote. The service never calls `SaveChangesAsync`, never opens a transaction and never sends a request, as a service of the contract that two slices share (`add-slice`, [One use case behind two triggers](../../add-slice/references/one-use-case-behind-two-triggers.md)). An aggregate that only such a service creates, with no slice in its module, keeps its mapping, its concurrency token and its `<Aggregate>ConfigurationTests`, whose test of the 409 waits for the first method that changes it (`add-aggregate`).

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
