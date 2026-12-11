using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MyApp.Shared.Messaging;

// What a module declares about each of its commands for a module that reads it across the application, such as the label of a command
// in a journal of activity: the module of the command declares it next to its registration, with a type of the module that reads it
// or of Shared, and never depends on that module, which reads every declaration through ICommandMetadata<TMetadata>. A module that
// reads them may be removed without changing the others but for their declarations.
public static class CommandMetadataServiceCollectionExtensions
{
    // Declares <metadata> for the command TCommand, such as services.AddCommandMetadata<RenameRoomCommand, ActivityLabel>(new("Room renamed")).
    // One declaration of a TMetadata by command: ICommandMetadata<TMetadata> refuses a second one.
    public static IServiceCollection AddCommandMetadata<TCommand, TMetadata>(this IServiceCollection services, TMetadata metadata)
        where TCommand : notnull
        where TMetadata : notnull
    {
        ArgumentNullException.ThrowIfNull(metadata);
        if (!typeof(TCommand).GetInterfaces().Any(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ICommand<>)))
            throw new ArgumentException($"AddCommandMetadata: {typeof(TCommand).Name} is no ICommand<TResponse>.", nameof(TCommand));

        services.AddSingleton(new CommandMetadata<TMetadata>(typeof(TCommand), metadata));
        services.TryAddSingleton(typeof(ICommandMetadata<>), typeof(CommandMetadataRegistry<>));
        return services;
    }
}

// One declaration of AddCommandMetadata.
public sealed record CommandMetadata<TMetadata>(Type Command, TMetadata Metadata) where TMetadata : notnull;

// The metadata TMetadata that the modules declare for their commands, by command, read by the module that needs it, such as a pipeline
// behavior that journals each command. Resolving it throws when a command declares two.
public interface ICommandMetadata<TMetadata> where TMetadata : notnull
{
    // Every command that declares a TMetadata, with it.
    IReadOnlyDictionary<Type, TMetadata> All { get; }

    // The TMetadata of the command <command>, false when it declares none.
    bool TryGet(Type command, [MaybeNullWhen(false)] out TMetadata metadata);
}

internal sealed class CommandMetadataRegistry<TMetadata> : ICommandMetadata<TMetadata> where TMetadata : notnull
{
    public CommandMetadataRegistry(IEnumerable<CommandMetadata<TMetadata>> declarations)
    {
        var all = new Dictionary<Type, TMetadata>();
        foreach (var declaration in declarations)
        {
            if (!all.TryAdd(declaration.Command, declaration.Metadata))
                throw new InvalidOperationException(
                    $"AddCommandMetadata: {declaration.Command.Name} declares its {typeof(TMetadata).Name} twice. Keep one declaration, "
                    + "in the module of the command, next to its registration.");
        }

        All = all;
    }

    public IReadOnlyDictionary<Type, TMetadata> All { get; }

    public bool TryGet(Type command, [MaybeNullWhen(false)] out TMetadata metadata) => All.TryGetValue(command, out metadata);
}
