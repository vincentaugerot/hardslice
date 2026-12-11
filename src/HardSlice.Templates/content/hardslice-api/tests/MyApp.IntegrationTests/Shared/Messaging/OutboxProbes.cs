using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging;
using MyApp.Domain;
using MyApp.Shared.Messaging;
using MyApp.Shared.Persistence;
using Npgsql;

namespace MyApp.IntegrationTests.Shared.Messaging;

// The aggregate, the events, the commands and the handlers of the tests of the outbox, which only these tests register: an
// OutboxProbe, in a table that the tests create, raises OutboxProbeTouched, which the handlers of OutboxScript record.

[DomainEventName("tests.outbox-probe-touched")]
public sealed record OutboxProbeTouched(Guid ProbeId, string Secret) : IDomainEvent;

// OutboxProbeTouched once its type is renamed: the same stable name.
[DomainEventName("tests.outbox-probe-touched")]
public sealed record RenamedOutboxProbeTouched(Guid ProbeId, string Secret) : IDomainEvent;

// Another event under the name of OutboxProbeTouched.
[DomainEventName("tests.outbox-probe-touched")]
public sealed record OutboxProbeClosed(Guid ProbeId) : IDomainEvent;

// An event without a stable name.
public sealed record OutboxProbeArchived(Guid ProbeId) : IDomainEvent;

public sealed class OutboxProbe : IAggregateRoot
{
    // The secret that each event carries, which no log may show.
    public const string Secret = "secret-token-of-the-probe";

    private readonly List<IDomainEvent> _domainEvents = [];

    private OutboxProbe(Guid id, string note)
    {
        Id = id;
        Note = note;
    }

    public Guid Id { get; private set; }

    public string Note { get; private set; }

    public static OutboxProbe Create(Guid id) => new(id, "created");

    public void Touch(int events)
    {
        Note = $"touched {events}";
        for (var raised = 0; raised < events; raised++)
            _domainEvents.Add(new OutboxProbeTouched(Id, Secret));
    }

    public void Record(string note) => Note = note;

    public IReadOnlyList<IDomainEvent> DequeueDomainEvents()
    {
        var domainEvents = _domainEvents.ToArray();
        _domainEvents.Clear();
        return domainEvents;
    }
}

// Adds OutboxProbe to the model of AppDbContext, with the concurrency token on xmin of an aggregate of the template.
internal sealed class OutboxProbeModelCustomizer(ModelCustomizerDependencies dependencies) : RelationalModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);
        modelBuilder.Entity<OutboxProbe>(builder =>
        {
            builder.ToTable("outbox_probes");
            builder.HasKey(probe => probe.Id);
            builder.Property(probe => probe.Id).ValueGeneratedNever();
            builder.Property(probe => probe.Note);
            builder.Property<uint>("RowVersion").IsRowVersion();
        });
    }
}

// Creates or touches a probe: Events of OutboxProbeTouched, none for a probe only created.
public sealed record TouchOutboxProbe(Guid Id, int Events = 1, bool Create = true) : ICommand<bool>;

internal sealed class TouchOutboxProbeHandler(AppDbContext db) : IRequestHandler<TouchOutboxProbe, bool>
{
    public async Task<bool> Handle(TouchOutboxProbe command, CancellationToken cancellationToken)
    {
        var probe = command.Create ? db.Set<OutboxProbe>().Add(OutboxProbe.Create(command.Id)).Entity
            : await db.Set<OutboxProbe>().SingleAsync(probe => probe.Id == command.Id, cancellationToken);
        probe.Touch(command.Events);
        return true;
    }
}

// The command of a recurring cycle: it creates and touches OutboxScript.RecurringProbe, and fails as many cycles as
// OutboxScript.FailingCycles, after the event is raised.
public sealed record TouchOutboxProbeOnSchedule : ISystemCommand<bool>;

