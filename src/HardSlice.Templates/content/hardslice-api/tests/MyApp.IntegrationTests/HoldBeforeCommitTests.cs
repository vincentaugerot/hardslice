using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain;
using MyApp.Shared.Messaging;
using MyApp.Shared.Persistence;

namespace MyApp.IntegrationTests;

// AppFactory.HoldBeforeCommit<TCommand>(), on commands that change a counter of these tests only, mapped as an aggregate is,
// with its concurrency token on xmin, in a model that only these instances of the application see. And the wait of a transaction
// lock that goes with it, WaitUntilAdvisoryLockAwaitedAsync, on locks that two connections of the test take.
public sealed class HoldBeforeCommitTests(PostgresDatabase database)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Commits_a_second_change_of_the_same_row_and_answers_a_conflict_to_the_held_one_released_after_it()
    {
        var id = await StoreCounterAsync();
        await using var factory = new AppFactory(database);
        await using var app = WithCounters(factory);
        using var hold = factory.HoldBeforeCommit<IncrementCounter>();

        var first = SendInScopeAsync(app.Services, new IncrementCounter(id));
        await hold.WaitUntilHeldAsync(TestContext.Current.CancellationToken);
        (await SendInScopeAsync(app.Services, new IncrementCounter(id)).WaitAsync(Timeout, TestContext.Current.CancellationToken)).ShouldBeTrue();
        hold.Release();

        await Should.ThrowAsync<ConflictException>(first);
        (await StoredCountAsync(id)).ShouldBe(1, "The held command committed its increment too.");
    }

    [Fact]
    public async Task Never_holds_a_command_of_another_type()
    {
        var id = await StoreCounterAsync();
        await using var factory = new AppFactory(database);
        await using var app = WithCounters(factory);
        using var hold = factory.HoldBeforeCommit<IncrementCounter>();

        (await SendInScopeAsync(app.Services, new AddToCounter(id, 10)).WaitAsync(Timeout, TestContext.Current.CancellationToken)).ShouldBeTrue();

        var increment = SendInScopeAsync(app.Services, new IncrementCounter(id));
        await hold.WaitUntilHeldAsync(TestContext.Current.CancellationToken);
        hold.Release();
        (await increment).ShouldBeTrue();
        (await StoredCountAsync(id)).ShouldBe(11);
    }

    [Fact]
    public async Task Refuses_a_query()
    {
        await using var app = new AppFactory(database);

        var refusal = Should.Throw<InvalidOperationException>(() => app.HoldBeforeCommit<ReadCounter>());

        refusal.Message.ShouldBe("HoldBeforeCommit: ReadCounter is no ICommand<TResponse>. Only a command runs in a transaction that commits.");
    }

    // A lock on one key, such as the constant of a rule over several aggregates: the wait returns once another connection waits for
    // that key, never for another one.
    [Fact]
    public async Task Waits_until_a_connection_waits_for_the_advisory_lock_of_its_key()
    {
        var key = Random.Shared.NextInt64();
        await using var app = new AppFactory(database);
        await using var holder = database.CreateDbContext();
        await using var holding = await holder.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await holder.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({key})", TestContext.Current.CancellationToken);
        await using var other = database.CreateDbContext();
        await using var otherHolding = await other.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await other.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({key + 1})", TestContext.Current.CancellationToken);
        var otherWaiting = WaitForLockAsync($"SELECT pg_advisory_xact_lock({key + 1})");

        await app.WaitUntilAdvisoryLockAwaitedAsync(key + 1, TestContext.Current.CancellationToken);
        await NeverReturnsAsync(token => app.WaitUntilAdvisoryLockAwaitedAsync(key, token));
        var waiting = WaitForLockAsync($"SELECT pg_advisory_xact_lock({key})");
        await app.WaitUntilAdvisoryLockAwaitedAsync(key, TestContext.Current.CancellationToken);

        waiting.IsCompleted.ShouldBeFalse();
        await holding.CommitAsync(TestContext.Current.CancellationToken);
        await otherHolding.CommitAsync(TestContext.Current.CancellationToken);
        await waiting.WaitAsync(Timeout, TestContext.Current.CancellationToken);
        await otherWaiting.WaitAsync(Timeout, TestContext.Current.CancellationToken);
    }

    // A lock on a class and a value, such as a creation that locks the hash of its unique value: the wait reads the class alone.
    [Fact]
    public async Task Waits_until_a_connection_waits_for_an_advisory_lock_of_its_class()
    {
        var lockClass = Random.Shared.Next();
        var value = Guid.NewGuid().ToString();
        await using var app = new AppFactory(database);
        await using var holder = database.CreateDbContext();
        await using var holding = await holder.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await holder.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({lockClass}, hashtext({value}))", TestContext.Current.CancellationToken);

        await NeverReturnsAsync(token => app.WaitUntilAdvisoryLockOfClassAwaitedAsync(lockClass, token));
        var waiting = WaitForLockAsync($"SELECT pg_advisory_xact_lock({lockClass}, hashtext({value}))");
        await app.WaitUntilAdvisoryLockOfClassAwaitedAsync(lockClass, TestContext.Current.CancellationToken);

        waiting.IsCompleted.ShouldBeFalse();
        await holding.CommitAsync(TestContext.Current.CancellationToken);
        await waiting.WaitAsync(Timeout, TestContext.Current.CancellationToken);
    }

    // Two commands sent behind the one that holds the lock: the wait never returns at the first of them.
    [Fact]
    public async Task Waits_until_as_many_connections_as_asked_wait_for_the_advisory_lock()
    {
        var key = Random.Shared.NextInt64();
        var lockClass = Random.Shared.Next();
        await using var app = new AppFactory(database);
        await using var holder = database.CreateDbContext();
        await using var holding = await holder.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await holder.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock({key}), pg_advisory_xact_lock({lockClass}, 1)", TestContext.Current.CancellationToken);

        var first = WaitForLockAsync($"SELECT pg_advisory_xact_lock({key})");
        var firstOfClass = WaitForLockAsync($"SELECT pg_advisory_xact_lock({lockClass}, 1)");
        await app.WaitUntilAdvisoryLockAwaitedAsync(key, TestContext.Current.CancellationToken);
        await app.WaitUntilAdvisoryLockOfClassAwaitedAsync(lockClass, TestContext.Current.CancellationToken);
        await NeverReturnsAsync(token => app.WaitUntilAdvisoryLockAwaitedAsync(key, token, waiting: 2));
        await NeverReturnsAsync(token => app.WaitUntilAdvisoryLockOfClassAwaitedAsync(lockClass, token, waiting: 2));
        var second = WaitForLockAsync($"SELECT pg_advisory_xact_lock({key})");
        var secondOfClass = WaitForLockAsync($"SELECT pg_advisory_xact_lock({lockClass}, 1)");
        await app.WaitUntilAdvisoryLockAwaitedAsync(key, TestContext.Current.CancellationToken, waiting: 2);
        await app.WaitUntilAdvisoryLockOfClassAwaitedAsync(lockClass, TestContext.Current.CancellationToken, waiting: 2);

        var waiting = Task.WhenAll(first, second, firstOfClass, secondOfClass);
        waiting.IsCompleted.ShouldBeFalse();
        await holding.CommitAsync(TestContext.Current.CancellationToken);
        await waiting.WaitAsync(Timeout, TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Refuses_to_wait_for_no_connection(int waiting)
    {
        await using var app = new AppFactory(database);

        (await Should.ThrowAsync<ArgumentOutOfRangeException>(() => app.WaitUntilAdvisoryLockAwaitedAsync(1, waiting: waiting))).ParamName.ShouldBe("waiting");
        (await Should.ThrowAsync<ArgumentOutOfRangeException>(() => app.WaitUntilAdvisoryLockOfClassAwaitedAsync(1, waiting: waiting))).ParamName.ShouldBe("waiting");
    }

    // Takes the lock in a transaction of its own, which it commits once it has it.
    private async Task WaitForLockAsync(FormattableString takeLock)
    {
        await using var db = database.CreateDbContext();
        await using var transaction = await db.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await db.Database.ExecuteSqlAsync(takeLock, TestContext.Current.CancellationToken);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
    }

    // Fewer connections wait than the wait expects: it is still polling when the test gives up on it.
    private static async Task NeverReturnsAsync(Func<CancellationToken, Task> wait)
    {
        using var giveUp = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        giveUp.CancelAfter(TimeSpan.FromMilliseconds(200));
        try
        {
            await wait(giveUp.Token);
        }
        catch (OperationCanceledException) when (giveUp.IsCancellationRequested)
        {
            return;
        }

        Assert.Fail("The wait returned while fewer connections than expected waited for the lock.");
    }

    // The instance of the tests of the counter: its model maps Counter, and its handlers change it.
    private static WebApplicationFactory<Program> WithCounters(AppFactory factory) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services
            .ConfigureDbContext<AppDbContext>(options => options.ReplaceService<IModelCustomizer, CounterModel>())
            .AddScoped<IRequestHandler<IncrementCounter, bool>, IncrementCounterHandler>()
            .AddScoped<IRequestHandler<AddToCounter, bool>, AddToCounterHandler>()));

    // Each command in a scope of its own, as two concurrent requests.
    private static async Task<bool> SendInScopeAsync(IServiceProvider services, ICommand<bool> command)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, TestContext.Current.CancellationToken);
    }

    private async Task<Guid> StoreCounterAsync()
    {
        var id = Guid.NewGuid();
        await using var db = database.CreateDbContext();
        await db.Database.ExecuteSqlRawAsync(
            "CREATE TABLE IF NOT EXISTS \"HoldBeforeCommitCounters\" (\"Id\" uuid PRIMARY KEY, \"Count\" integer NOT NULL)",
            TestContext.Current.CancellationToken);
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO \"HoldBeforeCommitCounters\" (\"Id\", \"Count\") VALUES ({id}, 0)", TestContext.Current.CancellationToken);
        return id;
    }

    private async Task<int> StoredCountAsync(Guid id)
    {
        await using var db = database.CreateDbContext();
        return await db.Database
            .SqlQuery<int>($"SELECT \"Count\" AS \"Value\" FROM \"HoldBeforeCommitCounters\" WHERE \"Id\" = {id}")
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    public sealed class Counter
    {
        private Counter()
        {
        }

        public Guid Id { get; private set; }

        public int Count { get; private set; }

        public void Increment() => Count++;

        public void Add(int amount) => Count += amount;
    }

    private sealed class CounterModel(ModelCustomizerDependencies dependencies) : RelationalModelCustomizer(dependencies)
    {
        public override void Customize(ModelBuilder modelBuilder, DbContext context)
        {
            base.Customize(modelBuilder, context);
            modelBuilder.Entity<Counter>(builder =>
            {
                builder.ToTable("HoldBeforeCommitCounters");
                builder.HasKey(counter => counter.Id);
                builder.Property<uint>("RowVersion").IsRowVersion();
            });
        }
    }

    public sealed record IncrementCounter(Guid Id) : ICommand<bool>;

    private sealed class IncrementCounterHandler(AppDbContext db) : IRequestHandler<IncrementCounter, bool>
    {
        public async Task<bool> Handle(IncrementCounter command, CancellationToken cancellationToken)
        {
            var counter = await db.Set<Counter>().SingleAsync(counter => counter.Id == command.Id, cancellationToken);
            counter.Increment();
            return true;
        }
    }

    public sealed record AddToCounter(Guid Id, int Amount) : ICommand<bool>;

    private sealed class AddToCounterHandler(AppDbContext db) : IRequestHandler<AddToCounter, bool>
    {
        public async Task<bool> Handle(AddToCounter command, CancellationToken cancellationToken)
        {
            var counter = await db.Set<Counter>().SingleAsync(counter => counter.Id == command.Id, cancellationToken);
            counter.Add(command.Amount);
            return true;
        }
    }

    public sealed record ReadCounter(Guid Id) : IQuery<int>;
}
