using System.Collections.Immutable;

namespace HardSlice.Analyzers.Configuration;

// The keys of 'contracts' in hardslice.json, in the order of the generated file.
internal static class ContractKeys
{
    public const string Entity = "entity";
    public const string AggregateRoot = "aggregateRoot";
    public const string DomainEvent = "domainEvent";
    public const string Command = "command";
    public const string SystemCommand = "systemCommand";
    public const string Query = "query";
    public const string RequestHandler = "requestHandler";
    public const string DomainEventHandler = "domainEventHandler";
    public const string AfterCommitHandler = "afterCommitHandler";
    public const string ExternalEffect = "externalEffect";

    public static ImmutableArray<string> All { get; } =
        [Entity, AggregateRoot, DomainEvent, Command, SystemCommand, Query, RequestHandler, DomainEventHandler, AfterCommitHandler, ExternalEffect];

    // Keys a file may leave out: an application without work in the background declares no system command, and one generated
    // before the outbox declares neither the after-commit handlers nor the ports of the external effects.
    // An array: three arguments would bind the params ReadOnlySpan overload, which System.Memory holds on netstandard2.0.
    public static ImmutableHashSet<string> Optional { get; } = ImmutableHashSet.Create(new[] { SystemCommand, AfterCommitHandler, ExternalEffect });

    // The value the template generates for each key, as an example in diagnostics.
    public static string Example(string key) => key switch
    {
        Entity => "MyApp.Domain.IEntity, MyApp.Domain",
        AggregateRoot => "MyApp.Domain.IAggregateRoot, MyApp.Domain",
        DomainEvent => "MyApp.Domain.IDomainEvent, MyApp.Domain",
        Command => "MyApp.Shared.Messaging.ICommand`1, MyApp",
        SystemCommand => "MyApp.Shared.Messaging.ISystemCommand`1, MyApp",
        Query => "MyApp.Shared.Messaging.IQuery`1, MyApp",
        RequestHandler => "MyApp.Shared.Messaging.IRequestHandler`2, MyApp",
        DomainEventHandler => "MyApp.Shared.Messaging.IDomainEventHandler`1, MyApp",
        AfterCommitHandler => "MyApp.Shared.Messaging.IAfterCommitHandler`1, MyApp",
        ExternalEffect => "MyApp.Shared.Messaging.IExternalEffect, MyApp",
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null)
    };
}