internal sealed class TouchOutboxProbeOnScheduleHandler(AppDbContext db, OutboxScript script) : IRequestHandler<TouchOutboxProbeOnSchedule, bool>
{
    public Task<bool> Handle(TouchOutboxProbeOnSchedule command, CancellationToken cancellationToken)
    {
        var probe = db.Set<OutboxProbe>().Add(OutboxProbe.Create(script.RecurringProbe)).Entity;
        probe.Touch(1);
        if (Interlocked.Decrement(ref script.FailingCycles) >= 0)
            throw new InvalidOperationException("The cycle fails after its event is raised.");
        return Task.FromResult(true);
    }
}

// A reaction inside the transaction that fails the command after the event is raised, while OutboxScript.FailCommands.
internal sealed class FailingOutboxProbeReaction(OutboxScript script) : IDomainEventHandler<OutboxProbeTouched>
{
    public Task Handle(OutboxProbeTouched domainEvent, CancellationToken cancellationToken) =>
        script.FailCommands ? throw new DomainException("The reaction refused the event.") : Task.CompletedTask;
}

// A call of an after-commit handler: the probe of its event, its delivery, and whether the probe was committed when it ran.
public sealed record OutboxCall(string Handler, Guid ProbeId, OutboxDelivery Delivery, bool ProbeCommitted);

// What the after-commit handlers of the tests do, and what they recorded.
// The table of OutboxProbe, created by each test that registers the probes: one creation at a time in the run, since two at once
// on a database would both insert its type in the catalog of PostgreSQL, which refuses the second even with IF NOT EXISTS.
public static class OutboxProbeTable
{
    private static readonly SemaphoreSlim Creating = new(1, 1);

    public static async Task CreateAsync(string connectionString, CancellationToken cancellationToken)
    {
        await Creating.WaitAsync(cancellationToken);
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                "CREATE TABLE IF NOT EXISTS outbox_probes (\"Id\" uuid PRIMARY KEY, \"Note\" text NOT NULL)", connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            Creating.Release();
        }
    }
}

public sealed class OutboxScript(string connectionString)
{
    public ConcurrentQueue<OutboxCall> Calls { get; } = new();

    public ConcurrentQueue<(Guid ProbeId, OutboxDelivery Delivery, Exception Exception)> Failures { get; } = new();

    // The calls of RecordingOutboxHandler that throw, after it changed its probe: int.MaxValue for every call.
    public int FailingCalls;

    // The cycles of TouchOutboxProbeOnSchedule that fail.
    public int FailingCycles;

    public bool FailCommands { get; set; }

    // Set, the first call of RecordingOutboxHandler waits for it to complete, then changes its probe.
    public TaskCompletionSource? Gate { get; set; }

    public TaskCompletionSource FirstCallStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool FailOnFailed { get; set; }

    public Guid RecurringProbe { get; } = Guid.NewGuid();

    internal async Task<bool> IsCommittedAsync(Guid probeId, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT count(*) FROM outbox_probes WHERE \"Id\" = @id", connection);
        command.Parameters.AddWithValue("id", probeId);
        return (long)(await command.ExecuteScalarAsync(cancellationToken))! > 0;
    }
}

// Records each call, then writes "sent <attempt>" on its probe, which commits with the mark of the message.
internal sealed class RecordingOutboxHandler(AppDbContext db, OutboxScript script) : IAfterCommitHandler<OutboxProbeTouched>
{
    public const string Name = "tests.record-probe";

    public async Task Handle(OutboxProbeTouched domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken)
    {
        if (script.Gate is { } gate && script.FirstCallStarted.TrySetResult())
            await gate.Task.WaitAsync(TestContext.Current.CancellationToken);

        script.Calls.Enqueue(new OutboxCall(Name, domainEvent.ProbeId, delivery, await script.IsCommittedAsync(domainEvent.ProbeId, cancellationToken)));
        var probe = await db.Set<OutboxProbe>().SingleOrDefaultAsync(probe => probe.Id == domainEvent.ProbeId, cancellationToken);
        probe?.Record($"sent {delivery.Attempt} by {db.ContextId.InstanceId}");
        if (Interlocked.Decrement(ref script.FailingCalls) >= 0)
            throw new InvalidOperationException($"The external service refused the message {delivery.Key}.");
    }

