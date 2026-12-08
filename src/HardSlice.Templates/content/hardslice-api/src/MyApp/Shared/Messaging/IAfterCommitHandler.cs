using MyApp.Domain;

namespace MyApp.Shared.Messaging;

// Produces the external effect of a domain event, such as an e-mail or an HTTP call, once the transaction of the command that
// raised it has committed: never for a command rolled back, and never lost after its commit. The command writes one message
// to the outbox for each such handler of the exact type of the event, in its own transaction, under the stable name of the event
// (DomainEventNameAttribute) and the name of the handler given to AddAfterCommitHandler. OutboxPublisher then calls the handler
// in a scope of its own, outside any transaction, at least once: an instance that stops after the effect and before the mark of
// the message calls it again. The handler passes delivery.Key to the external service when it accepts one, such as an
// Idempotency-Key header, so that a second call produces nothing more. Its token is cancelled when the lease of the message
// ends, Outbox:Lease. It reads the database through AppDbContext, calls the port of the effect, an IExternalEffect of its
// module, and may change the aggregates of its module, such as an e-mail marked as sent with the id of the provider: it never
// calls SaveChangesAsync, and its changes commit with the mark of the message, or not at all. It never sends a request through
// IMediator. An exception, a conflict on a concurrency token included, saves nothing and retries the message later, the delay
// doubling from Outbox:RetryDelay, up to Outbox:MaxAttempts attempts: after the last one, the message fails for good.
public interface IAfterCommitHandler<in TEvent> where TEvent : IDomainEvent
{
    Task Handle(TEvent domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken);

    // Called once, in a scope of its own, when the message fails for good, with the exception of its last attempt: its changes,
    // such as an e-mail marked as failed, commit with the mark of the failure. An exception of its own is logged, and the
    // message is marked as failed all the same. Nothing by default.
    Task OnFailedAsync(TEvent domainEvent, OutboxDelivery delivery, Exception exception, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}

// The delivery of an outbox message to its after-commit handler: Key, the id of the message, the same at every attempt, to give
// the external service as its idempotency key, Attempt, from 1, and whether it is the last attempt before the message fails for
// good.
public sealed record OutboxDelivery(Guid Key, int Attempt, bool IsLastAttempt);

// Marks the port of an external effect, such as IEmailSender, declared in the public contract of the module that owns it and
// implemented by an adapter that its module registers: only an after-commit handler receives it.
public interface IExternalEffect;
