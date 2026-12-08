using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MyApp.Shared.Http;

// The health check of the API, GET /health, which the host of the image calls before it routes traffic to a new deployment
// (docs/deploying.md): 200 and "Healthy" once the application has started. It never reads the database, so a database out of reach
// leaves the API up and the host never restarts it for that. A check of a dependency that the API cannot serve without is added to
// AddHealthChecks() here, and written in docs/deploying.md.
// The health check of the outbox, GET /health/outbox, has a path of its own, for a monitor to alert on: 200 while it is Healthy, 503
// with its description while it is Degraded, such as a message that failed for good (OutboxHealthCheck). GET /health leaves it out.
// Not HealthCheckServiceCollectionExtensions, the name of the class of ASP.NET Core that AddHealthChecks belongs to: a test that
// imports both namespaces would not compile.
public static class ApiHealthCheckServiceCollectionExtensions
{
    public const string HealthPath = "/health";

    public const string OutboxHealthPath = "/health/outbox";

    public static IServiceCollection AddHealthCheckOfTheApi(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<OutboxHealthCheck>(OutboxHealthCheck.Name, tags: [OutboxHealthCheck.Name]);
        return services;
    }

    // Open to every caller, under a FallbackPolicy too, and limited by address as every request of the API. Left out of the OpenAPI
    // document, which describes what the clients of the API call.
    public static IEndpointConventionBuilder MapHealthCheckOfTheApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks(OutboxHealthPath, new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains(OutboxHealthCheck.Name),
                ResultStatusCodes =
                {
                    [HealthStatus.Healthy] = StatusCodes.Status200OK,
                    [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable,
                    [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable,
                },
                ResponseWriter = WriteStatusAndDescriptions,
            })
            .AllowAnonymous()
            .ExcludeFromDescription();
        return endpoints.MapHealthChecks(HealthPath, new HealthCheckOptions { Predicate = check => !check.Tags.Contains(OutboxHealthCheck.Name) })
            .AllowAnonymous()
            .ExcludeFromDescription();
    }

    // "Degraded: 1 messages failed for good, ...", in plain text.
    private static Task WriteStatusAndDescriptions(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "text/plain; charset=utf-8";
        var descriptions = report.Entries.Values.Select(entry => entry.Description).Where(description => !string.IsNullOrEmpty(description));
        return context.Response.WriteAsync($"{report.Status}: {string.Join(" ", descriptions)}");
    }
}
