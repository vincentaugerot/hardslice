using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MyApp.IntegrationTests.Shared.Messaging;
using MyApp.Shared.Http;
using MyApp.Shared.Persistence;

namespace MyApp.IntegrationTests.Shared.Http;

// The application as the build starts it to write its OpenAPI document, in the environment ApiDocument: without a database or a secret,
// with an option validated at start that has no value, a hosted service and a singleton built at start that need them, it starts,
// describes every endpoint and logs no warning nor error. No database: these tests never start the container of the tests.
public sealed class ApiDocumentEnvironmentTests
{
    [Fact]
    public async Task Describes_every_endpoint_without_a_database_a_secret_or_a_valid_option_and_logs_nothing_wrong()
    {
        var logs = new RecordedLogs();
        await using var app = Application(ApiDocumentEnvironment.Name, logs);

        var response = await app.CreateClient().GetAsync(ApiDocumentServiceCollectionExtensions.DocumentPath, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var document = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Select(endpoint => endpoint.RoutePattern.RawText!)
            .Where(route => route != ApiDocumentServiceCollectionExtensions.DocumentPath && !route.StartsWith(ApiHealthCheckServiceCollectionExtensions.HealthPath, StringComparison.Ordinal))
            .Distinct()
            .ToList();
        document["paths"]!.AsObject().Count.ShouldBe(endpoints.Count);
        app.Services.GetRequiredService<IHostEnvironment>().IsApiDocument().ShouldBeTrue();
        app.Services.GetServices<IHostedService>().Select(service => service.GetType().Name).ShouldBe(["GenericWebHostService"]);
        logs.Lines.Where(line => line.Level >= LogLevel.Warning).Select(line => $"{line.Category}: {line.Message}").ShouldBeEmpty();
    }

    // The same application in any other environment validates its options and builds its singletons at start: only ApiDocument leaves
    // them out.
    [Fact]
    public async Task Validates_its_options_at_start_in_any_other_environment()
    {
        await using var app = Application(Environments.Production, new RecordedLogs());

        Should.Throw<Exception>(() => app.CreateClient());
    }

    private static WebApplicationFactory<Program> Application(string environment, RecordedLogs logs) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("hostBuilder:reloadConfigOnChange", "false");
            builder.UseSetting($"ConnectionStrings:{PersistenceServiceCollectionExtensions.ConnectionStringName}", "");
            builder.ConfigureLogging(logging => logging.AddProvider(logs));
            builder.ConfigureServices(services =>
            {
                services.AddOptions<SettingOfADeployment>()
                    .Validate(setting => setting.Secret is not null, "SettingOfADeployment:Secret is required.")
                    .ValidateOnStart();
                services.AddHostedService<ServiceThatNeedsTheDatabase>();
                services.AddSingletonBuiltAtStart<StoreBuiltAtStart>(_ => throw new InvalidOperationException("The store reads the database."));
            });
        });

    private sealed class SettingOfADeployment
    {
        public string? Secret { get; set; }
    }

    private sealed class ServiceThatNeedsTheDatabase : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The service reads the database.");

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class StoreBuiltAtStart;
}
