using Microsoft.Extensions.Options;
using MyApp.Domain;
using MyApp.Shared.Behaviors;
using MyApp.Shared.Persistence;

namespace MyApp.Shared.Messaging;

// Publishes the messages of the outbox to their after-commit handlers once the commands that wrote them have committed: every
// Outbox:PollInterval, and at once when a command of this instance commits one. Several instances share the publication without
// publishing a message twice while its lease lasts, and an instance that stops leaves its messages to another one when their lease
// ends. It purges the published messages older than Outbox:Retention, at most once an hour. Without an after-commit handler, it
// stops at once and reads nothing. The integration tests start it with AppFactory.KeepHostedService only, and publish the messages
// of their instance with app.PublishOutboxAsync().
internal sealed class OutboxPublisher(
    OutboxProcessor processor,
    AfterCommitHandlers handlers,
    OutboxSignal signal,
    TimeProvider timeProvider,
    IOptions<OutboxOptions> options,
    ILogger<OutboxPublisher> logger) : BackgroundService
{
    private static readonly TimeSpan PurgeInterval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (handlers.IsEmpty)
            return;

        var nextPurge = timeProvider.GetUtcNow();
        try
        {
            while (true)
            {
                // Taken before the pass, so that a commit during the pass wakes the next one.
                var wake = signal.Next;
                try
                {
                    await processor.PublishDueAsync(null, stoppingToken);
                    if (timeProvider.GetUtcNow() >= nextPurge)
                    {
                        await processor.PurgeAsync(stoppingToken);
                        nextPurge = timeProvider.GetUtcNow() + PurgeInterval;
                    }
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    // Such as a database out of reach: GET /health/outbox shows the messages that wait.
                    logger.LogWarning(exception, "The publication of the outbox failed: it starts again in {PollInterval}", options.Value.PollInterval);
                }

                using var poll = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                await Task.WhenAny(wake, Task.Delay(options.Value.PollInterval, timeProvider, poll.Token));
                await poll.CancelAsync();
                stoppingToken.ThrowIfCancellationRequested();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The application stops.
        }
    }
}

// Wakes OutboxPublisher up when a command of this instance commits outbox messages.
internal sealed class OutboxSignal
{
    private TaskCompletionSource _next = new(TaskCreationOptions.RunContinuationsAsynchronously);

    // Completes at the next Notify.
    public Task Next => Volatile.Read(ref _next).Task;

    public void Notify() =>
        Interlocked.Exchange(ref _next, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).TrySetResult();
}

// What DomainEventPublisher tells the integration tests that publish the messages of their instance, through AppFactory: the
// application registers none.
internal interface IOutboxMonitor
{
    // The ids of the messages that a transaction of this instance committed.
    void Written(IReadOnlyList<Guid> ids);
}

internal enum OutboxOutcomeKind
{
    // Handled, its changes and its mark committed.
    Published,

    // Failed, and to be attempted again after its delay.
    Retried,

    // Failed for good.
    Failed,

    // Its lease ended and another instance reserved it: nothing of this attempt was committed.
    TakenOver,
}

// What became of a message in a pass of OutboxProcessor.
internal sealed record OutboxOutcome(Guid Id, string EventName, string HandlerName, int Attempt, OutboxOutcomeKind Kind, Exception? Exception);

