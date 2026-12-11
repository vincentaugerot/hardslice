using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MyApp.Shared.Http;

namespace MyApp.IntegrationTests.Shared.Http;

// The limit of requests of the API covers every request under RateLimiting:PathPrefix, every request by default, a route that no module
// maps included, without a line on the group of a module: per signed-in user, or per address without a session. AppFactory lifts it,
// unless the test keeps it with KeepRateLimits().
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

    // An application that serves its pages and their files beside its API under /api: a reload of a page costs nothing of the limit.
    [Fact]
    public async Task Counts_only_the_requests_under_the_prefix_of_its_configuration()
    {
        await using var app = new AppFactory(database).KeepRateLimits();
        using var limited = app.WithWebHostBuilder(builder => Limit(builder, permitLimit: 1, pathPrefix: "/api"));
        var client = limited.CreateClientFrom(Client);

        for (var request = 0; request < 3; request++)
        {
            (await GetAsync(client, "/")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await GetAsync(client, "/app.js")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await GetAsync(client, "/apiary")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        (await GetAsync(client, "/api/rooms")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(client, "/api")).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    // The members of a team behind the same address, such as the box of an office, each have their own window, with the limit of a
    // user, beside the window of the address for the requests without a session.
    [Fact]
    public async Task Gives_each_signed_in_user_a_window_of_their_own_with_the_limit_of_a_user()
    {
        await using var app = new AppFactory(database).KeepRateLimits();
        using var limited = app.WithWebHostBuilder(builder =>
        {
            Limit(builder, permitLimit: 1, userPermitLimit: 2);
            builder.ConfigureTestServices(services => services.AddAuthentication(UserFromHeaderHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, UserFromHeaderHandler>(UserFromHeaderHandler.SchemeName, null));
        });
        var anonymous = limited.CreateClientFrom(Client);
        var ana = SignedIn(limited.CreateClientFrom(Client), "ana");
        var ben = SignedIn(limited.CreateClientFrom(Client), "ben");

        (await GetAsync(anonymous)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(anonymous)).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await GetAsync(ana)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(ana)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(ana)).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await GetAsync(ben)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("PermitLimit", "0", "RateLimiting:PermitLimit must be a positive number of requests.")]
    [InlineData("UserPermitLimit", "0", "RateLimiting:UserPermitLimit must be a positive number of requests.")]
    [InlineData("WindowSeconds", "0", "RateLimiting:WindowSeconds must be a positive number of seconds.")]
    [InlineData("PathPrefix", "api", "RateLimiting:PathPrefix must be empty or a path that starts with a slash and does not end with one, such as /api.")]
    [InlineData("PathPrefix", "/api/", "RateLimiting:PathPrefix must be empty or a path that starts with a slash and does not end with one, such as /api.")]
    public async Task Stops_the_start_of_the_application_on_a_setting_out_of_its_range(string setting, string value, string message)
    {
        await using var app = new AppFactory(database).KeepRateLimits();
        using var misconfigured = app.WithWebHostBuilder(builder => builder.UseSetting($"{RateLimitingOptions.Section}:{setting}", value));

        misconfigured.StartFailure<OptionsValidationException>().Failures.ShouldContain(message);
    }

    // A window of one hour, which no test outlasts.
    private static void Limit(IWebHostBuilder builder, int permitLimit, int userPermitLimit = 300, string pathPrefix = "") => builder
        .UseSetting($"{RateLimitingOptions.Section}:{nameof(RateLimitingOptions.PathPrefix)}", pathPrefix)
        .UseSetting($"{RateLimitingOptions.Section}:{nameof(RateLimitingOptions.PermitLimit)}", permitLimit.ToString())
        .UseSetting($"{RateLimitingOptions.Section}:{nameof(RateLimitingOptions.UserPermitLimit)}", userPermitLimit.ToString())
        .UseSetting($"{RateLimitingOptions.Section}:{nameof(RateLimitingOptions.WindowSeconds)}", "3600");

    private static HttpClient SignedIn(HttpClient client, string user)
    {
        client.DefaultRequestHeaders.Add(UserFromHeaderHandler.Header, user);
        return client;
    }

    private static Task<HttpResponseMessage> GetAsync(HttpClient client, string path = "/") =>
        client.GetAsync(path, TestContext.Current.CancellationToken);

    // The scheme of this test, which stands for the authentication of the application: the user of a request is the one that its header
    // names. ASP.NET Core runs the authentication of a registered scheme first, before the rate limiter, as app.UseAuthentication() in
    // Program.cs would.
    private sealed class UserFromHeaderHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "UserFromHeader";

        public const string Header = "X-Test-User";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(Request.Headers.TryGetValue(Header, out var user)
                ? AuthenticateResult.Success(new AuthenticationTicket(
                    new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.ToString())], SchemeName)), SchemeName))
                : AuthenticateResult.NoResult());
    }
}
