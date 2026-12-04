using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using MyApp.Shared.Http;

namespace MyApp.IntegrationTests.Shared.Http;

// The address of the client, which the limit of requests by address reads, comes from X-Forwarded-For only when the connection comes
// from a proxy that the configuration names. The limit of one request by address shows which address the application read.
public sealed class ForwardedHeadersTests(PostgresDatabase database)
{
    private static readonly IPAddress Proxy = IPAddress.Parse("10.0.0.5");
    private const string Client = "203.0.113.7";
    private const string OtherClient = "198.51.100.9";

    [Theory]
    [InlineData("KnownProxies:0", "10.0.0.5")]
    [InlineData("KnownNetworks:0", "10.0.0.0/8")]
    public async Task Reads_the_address_of_the_client_in_X_Forwarded_For_of_a_known_proxy(string setting, string value)
    {
        await using var app = new AppFactory(database).KeepRateLimits();
        using var behindProxy = app.WithWebHostBuilder(builder => LimitToOneRequest(builder)
            .UseSetting($"{ForwardedHeadersSettings.Section}:{setting}", value));
        var proxy = behindProxy.CreateClientFrom(Proxy);

        (await GetAsync(proxy, forwardedFor: Client)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(proxy, forwardedFor: OtherClient)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(proxy, forwardedFor: Client)).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Ignores_X_Forwarded_For_of_a_proxy_that_the_configuration_does_not_name()
    {
        await using var app = new AppFactory(database).KeepRateLimits();
        using var behindProxy = app.WithWebHostBuilder(builder => LimitToOneRequest(builder)
            .UseSetting($"{ForwardedHeadersSettings.Section}:KnownProxies:0", "10.0.0.5"));
        var unknownProxy = behindProxy.CreateClientFrom(IPAddress.Parse("10.0.0.6"));

        (await GetAsync(unknownProxy, forwardedFor: Client)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(unknownProxy, forwardedFor: OtherClient)).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    // ASP.NET Core trusts a proxy on the loopback by default: without a proxy in the configuration, the application trusts none.
    [Fact]
    public async Task Ignores_X_Forwarded_For_when_the_configuration_names_no_proxy()
    {
        await using var app = new AppFactory(database).KeepRateLimits();
        using var direct = app.WithWebHostBuilder(builder => LimitToOneRequest(builder));
        var loopback = direct.CreateClientFrom(IPAddress.Loopback);

        (await GetAsync(loopback, forwardedFor: Client)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(loopback, forwardedFor: OtherClient)).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Theory]
    [InlineData("KnownProxies:0", "proxy.internal", "ForwardedHeaders:KnownProxies must hold IP addresses only, such as 10.0.0.5.")]
    [InlineData("KnownNetworks:0", "10.0.0.0", "ForwardedHeaders:KnownNetworks must hold networks in CIDR notation only, such as 10.0.0.0/8.")]
    [InlineData("ForwardLimit", "0", "ForwardedHeaders:ForwardLimit must be a positive number of proxies.")]
    public async Task Stops_the_start_of_the_application_on_a_setting_that_does_not_parse(string setting, string value, string message)
    {
        await using var app = new AppFactory(database);
        using var misconfigured = app.WithWebHostBuilder(builder => builder.UseSetting($"{ForwardedHeadersSettings.Section}:{setting}", value));

        misconfigured.StartFailure<OptionsValidationException>().Failures.ShouldContain(message);
    }

    private static IWebHostBuilder LimitToOneRequest(IWebHostBuilder builder) => builder
        .UseSetting($"{RateLimitingOptions.Section}:{nameof(RateLimitingOptions.PermitLimit)}", "1")
        .UseSetting($"{RateLimitingOptions.Section}:{nameof(RateLimitingOptions.WindowSeconds)}", "3600");

    private static async Task<HttpResponseMessage> GetAsync(HttpClient client, string forwardedFor)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("X-Forwarded-For", forwardedFor);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
