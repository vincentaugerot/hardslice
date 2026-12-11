using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MyApp.Shared.Messaging;

public static class MessagingServiceCollectionExtensions
{
    // Handlers and validators are registered by their module; the pipeline behaviors by AddPipelineBehaviors, and those of a module
    // by AddPipelineBehavior.
    public static IServiceCollection AddMediator(this IServiceCollection services)
    {
        services.TryAddSingleton<PipelineBehaviorPositions>();
        return services.AddScoped<IMediator, Mediator>();
    }
}
