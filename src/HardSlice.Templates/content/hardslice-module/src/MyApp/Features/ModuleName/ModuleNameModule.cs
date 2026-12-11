namespace MyApp.Features.ModuleName;

// The public contract of the module: Program.cs registers and maps it, other modules use only the types of this namespace (HS012).
#if (IsPartial)
public static partial class ModuleNameModule
#else
public static class ModuleNameModule
#endif
{
    // The route of the group that maps the endpoints of the module: the integration tests of its slices call theirs under it.
    public const string Route = "/module-route";

    // Handlers are registered by their contract only: endpoints reach them through IMediator, never directly.
    public static IServiceCollection AddModuleNameModule(this IServiceCollection services) =>
        services;

#if (EnvironmentIsGiven)
    // Each slice maps its endpoint on the group of the module, in the environment Environment alone: elsewhere its routes answer 404,
    // and the group stays out of the OpenAPI document. <Slice>Endpoint.Map(group).
    public static IEndpointRouteBuilder MapModuleNameModule(this IEndpointRouteBuilder endpoints)
    {
        if (!endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().IsEnvironment(Environment))
            return endpoints;

#if (RequireIsGiven)
        // The group requires the authorization policy Policy of each of its endpoints.
        var group = endpoints.MapGroup(Route).RequireAuthorization(Policy).ExcludeFromDescription();
#else
        var group = endpoints.MapGroup(Route).ExcludeFromDescription();
#endif
        return endpoints;
    }
#elif (RequireIsGiven)
    // Each slice maps its endpoint on the group of the module, which requires the authorization policy Policy of each of them:
    // <Slice>Endpoint.Map(group).
    public static IEndpointRouteBuilder MapModuleNameModule(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(Route).RequireAuthorization(Policy);
        return endpoints;
    }
#else
    // Each slice maps its endpoint on the group of the module: <Slice>Endpoint.Map(group).
    public static IEndpointRouteBuilder MapModuleNameModule(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(Route);
        return endpoints;
    }
#endif
}
