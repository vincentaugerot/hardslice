using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain;
using MyApp.Shared.Messaging;
using MyApp.Shared.Persistence;

namespace MyApp.Shared.Behaviors;

// Publishes the domain events of every aggregate AppDbContext tracks to their IDomainEventHandler<TEvent>, inside the
// command transaction and before its commit: TransactionBehavior calls it once the command handler has returned, after the save
// of a handler that saved early, then saves what the handlers changed and commits.
// Each aggregate's events go in the order it raised them, aggregates in the order the context started tracking them, and
// each event to every handler in registration order. A save before the commit, such as one that a handler makes early, stops
// tracking the aggregates it deletes: their events, such as the one of their deletion, are taken just before it and published with
// the others, in the same order. Events raised by a handler are published in turn, round after round,
// up to MaxDepth rounds: beyond that, the handlers raise events in a loop and the command fails.
// For each event of each round, and each IAfterCommitHandler<TEvent> of its exact type, it also adds a message to the outbox, under
// the stable name of the event, which the same save writes and a rollback removes with the command: OutboxPublisher publishes it
// once the transaction has committed. An event without an after-commit handler writes nothing.
internal sealed class DomainEventPublisher
{
    public const int MaxDepth = 8;

    private static readonly ConcurrentDictionary<Type, EventDispatcher> Dispatchers = new();

    private readonly AppDbContext _db;
    private readonly IServiceProvider _services;
    private readonly AfterCommitHandlers _afterCommitHandlers;
    private readonly TimeProvider _timeProvider;
    private readonly OutboxSignal _outbox;
    private readonly IEnumerable<IOutboxMonitor> _monitors;
    private readonly Dictionary<object, int> _trackingOrder = new(ReferenceEqualityComparer.Instance);
    private readonly List<Guid> _written = [];
    private readonly List<(int Order, IReadOnlyList<IDomainEvent> Events)> _ofDeleted = [];

    public DomainEventPublisher(
        AppDbContext db,
        IServiceProvider services,
        AfterCommitHandlers afterCommitHandlers,
        TimeProvider timeProvider,
        OutboxSignal outbox,
        IEnumerable<IOutboxMonitor> monitors)
    {
        _db = db;
        _services = services;
        _afterCommitHandlers = afterCommitHandlers;
        _timeProvider = timeProvider;
        _outbox = outbox;
        _monitors = monitors;
        _db.ChangeTracker.Tracked += (_, tracked) => _trackingOrder.TryAdd(tracked.Entry.Entity, _trackingOrder.Count);
        _db.SavingChanges += (_, _) => TakeEventsOfDeletedAggregates();
    }

    public async Task PublishAsync(CancellationToken cancellationToken)
    {
        for (var depth = 1; ; depth++)
        {
            var domainEvents = DequeueAll();
            if (domainEvents.Count == 0)
                return;

            if (depth > MaxDepth)
            {
                throw new InvalidOperationException(
                    $"Domain event '{domainEvents[0].GetType().Name}' was raised at publication depth {depth}, beyond the limit of {MaxDepth}: "
                    + "the domain event handlers raise events in a loop. "
                    + "Fix: make the handlers of these events stop raising the event that triggers them.");
            }

            foreach (var domainEvent in domainEvents)
            {
                var dispatcher = Dispatchers.GetOrAdd(domainEvent.GetType(), static type =>
                    (EventDispatcher)Activator.CreateInstance(typeof(EventDispatcher<>).MakeGenericType(type))!);
                await dispatcher.Dispatch(domainEvent, _services, cancellationToken);
                WriteOutboxMessages(domainEvent);
            }
        }
    }

    // The events of a failed command are never published: emptied with the rest of its changes, its outbox messages included.
    public void Discard()
    {
        DequeueAll();
        _written.Clear();
    }

    // Once the transaction has committed: wakes OutboxPublisher up when it wrote outbox messages.
    public void Committed()
    {
        if (_written.Count == 0)
            return;

        foreach (var monitor in _monitors)
            monitor.Written([.. _written]);
        _written.Clear();
        _outbox.Notify();
    }

    private void WriteOutboxMessages(IDomainEvent domainEvent)
    {
        foreach (var handler in _afterCommitHandlers.For(domainEvent.GetType()))
        {
            var message = OutboxMessage.Write(handler.EventName!, handler.HandlerName, handler.Write(domainEvent), _timeProvider.GetUtcNow());
            _db.Add(message);
            _written.Add(message.Id);
        }
    }

    private List<IDomainEvent> DequeueAll()
    {
        var domainEvents = _db.ChangeTracker.Entries<IAggregateRoot>()
            .Select(entry => (Order: OrderOf(entry.Entity), Events: entry.Entity.DequeueDomainEvents()))
            .Concat(_ofDeleted)
            .OrderBy(aggregate => aggregate.Order)
            .SelectMany(aggregate => aggregate.Events)
            .ToList();
        _ofDeleted.Clear();
        return domainEvents;
    }

    // Before each save: an aggregate that it deletes is no longer tracked once saved, and its events would be lost.
    private void TakeEventsOfDeletedAggregates()
    {
        foreach (var entry in _db.ChangeTracker.Entries<IAggregateRoot>().Where(entry => entry.State == EntityState.Deleted))
        {
            var domainEvents = entry.Entity.DequeueDomainEvents();
            if (domainEvents.Count > 0)
                _ofDeleted.Add((OrderOf(entry.Entity), domainEvents));
        }
    }

    private int OrderOf(IAggregateRoot aggregate) => _trackingOrder.TryGetValue(aggregate, out var order) ? order : int.MaxValue;

    private abstract class EventDispatcher
    {
        public abstract Task Dispatch(IDomainEvent domainEvent, IServiceProvider services, CancellationToken cancellationToken);
    }

    private sealed class EventDispatcher<TEvent> : EventDispatcher where TEvent : IDomainEvent
    {
        public override async Task Dispatch(IDomainEvent domainEvent, IServiceProvider services, CancellationToken cancellationToken)
        {
            foreach (var handler in services.GetServices<IDomainEventHandler<TEvent>>())
            {
                using (DomainEventHandlerScope.Enter(handler.GetType(), typeof(TEvent)))
                    await handler.Handle((TEvent)domainEvent, cancellationToken);
            }
        }
    }
}
