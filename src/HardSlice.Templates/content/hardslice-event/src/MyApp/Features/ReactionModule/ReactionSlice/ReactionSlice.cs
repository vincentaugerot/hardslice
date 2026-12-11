using MyApp.Domain.ModuleName.Events;
using MyApp.Shared.Messaging;

namespace MyApp.Features.ReactionModule.ReactionSlice;

#if (AfterCommit)
#if (PortIsNone)
// Produces the external effect of EventName once the transaction of the command whose aggregate raised it has committed: never for
// a command rolled back. The effect is idempotent by nature, such as the deletion of the stored objects of a purged file, which a
// second call finds gone: the outbox calls it at least once, in a scope of its own and outside any transaction, and an instance that
// stops after the effect and before the mark of the message calls it again, which leaves the same result without an idempotency key.
// It receives the service of the effect as it is, such as the store of a package that knows no IExternalEffect. It may record the
// result in an aggregate of its module through AppDbContext, saved with the mark of the message. It never calls SaveChangesAsync, and
// never sends a request through IMediator.
internal sealed class ReactionSliceHandler : IAfterCommitHandler<EventName>
{
    public Task Handle(EventName domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken) =>
        throw new NotImplementedException(
            "TODO(hardslice): implement ReactionSliceHandler: inject the service of the effect, such as the store of the files that the "
            + "module registers, and call it with the values of domainEvent, so that a second call for the same event leaves the same "
            + "result. An effect that a second call would repeat, such as an e-mail, goes through a port of the module that implements "
            + "IExternalEffect and receives delivery.Key: generate it again without --port none.");
}
#else
// Produces the external effect of EventName, such as an e-mail, once the transaction of the command whose aggregate raised it has
// committed: never for a command rolled back. The outbox calls it at least once, in a scope of its own and outside any transaction:
// an instance that stops after the effect and before the mark of the message calls it again, so it passes delivery.Key to the
// external service as its idempotency key. It may record the result in an aggregate of its module through AppDbContext, saved with
// the mark of the message, and OnFailedAsync once the message fails for good. It never calls SaveChangesAsync, and never sends a
// request through IMediator.
internal sealed class ReactionSliceHandler : IAfterCommitHandler<EventName>
{
    public Task Handle(EventName domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken) =>
        throw new NotImplementedException(
            "TODO(hardslice): implement ReactionSliceHandler: inject the port of the effect, such as IEmailSender, an interface of "
            + "the public contract of module ReactionModule that implements IExternalEffect, with its adapter registered by the module, "
            + "and call it with the values of domainEvent and delivery.Key as its idempotency key. Record the result in an aggregate "
            + "of the module through AppDbContext if the module keeps it, never calling SaveChangesAsync.");
}
#endif
#else
// Reacts to EventName inside the transaction of the command whose aggregate raised it, before that transaction commits: its
// changes are saved and committed with the command, and its exception rolls the whole command back.
internal sealed class ReactionSliceHandler : IDomainEventHandler<EventName>
{
    public Task Handle(EventName domainEvent, CancellationToken cancellationToken) =>
        throw new NotImplementedException(
            "TODO(hardslice): implement ReactionSliceHandler through AppDbContext: inject it, load the aggregate to change with "
            + "Set<TAggregate>(), and call the method of the aggregate that holds the business rule. Never call SaveChangesAsync, "
            + "never send a request through IMediator, and never have an external effect, such as an e-mail or an HTTP call.");
}
#endif
