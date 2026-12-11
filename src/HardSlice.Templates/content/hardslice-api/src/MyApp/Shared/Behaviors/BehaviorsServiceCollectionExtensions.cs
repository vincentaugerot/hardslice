using Microsoft.Extensions.DependencyInjection.Extensions;
using MyApp.Shared.Messaging;

namespace MyApp.Shared.Behaviors;

public static class BehaviorsServiceCollectionExtensions
{
    // The pipeline every request goes through, outermost first, whatever the order of the lines of Program.cs: the logs see every
    // outcome, validation rejects an invalid request before any transaction opens, and the transaction wraps the handler and the
    // publication of its domain events.
    public static IServiceCollection AddPipelineBehaviors(this IServiceCollection services) =>
        services
            .AddScoped<DomainEventPublisher>()
            .AddPipelineBehaviorAt(typeof(LoggingBehavior<,>), LoggingPosition)
            .AddPipelineBehaviorAt(typeof(ValidationBehavior<,>), ValidationPosition)
            .AddPipelineBehaviorAt(typeof(TransactionBehavior<,>), TransactionPosition);

    // A pipeline behavior that a module brings, such as a journal of the commands that reads a service of the module, placed at
    // its stage among the behaviors above, whatever the order in which the module and AddPipelineBehaviors are registered:
    // services.AddPipelineBehavior(typeof(ActivityLogBehavior<,>), PipelineStage.InTransaction). <behavior> is a generic type
    // definition that implements IPipelineBehavior<TRequest, TResponse>, which runs for every request that satisfies its constraints,
    // such as where TCommand : ICommand<TResponse> for the commands alone, or a type that implements it for one request.
    // Behaviors of the same stage run in the order of their registrations.
    public static IServiceCollection AddPipelineBehavior(this IServiceCollection services, Type behavior, PipelineStage stage) =>
        services.AddPipelineBehaviorAt(behavior, stage switch
        {
            PipelineStage.BeforeValidation => LoggingPosition + 1,
            PipelineStage.BeforeTransaction => ValidationPosition + 1,
            PipelineStage.InTransaction => TransactionPosition + 1,
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, "AddPipelineBehavior: unknown pipeline stage."),
        });

    private const int LoggingPosition = 0;
    private const int ValidationPosition = 10;
    private const int TransactionPosition = 20;

    private static IServiceCollection AddPipelineBehaviorAt(this IServiceCollection services, Type behavior, int position)
    {
        ArgumentNullException.ThrowIfNull(behavior);
        if (services.Any(service => service.ImplementationInstance is PipelineBehaviorPosition registered && registered.Behavior == behavior))
            throw new InvalidOperationException($"AddPipelineBehavior: {behavior.Name} is already registered: it would run twice for each request.");

        var contracts = behavior.GetInterfaces()
            .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>))
            .ToList();
        if (contracts.Count == 0)
            throw new ArgumentException($"AddPipelineBehavior: {behavior.Name} does not implement IPipelineBehavior<TRequest, TResponse>.", nameof(behavior));

        if (behavior.IsGenericTypeDefinition)
            services.AddScoped(typeof(IPipelineBehavior<,>), behavior);
        else
            foreach (var contract in contracts)
                services.AddScoped(contract, behavior);

        services.AddSingleton(new PipelineBehaviorPosition(behavior, position));
        services.TryAddSingleton<PipelineBehaviorPositions>();
        return services;
    }
}

// The stage of the pipeline at which a behavior that a module brings runs, among the logs, the validation and the transaction of
// Shared/Behaviors.
public enum PipelineStage
{
    // After the logs, before the validation: it sees every request, an invalid one included, and runs outside any transaction.
    BeforeValidation,

    // After the validation, before the transaction opens: it sees the valid requests alone, outside any transaction.
    BeforeTransaction,

    // Inside the transaction of a command, around its handler: what it writes through AppDbContext commits with the command, and an
    // exception that the command throws, after its handler included, rolls it back. A behavior constrained to the commands, as
    // TransactionBehavior is by where TCommand : ICommand<TResponse>: a query has no transaction, and would reach it around its handler.
    InTransaction,
}