    public async Task OnFailedAsync(OutboxProbeTouched domainEvent, OutboxDelivery delivery, Exception exception, CancellationToken cancellationToken)
    {
        script.Failures.Enqueue((domainEvent.ProbeId, delivery, exception));
        var probe = await db.Set<OutboxProbe>().SingleOrDefaultAsync(probe => probe.Id == domainEvent.ProbeId, cancellationToken);
        probe?.Record("failed");
        if (script.FailOnFailed)
            throw new InvalidOperationException("OnFailedAsync failed too.");
    }
}

// A second handler of the same event, which records its calls only.
internal sealed class OtherOutboxHandler(OutboxScript script) : IAfterCommitHandler<OutboxProbeTouched>
{
    public const string Name = "tests.other-probe";

    public Task Handle(OutboxProbeTouched domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken)
    {
        script.Calls.Enqueue(new OutboxCall(Name, domainEvent.ProbeId, delivery, true));
        return Task.CompletedTask;
    }
}

// The handler of OutboxProbeTouched once its type is renamed, under the name of RecordingOutboxHandler.
internal sealed class RenamedOutboxHandler(OutboxScript script) : IAfterCommitHandler<RenamedOutboxProbeTouched>
{
    public Task Handle(RenamedOutboxProbeTouched domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken)
    {
        script.Calls.Enqueue(new OutboxCall(RecordingOutboxHandler.Name, domainEvent.ProbeId, delivery, true));
        return Task.CompletedTask;
    }
}

internal sealed class ClosedOutboxHandler : IAfterCommitHandler<OutboxProbeClosed>
{
    public Task Handle(OutboxProbeClosed domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class UnnamedOutboxHandler : IAfterCommitHandler<OutboxProbeArchived>
{
    public Task Handle(OutboxProbeArchived domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken) => Task.CompletedTask;
}

// The cycles of TouchOutboxProbeOnSchedule, as RecurringCommandService tells them.
internal sealed class OutboxCycleMonitor : IRecurringCommandMonitor<TouchOutboxProbeOnSchedule, bool>
{
    public Channel<DateTimeOffset> Waits { get; } = Channel.CreateUnbounded<DateTimeOffset>();

    public Channel<Exception?> Outcomes { get; } = Channel.CreateUnbounded<Exception?>();

    public void Waiting(DateTimeOffset due) => Waits.Writer.TryWrite(due);

    public void Completed(bool response) => Outcomes.Writer.TryWrite(null);

    public void Failed(Exception exception) => Outcomes.Writer.TryWrite(exception);

    public void Held(string reason) => Outcomes.Writer.TryWrite(new InvalidOperationException(reason));
}

// The cycles of TouchOutboxProbeOnSchedule that the journal of the cycles hears, with whether their probe was committed then.
internal sealed class OutboxCycleJournal(OutboxScript script) : IRecurringCycleJournal
{
    public ConcurrentQueue<(RecurringCycleOutcome Outcome, int Retry, bool Committed)> Ends { get; } = new();

    public async Task RecordAsync(RecurringCycleEnd end, CancellationToken cancellationToken) =>
        Ends.Enqueue((end.Outcome, end.Cycle.Retry, await script.IsCommittedAsync(script.RecurringProbe, cancellationToken)));
}

// The lines that the application logs, with their level and their exception.
internal sealed class RecordedLogs : ILoggerProvider
{
    public ConcurrentQueue<(LogLevel Level, string Category, string Message, Exception? Exception)> Lines { get; } = new();

    public ILogger CreateLogger(string categoryName) => new Logger(categoryName, Lines);

    public void Dispose()
    {
    }

    private sealed class Logger(string category, ConcurrentQueue<(LogLevel, string, string, Exception?)> lines) : ILogger
    {
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            lines.Enqueue((logLevel, category, formatter(state, exception), exception));

        public bool IsEnabled(LogLevel logLevel) => true;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    }
}

internal static class OutboxPublications
{
    // Nothing published, attempted again, failed nor taken over.
    public static void ShouldPublishNothing(this OutboxPublication publication)
    {
        publication.Published.ShouldBeEmpty();
        publication.Retried.ShouldBeEmpty();
        publication.Failed.ShouldBeEmpty();
        publication.TakenOver.ShouldBeEmpty();
    }
}
