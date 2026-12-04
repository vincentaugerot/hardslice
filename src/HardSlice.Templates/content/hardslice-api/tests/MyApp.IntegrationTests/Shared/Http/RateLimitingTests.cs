using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MyApp.Shared.Http;

namespace MyApp.IntegrationTests.Shared.Http;

// The limit of requests by address covers the whole API, a route that no module maps included, without a line on the group of a
// module. AppFactory lifts it, unless the test keeps it with KeepRateLimits().
public sealed class RateLimitingTests(PostgresDatabase database)
{
    private static readonly IPAddress Client = IPAddress.Parse("203.0.113.7");
    private static readonly IPAddress OtherClient = IPAddress.Parse("198.51.100.9");

    [Fact]
    public async Task Answers_429_with_Retry_After_beyond_the_limit_of_an_address()
    {
        await using var app = new AppFactory(database).KeepRateLimits();
        using var limited = app.WithWebHostBuilder(builder => Limit(builder, permitLimit: 2));
        var client = limited.CreateClientFrom(Client);

        (await GetAsync(client)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(client)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var response = await GetAsync(client);

        response.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        int.Parse(response.Headers.GetValues("Retry-After").Single()).ShouldBeInRange(1, 3600);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        problem.ShouldNotBeNull();
        problem.Status.ShouldBe(429);
        problem.Title.ShouldBe("Too many requests.");
    }

    [Fact]
    public async Task Gives_each_address_a_window_of_its_own()
    {
        await using var app = new AppFactory(database).KeepRateLimits();
        using var limited = app.WithWebHostBuilder(builder => Limit(builder, permitLimit: 1));

        (await GetAsync(limited.CreateClientFrom(Client))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(limited.CreateClientFrom(OtherClient))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(limited.CreateClientFrom(Client))).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    // The limit of appsettings.json, as the application runs it in production.
    [Fact]
    public async Task Applies_the_limit_of_the_configuration_when_the_test_keeps_it()
    {
        await using var app = new AppFactory(database).KeepRateLimits();
        var permitLimit = app.Services.GetRequiredService<IOptions<RateLimitingOptions>>().Value.PermitLimit;
        var client = app.CreateClientFrom(Client);

        for (var request = 0; request < permitLimit; request++)
            (await GetAsync(client)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        (await GetAsync(client)).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Is_lifted_by_AppFactory_unless_the_test_keeps_it()
    {
        await using var app = new AppFactory(database);
        using var limited = app.WithWebHostBuilder(builder => Limit(builder, permitLimit: 1));
        var client = limited.CreateClientFrom(Client);

        for (var request = 0; request < 3; request++)
            (await GetAsync(client)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("PermitLimit", "RateLimiting:PermitLimit must be a positive number of requests.")]
    [InlineData("WindowSeconds", "RateLimiting:WindowSeconds must be a positive number of seconds.")]
    public async Task Stops_the_start_of_the_application_on_a_limit_that_is_not_positive(string setting, string message)
    {
        await using var app = new AppFactory(database).KeepRateLimits();
        using var misconfigured = app.WithWebHostBuilder(builder => builder.UseSetting($"{RateLimitingOptions.Section}:{setting}", "0"));

        misconfigured.StartFailure<OptionsValidationException>().Failures.ShouldContain(message);
    }

    // A window of one hour, which no test outlasts.
    private static void Limit(IWebHostBuilder builder, int permitLimit) => builder
        .UseSetting($"{RateLimitingOptions.Section}:{nameof(RateLimitingOptions.PermitLimit)}", permitLimit.ToString())
        .UseSetting($"{RateLimitingOptions.Section}:{nameof(RateLimitingOptions.WindowSeconds)}", "3600");

    private static Task<HttpResponseMessage> GetAsync(HttpClient client) =>
        client.GetAsync("/", TestContext.Current.CancellationToken);
}
