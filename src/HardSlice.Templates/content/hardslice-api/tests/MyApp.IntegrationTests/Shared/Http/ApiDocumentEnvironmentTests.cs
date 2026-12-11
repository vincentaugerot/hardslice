using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.OpenApi;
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

        var paths = await DocumentPathsAsync(app);

        paths.Count.ShouldBe(Endpoints(app).Count);
        app.Services.GetRequiredService<IHostEnvironment>().IsApiDocument().ShouldBeTrue();
        app.Services.GetServices<IHostedService>().Select(service => service.GetType().Name).ShouldBe(["GenericWebHostService"]);
        logs.Lines.Where(line => line.Level >= LogLevel.Warning).Select(line => $"{line.Category}: {line.Message}").ShouldBeEmpty();
    }

    // A FallbackPolicy that refuses a caller without a session, as docs/rules/HS015.md proposes, refuses an anonymous request of the
    // document too: the build never sends one, it reads the document from the services of the application.
    [Fact]
    public async Task Describes_every_endpoint_under_a_fallback_policy_that_refuses_every_caller()
    {
        await using var app = Application(ApiDocumentEnvironment.Name, new RecordedLogs(), services => services
            .AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAssertion(_ => false).Build()));

        var paths = await DocumentPathsAsync(app);

        paths.Count.ShouldBe(Endpoints(app).Count);
    }

    // The same application in any other environment validates its options and builds its singletons at start: only ApiDocument leaves
    // them out.
    [Fact]
    public async Task Validates_its_options_at_start_in_any_other_environment()
    {
        await using var app = Application(Environments.Production, new RecordedLogs());

        Should.Throw<Exception>(() => app.CreateClient());
    }

    // The paths of the document, read as the build reads it, from the services of the application and never through an HTTP request,
    // which the authorization of the application may refuse: v1 is the name of the document of AddApiDocument, at DocumentPath.
    private static async Task<List<string>> DocumentPathsAsync(WebApplicationFactory<Program> app)
    {
        var document = await app.Services.GetRequiredKeyedService<IOpenApiDocumentProvider>("v1")
            .GetOpenApiDocumentAsync(TestContext.Current.CancellationToken);
        return [.. document.Paths.Keys];
    }

    // The routes of the endpoints that the document describes: all but those that say ExcludeFromDescription(), such as the document
    // itself, the health check, or the pages and the fallbacks that an application serves next to its API.
    private static List<string> Endpoints(WebApplicationFactory<Program> app) =>
        [.. app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IExcludeFromDescriptionMetadata>() is not { ExcludeFromDescription: true })
            .Select(endpoint => endpoint.RoutePattern.RawText!)
            .Distinct()];

    private static WebApplicationFactory<Program> Application(string environment, RecordedLogs logs, Action<IServiceCollection>? configure = null) =>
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
                configure?.Invoke(services);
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
