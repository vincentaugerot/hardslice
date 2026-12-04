namespace MyApp.Shared.Http;

// The health check of the API, GET /health, which the host of the image calls before it routes traffic to a new deployment
// (docs/deploying.md): 200 and "Healthy" once the application has started. It never reads the database, so a database out of reach
// leaves the API up and the host never restarts it for that. A check of a dependency that the API cannot serve without is added to
// AddHealthChecks() here, and written in docs/deploying.md.
// Not HealthCheckServiceCollectionExtensions, the name of the class of ASP.NET Core that AddHealthChecks belongs to: a test that
// imports both namespaces would not compile.
public static class ApiHealthCheckServiceCollectionExtensions
{
    public const string HealthPath = "/health";

    public static IServiceCollection AddHealthCheckOfTheApi(this IServiceCollection services)
    {
        services.AddHealthChecks();
        return services;
    }

    // Open to every caller, under a FallbackPolicy too, and limited by address as every request of the API. Left out of the OpenAPI
    // document, which describes what the clients of the API call.
    public static IEndpointConventionBuilder MapHealthCheckOfTheApi(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapHealthChecks(HealthPath)
            .AllowAnonymous()
            .ExcludeFromDescription();
}
