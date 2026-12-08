using System.Reflection;
using System.Text.Json;
using MyApp.Domain;

namespace MyApp.Shared.Messaging;

// The after-commit handlers that the modules register with AddAfterCommitHandler, by the exact type of their event and by the
// stable names of the outbox messages. Built when the application starts: an event that has a handler but no stable name, two
// events or two handlers under the same name, stop it with a message that names them.
internal sealed class AfterCommitHandlers
{
    private readonly Dictionary<Type, AfterCommitRegistration[]> _byEvent;
    private readonly Dictionary<(string Event, string Handler), AfterCommitRegistration> _byName;

    public AfterCommitHandlers(IEnumerable<AfterCommitRegistration> registrations)
    {
        var all = registrations.ToList();
        var errors = new List<string>();

        foreach (var unnamed in all.Where(registration => registration.EventName is null).Select(registration => registration.EventType).Distinct())
        {
            errors.Add($"The domain event {unnamed.Name} has the after-commit handlers {Names(all.Where(registration => registration.EventType == unnamed))}, "
                + $"but no stable name: declare [DomainEventName(\"<module>.<event>\")] on {unnamed.Name}, a name that never changes once a message is written under it.");
        }

        foreach (var shared in all.Where(registration => registration.EventName is not null).GroupBy(registration => registration.EventName!, StringComparer.Ordinal))
        {
            var types = shared.Select(registration => registration.EventType).Distinct().ToList();
            if (types.Count > 1)
                errors.Add($"The domain events {string.Join(" and ", types.Select(type => type.Name))} have the same stable name '{shared.Key}': give each one a name of its own, and never reuse a name for another meaning.");
        }

        foreach (var shared in all.GroupBy(registration => registration.HandlerName, StringComparer.Ordinal).Where(group => group.Count() > 1))
        {
            errors.Add($"The after-commit handlers {Names(shared)} are registered under the same name '{shared.Key}': give each AddAfterCommitHandler a name of its own, "
                + "and register a handler once for its event.");
        }

        if (errors.Count > 0)
            throw new InvalidOperationException("AddAfterCommitHandler: " + string.Join(" ", errors));

        _byEvent = all.GroupBy(registration => registration.EventType).ToDictionary(group => group.Key, group => group.ToArray());
        _byName = all.ToDictionary(registration => (registration.EventName!, registration.HandlerName));
    }

    public bool IsEmpty => _byName.Count == 0;

    // The handlers of the exact type of the event, in registration order: never those of an interface or a base type.
    public IReadOnlyList<AfterCommitRegistration> For(Type eventType) => _byEvent.TryGetValue(eventType, out var found) ? found : [];

    public AfterCommitRegistration? Find(string eventName, string handlerName) => _byName.GetValueOrDefault((eventName, handlerName));

    private static string Names(IEnumerable<AfterCommitRegistration> registrations) =>
        string.Join(" and ", registrations.Select(registration => $"{registration.HandlerType.Name} of {registration.EventType.Name}"));
}

// An after-commit handler registered by AddAfterCommitHandler, and how its messages are written, read and handled.
internal abstract class AfterCommitRegistration(Type eventType, Type handlerType, string handlerName)
{
    // The options of the payloads: a message written by a version of the application is read by the next one, so they never change.
    protected static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.General);

    public Type EventType { get; } = eventType;

    public Type HandlerType { get; } = handlerType;

    public string? EventName { get; } = eventType.GetCustomAttribute<DomainEventNameAttribute>()?.Name;

    public string HandlerName { get; } = handlerName;

    public string Write(IDomainEvent domainEvent) => JsonSerializer.Serialize(domainEvent, EventType, PayloadOptions);

    // The event of a payload, or a JsonException when it no longer reads as the type of the event.
    public abstract IDomainEvent Read(string? payload);

    public abstract Task HandleAsync(IServiceProvider services, IDomainEvent domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken);

    public abstract Task OnFailedAsync(IServiceProvider services, IDomainEvent domainEvent, OutboxDelivery delivery, Exception exception, CancellationToken cancellationToken);
}

internal sealed class AfterCommitRegistration<TEvent, THandler>(string handlerName)
    : AfterCommitRegistration(typeof(TEvent), typeof(THandler), handlerName)
    where TEvent : IDomainEvent
    where THandler : class, IAfterCommitHandler<TEvent>
{
    public override IDomainEvent Read(string? payload) =>
        (payload is null ? default : JsonSerializer.Deserialize<TEvent>(payload, PayloadOptions))
        ?? throw new JsonException($"The payload of the message is empty: it holds no {typeof(TEvent).Name}.");

    public override Task HandleAsync(IServiceProvider services, IDomainEvent domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken) =>
        services.GetRequiredService<THandler>().Handle((TEvent)domainEvent, delivery, cancellationToken);

    public override Task OnFailedAsync(IServiceProvider services, IDomainEvent domainEvent, OutboxDelivery delivery, Exception exception, CancellationToken cancellationToken) =>
        ((IAfterCommitHandler<TEvent>)services.GetRequiredService<THandler>()).OnFailedAsync((TEvent)domainEvent, delivery, exception, cancellationToken);
}
