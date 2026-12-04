using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace MyApp.Shared.Http;

// The requests that one address may send in a window, on the whole API, read from the section RateLimiting of the configuration,
// such as "RateLimiting": { "PermitLimit": 100, "WindowSeconds": 60 } in appsettings.json, or RateLimiting__PermitLimit in the
// environment. A limit or a window that is not positive stops the start of the application.
public sealed class RateLimitingOptions
{
    public const string Section = "RateLimiting";

    public int PermitLimit { get; set; } = 100;

    public int WindowSeconds { get; set; } = 60;
}

public static class RateLimitingServiceCollectionExtensions
{
    // The partition of the requests whose remote address is unknown, which share one window.
    internal const string UnknownAddress = "unknown";

    // The global limiter of the application, applied by app.UseRateLimiter() in Program.cs to every request, before any endpoint runs:
    // a fixed window per remote address, without a queue, answered with 429. It is the counterpart of the FallbackPolicy of
    // authorization (docs/rules/HS015.md): a module, the next one generated included, is covered without a line on its group. A
    // stricter policy of a module or of an endpoint is added here with limiter.AddPolicy and required by its group or its endpoint
    // with RequireRateLimiting: the request then passes both limits.
    // Behind a proxy, the remote address is that of the proxy until the forwarded headers of the proxies that the configuration names
    // are read, before the rate limiter (ForwardedHeadersServiceCollectionExtensions): otherwise every client shares one window.
    public static IServiceCollection AddRateLimitingPerAddress(this IServiceCollection services)
    {
        services.AddOptions<RateLimitingOptions>()
            .BindConfiguration(RateLimitingOptions.Section)
            .Validate(options => options.PermitLimit > 0, "RateLimiting:PermitLimit must be a positive number of requests.")
            .Validate(options => options.WindowSeconds > 0, "RateLimiting:WindowSeconds must be a positive number of seconds.")
            .ValidateOnStart();

        return services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = WriteRejectionAsync;
            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                var options = httpContext.RequestServices.GetRequiredService<IOptions<RateLimitingOptions>>().Value;
                return RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? UnknownAddress,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.PermitLimit,
                        Window = TimeSpan.FromSeconds(options.WindowSeconds),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    });
            });
        });
    }

    // The 429, with the seconds left in the window in Retry-After and the problem details that the other errors of the API write.
    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            httpContext.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);

        // The status is the answer: a client whose Accept header refuses problem details still gets it, without a body.
        await httpContext.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = { Title = "Too many requests.", Detail = "This address sent too many requests: retry after the delay of Retry-After." }
        });
    }
}
