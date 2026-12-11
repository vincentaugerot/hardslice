using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace MyApp.Shared.Http;

// The requests that the API takes in a window, read from the section RateLimiting of the configuration, such as
// "RateLimiting": { "PathPrefix": "", "PermitLimit": 100, "UserPermitLimit": 300, "WindowSeconds": 60 } in appsettings.json, or
// RateLimiting__PermitLimit in the environment. A limit or a window that is not positive, or a prefix that is neither empty nor a path
// that starts with a slash, stops the start of the application.
public sealed class RateLimitingOptions
{
    public const string Section = "RateLimiting";

    // The path under which the requests are counted, such as /api, the prefix of routes.prefix in hardslice.json, for an application
    // that serves its pages and their files beside its API: the requests outside it are never limited. Empty, every request counts.
    public string PathPrefix { get; set; } = "";

    // The requests of one address without a session in a window: every request, until the application signs its users in.
    public int PermitLimit { get; set; } = 100;

    // The requests of one signed-in user in a window, wherever they come from: the members of a team behind the same address each
    // have their own.
    public int UserPermitLimit { get; set; } = 300;

    public int WindowSeconds { get; set; } = 60;
}

public static class RateLimitingServiceCollectionExtensions
{
    // The partition of the requests without a session whose remote address is unknown, which share one window.
    internal const string UnknownAddress = "unknown";

    // The global limiter of the API, applied by app.UseRateLimiter() in Program.cs to every request under RateLimiting:PathPrefix,
    // before any endpoint runs: a fixed window per signed-in user, or per remote address for a request without a session, without a
    // queue, answered with 429. It is the counterpart of the FallbackPolicy of authorization (docs/rules/HS015.md): a module, the next
    // one generated included, is covered without a line on its group. A stricter policy of a module or of an endpoint is added here with
    // limiter.AddPolicy and required by its group or its endpoint with RequireRateLimiting: the request then passes both limits.
    // The user of the request is known once the authentication of the application, if it has one, has run: app.UseAuthentication()
    // goes before app.UseRateLimiter() in Program.cs. Behind a proxy, the remote address is that of the proxy until the forwarded headers
    // of the proxies that the configuration names are read, before the rate limiter (ForwardedHeadersServiceCollectionExtensions):
    // otherwise every client without a session shares one window.
    public static IServiceCollection AddRateLimitingOfTheApi(this IServiceCollection services)
    {
        services.AddOptions<RateLimitingOptions>()
            .BindConfiguration(RateLimitingOptions.Section)
            .Validate(options => options.PathPrefix.Length == 0 || (options.PathPrefix.StartsWith('/') && !options.PathPrefix.EndsWith('/')),
                "RateLimiting:PathPrefix must be empty or a path that starts with a slash and does not end with one, such as /api.")
            .Validate(options => options.PermitLimit > 0, "RateLimiting:PermitLimit must be a positive number of requests.")
            .Validate(options => options.UserPermitLimit > 0, "RateLimiting:UserPermitLimit must be a positive number of requests.")
            .Validate(options => options.WindowSeconds > 0, "RateLimiting:WindowSeconds must be a positive number of seconds.")
            .ValidateOnStart();

        return services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = WriteRejectionAsync;
            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                var options = httpContext.RequestServices.GetRequiredService<IOptions<RateLimitingOptions>>().Value;
                if (!httpContext.Request.Path.StartsWithSegments(options.PathPrefix))
                    return RateLimitPartition.GetNoLimiter(string.Empty);

                var user = UserOf(httpContext);
                return user is null
                    ? FixedWindow($"address:{httpContext.Connection.RemoteIpAddress?.ToString() ?? UnknownAddress}", options.PermitLimit, options)
                    : FixedWindow($"user:{user}", options.UserPermitLimit, options);
            });
        });
    }

    // The identifier of the signed-in user of the request, or null without a session: the claim NameIdentifier, or the name of the
    // identity when the scheme of the application gives no such claim.
    private static string? UserOf(HttpContext httpContext) =>
        httpContext.User.Identity?.IsAuthenticated == true
            ? httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? httpContext.User.Identity.Name
            : null;

    private static RateLimitPartition<string> FixedWindow(string partition, int permitLimit, RateLimitingOptions options) =>
        RateLimitPartition.GetFixedWindowLimiter(partition, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromSeconds(options.WindowSeconds),
            QueueLimit = 0,
            AutoReplenishment = true
        });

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
            ProblemDetails = { Title = "Too many requests.", Detail = "Too many requests in this window: retry after the delay of Retry-After." }
        });
    }
}
