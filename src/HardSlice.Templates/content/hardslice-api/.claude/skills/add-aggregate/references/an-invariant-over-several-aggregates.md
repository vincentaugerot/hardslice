# An invariant over several aggregates

A rule that holds over several aggregates of a module, such as a team that always keeps an active manager, belongs to no single aggregate, and the concurrency token of one row does not protect it: two commands that each deactivate one of the last two managers each count two, each change a different row, and both commit. The team is left without a manager.

1. The domain still decides. The method of the aggregate receives what it needs of the others as a parameter, such as `member.Deactivate(at, activeManagers)`, which throws a `ConflictException` when the member is the last active manager. Its unit tests pass each count.
2. The handler, or the service of the contract that the slices of the rule share (`add-slice`), takes a transaction lock before it counts, `await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({ManagersLock})", cancellationToken);`, with a `long` constant for the rule, released by the commit or the rollback of the command. Then it counts, loads the aggregate and calls its method. Every command that can break the rule takes the same lock before its read: they run one after the other, and the second counts what the first committed. A rule that holds per group, such as per team, locks the group alone, `pg_advisory_xact_lock({ManagersLockClass}, hashtext({teamId.ToString()}))` with an `int` constant: the commands of other teams never wait.
3. Its integration test holds the first command before its commit, sends the second without awaiting it, waits until PostgreSQL shows the second waiting on the lock with `app.WaitUntilAdvisoryLockAwaitedAsync(key)`, or `app.WaitUntilAdvisoryLockOfClassAwaitedAsync(lockClass)` for a lock per group, then releases the first and asserts that one commits and the other answers 409. A test that sends several commands behind the first passes their number, such as `waiting: 2`, after the cancellation token: without it, the wait returns at the first of them, and nothing proves that the others met the lock. Without the lock, the second never waits, the wait fails after 30 seconds, and the test with it:

```csharp
// tests/MyApp.IntegrationTests/Features/<Module>/DeactivateMember/DeactivateMemberTests.cs, a test of the class that receives PostgresDatabase database
[Fact]
public async Task Keeps_an_active_manager_when_the_last_two_deactivate_each_other_at_the_same_time()
{
    var (first, second) = await TeamScenario.TwoActiveManagersAsync(database);
    await using var app = new AppFactory(database);
    using var hold = app.HoldBeforeCommit<DeactivateMemberCommand>();
    var client = await app.CreateAuthorizedClientAsync(Policies.Manager);

    var held = client.PutAsync($"{TeamModule.Route}/members/{first}/deactivation", null, TestContext.Current.CancellationToken);
    await hold.WaitUntilHeldAsync(TestContext.Current.CancellationToken);
    var waiting = client.PutAsync($"{TeamModule.Route}/members/{second}/deactivation", null, TestContext.Current.CancellationToken);
    await app.WaitUntilAdvisoryLockAwaitedAsync(DeactivateMemberHandler.ManagersLock, TestContext.Current.CancellationToken);
    hold.Release();

    (await held).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await waiting).StatusCode.ShouldBe(HttpStatusCode.Conflict);
}
```

The lock serializes only the commands that take it: a command that changes one of these aggregates without touching the rule, such as the name of a member, takes none, and its concurrency token still answers 409 to a concurrent change of the same row.