// The publication of the due messages, the same code for OutboxPublisher and for AppFactory.PublishOutboxAsync.
internal sealed class OutboxProcessor(
    IServiceScopeFactory scopes,
    AfterCommitHandlers handlers,
    TimeProvider timeProvider,
    IOptions<OutboxOptions> options,
    ILogger<OutboxProcessor> logger)
{
    // The messages that an instance reserves at once: each one is handled before the next, within the lease of the batch.
    public const int BatchSize = 10;

    private const int PurgeBatchSize = 1000;

    // Reserves the due messages, those of the ids only when given, batch after batch until none is left, and publishes each one.
    public async Task<IReadOnlyList<OutboxOutcome>> PublishDueAsync(IReadOnlyCollection<Guid>? only, CancellationToken cancellationToken)
    {
        var outcomes = new List<OutboxOutcome>();
        if (handlers.IsEmpty || only is { Count: 0 })
            return outcomes;

        while (true)
        {
            var lease = Guid.NewGuid();
            var now = timeProvider.GetUtcNow();
            var leaseUntil = now + options.Value.Lease;
            List<OutboxClaim> claimed;
            await using (var scope = scopes.CreateAsyncScope())
                claimed = await scope.ServiceProvider.GetRequiredService<OutboxClaims>().ClaimAsync(lease, now, leaseUntil, BatchSize, only, cancellationToken);
            if (claimed.Count == 0)
                return outcomes;

            foreach (var message in claimed)
            {
                // A batch that outlasted its lease leaves the rest of its messages to the next reservation.
                if (timeProvider.GetUtcNow() >= leaseUntil)
                    break;
                outcomes.Add(await PublishAsync(message, lease, leaseUntil, cancellationToken));
            }
        }
    }

    // Deletes the messages published longer than Outbox:Retention ago.
    public async Task<int> PurgeAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var purged = await scope.ServiceProvider.GetRequiredService<OutboxClaims>()
            .PurgeAsync(timeProvider.GetUtcNow() - options.Value.Retention, PurgeBatchSize, cancellationToken);
        if (purged > 0)
            logger.LogInformation("The outbox purged {Count} messages published more than {Retention} ago", purged, options.Value.Retention);
        return purged;
    }

    private async Task<OutboxOutcome> PublishAsync(OutboxClaim message, Guid lease, DateTimeOffset leaseUntil, CancellationToken cancellationToken)
    {
        var attempt = message.Attempts + 1;
        var registration = handlers.Find(message.EventName, message.HandlerName);
        IDomainEvent? domainEvent = null;
        Exception? failure = null;
        if (registration is null)
        {
            failure = new OutboxMessageException(
                $"No after-commit handler '{message.HandlerName}' of the domain event '{message.EventName}' is registered: the event or the handler "
                + "was renamed or removed while the message was pending. Register it again under these names, then requeue the message.");
        }
        else
        {
            try
            {
                domainEvent = registration.Read(message.Payload);
            }
            catch (Exception exception) when (exception is System.Text.Json.JsonException or NotSupportedException)
            {
                failure = new OutboxMessageException(
                    $"The payload of the message no longer reads as {registration.EventType.Name}, the domain event '{message.EventName}': a property was renamed "
                    + "or changed its type while the message was pending. Give the changed event a new name, as docs/deploying.md says.", exception);
            }
        }

        // A message that cannot be read never reads at a later attempt.
        var delivery = new OutboxDelivery(message.Id, attempt, failure is not null || attempt >= options.Value.MaxAttempts);
        if (failure is null)
        {
            using var leaseEnd = new CancellationTokenSource(Max(leaseUntil - timeProvider.GetUtcNow(), TimeSpan.Zero), timeProvider);
            using var handling = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, leaseEnd.Token);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                // Resolved before the handler, so that it sees every aggregate the handler tracks.
                var domainEvents = scope.ServiceProvider.GetRequiredService<DomainEventPublisher>();
                await registration!.HandleAsync(scope.ServiceProvider, domainEvent!, delivery, handling.Token);
                var committed = await CommitAsync(scope.ServiceProvider, domainEvents,
                    claims => claims.MarkPublishedAsync(message.Id, lease, timeProvider.GetUtcNow(), cancellationToken), cancellationToken);
                return committed ? Outcome(OutboxOutcomeKind.Published, null) : TakenOver();
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                failure = exception;
            }
        }

        // Every path above that leaves failure null returned.
        var cause = failure!;
        var error = Describe(cause);
        if (!delivery.IsLastAttempt)
        {
            var delay = options.Value.RetryDelayAfter(attempt);
            await using var scope = scopes.CreateAsyncScope();
            if (!await scope.ServiceProvider.GetRequiredService<OutboxClaims>()
                    .MarkRetriedAsync(message.Id, lease, attempt, timeProvider.GetUtcNow() + delay, error, cancellationToken))
                return TakenOver();

            // A Warning: an error collector set on Error receives the failure for good only.
            logger.LogWarning(cause,
                "The after-commit handler {Handler} of {Event} failed on the outbox message {MessageId} at attempt {Attempt} of {MaxAttempts}: attempted again in {Delay}",
                message.HandlerName, message.EventName, message.Id, attempt, options.Value.MaxAttempts, delay);
            return Outcome(OutboxOutcomeKind.Retried, cause);
        }

        Exception? onFailedFailure = null;
        if (registration is not null && domainEvent is not null)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var domainEvents = scope.ServiceProvider.GetRequiredService<DomainEventPublisher>();
                await registration.OnFailedAsync(scope.ServiceProvider, domainEvent, delivery, cause, cancellationToken);
                if (!await CommitAsync(scope.ServiceProvider, domainEvents,
                        claims => claims.MarkFailedAsync(message.Id, lease, attempt, timeProvider.GetUtcNow(), error, cancellationToken), cancellationToken))
                    return TakenOver();
                LogFailure();
                return Outcome(OutboxOutcomeKind.Failed, cause);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                onFailedFailure = exception;
            }
        }

        await using (var scope = scopes.CreateAsyncScope())
        {
            if (!await scope.ServiceProvider.GetRequiredService<OutboxClaims>()
                    .MarkFailedAsync(message.Id, lease, attempt, timeProvider.GetUtcNow(), error, cancellationToken))
                return TakenOver();
        }

        LogFailure();
        if (onFailedFailure is not null)
        {
            logger.LogError(onFailedFailure,
                "OnFailedAsync of the after-commit handler {Handler} of {Event} failed on the outbox message {MessageId}: the message is marked as failed without its changes",
                message.HandlerName, message.EventName, message.Id);
        }

        return Outcome(OutboxOutcomeKind.Failed, cause);

        // Never the payload, which may carry personal data or a secret.
        void LogFailure() =>
            logger.LogError(cause,
                "The after-commit handler {Handler} of {Event} failed for good on the outbox message {MessageId} after {Attempts} attempts: it is no longer attempted until it is requeued, as docs/deploying.md says",
                message.HandlerName, message.EventName, message.Id, attempt);

        OutboxOutcome TakenOver()
        {
            logger.LogInformation(
                "The lease of the outbox message {MessageId} ended and another instance reserved it: nothing of this attempt of {Handler} of {Event} is saved",
                message.Id, message.HandlerName, message.EventName);
            return Outcome(OutboxOutcomeKind.TakenOver, failure);
        }

        OutboxOutcome Outcome(OutboxOutcomeKind kind, Exception? exception) =>
            new(message.Id, message.EventName, message.HandlerName, attempt, kind, exception);
    }

    // In one transaction: the domain events that the changes of the handler raised, published as for a command, their save, and
    // the mark of the message, which holds only while the lease is still the one of this instance. False, and nothing committed,
    // when another instance reserved the message in the meantime.
    private static async Task<bool> CommitAsync(
        IServiceProvider services, DomainEventPublisher domainEvents, Func<OutboxClaims, Task<bool>> mark, CancellationToken cancellationToken)
    {
        var db = services.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            if (!await mark(services.GetRequiredService<OutboxClaims>()))
            {
                await transaction.RollbackAsync(cancellationToken);
                domainEvents.Discard();
                return false;
            }

            await domainEvents.PublishAsync(cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            domainEvents.Committed();
            return true;
        }
        catch
        {
            domainEvents.Discard();
            throw;
        }
    }

    private static string Describe(Exception exception)
    {
        var error = $"{exception.GetType().FullName}: {exception.Message}";
        return error.Length <= OutboxMessage.ErrorLength ? error : error[..OutboxMessage.ErrorLength];
    }

    private static TimeSpan Max(TimeSpan first, TimeSpan second) => first > second ? first : second;
}

// A message that its after-commit handler can never handle: unknown names, or a payload that no longer reads. It fails for good
// at its first attempt.
internal sealed class OutboxMessageException(string message, Exception? innerException = null) : Exception(message, innerException);
