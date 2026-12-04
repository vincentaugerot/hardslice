using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MyApp.Shared.Http;
using MyApp.Shared.Persistence;

namespace MyApp.IntegrationTests.Shared.Http;

// The health check that the host of the image calls before it routes traffic to a deployment (docs/deploying.md).
public sealed class ApiHealthCheckTests(PostgresDatabase database)
{
    [Fact]
    public async Task Answers_healthy_once_the_application_has_started()
    {
        await using var app = new AppFactory(database);

        var response = await app.CreateClient().GetAsync(ApiHealthCheckServiceCollectionExtensions.HealthPath, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("Healthy");
    }

    // AddHealthChecks registers the publisher of the health checks, a hosted service internal to ASP.NET Core: AppFactory keeps it,
    // without the line of a hosted service of the application that no test could keep by its type.
    [Fact]
    public async Task Keeps_the_publisher_of_the_health_checks_that_AddHealthChecks_registers()
    {
        await using var app = new AppFactory(database);

        app.Services.GetServices<IHostedService>().Select(service => service.GetType().FullName)
            .ShouldContain("Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckPublisherHostedService");
    }

    // A database out of reach never makes the API unhealthy: the host would restart it for a fault that a restart does not fix.
    [Fact]
    public async Task Answers_healthy_without_a_reachable_database()
    {
        await using var app = new AppFactory(database);
        using var withoutDatabase = app.WithWebHostBuilder(builder => builder.UseSetting(
            $"ConnectionStrings:{PersistenceServiceCollectionExtensions.ConnectionStringName}",
            "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1"));

        var response = await withoutDatabase.CreateClient().GetAsync(ApiHealthCheckServiceCollectionExtensions.HealthPath, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // The host calls it without credentials, under a FallbackPolicy too, and the OpenAPI document leaves it out: it describes what the
    // clients of the API call.
    [Fact]
    public async Task Stays_open_to_every_caller_and_out_of_the_description_of_the_API()
    {
        await using var app = new AppFactory(database);

        var endpoint = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Single(candidate => candidate.RoutePattern.RawText == ApiHealthCheckServiceCollectionExtensions.HealthPath);

        endpoint.Metadata.GetMetadata<IAllowAnonymous>().ShouldNotBeNull();
        endpoint.Metadata.GetMetadata<IExcludeFromDescriptionMetadata>().ShouldNotBeNull().ExcludeFromDescription.ShouldBeTrue();
    }
}
