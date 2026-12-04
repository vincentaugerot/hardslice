using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace MyApp.Shared.Http;

// The proxies in front of the API whose forwarded headers it reads, read from the section ForwardedHeaders of the configuration, such
// as "ForwardedHeaders": { "KnownProxies": [ "10.0.0.5" ], "KnownNetworks": [ "10.0.0.0/8" ] } in appsettings.json, or
// ForwardedHeaders__KnownProxies__0 in the environment. None by default: the remote address of a request is that of its connection,
// and a header that a client writes never changes it. Behind a proxy, name it, or the network of the platform that runs the API:
// the remote address then becomes the client that the proxy names in X-Forwarded-For, and the scheme the one of X-Forwarded-Proto.
// ForwardLimit is the number of proxies in front of the API, 1 by default, each of them named. An address or a network that does not
// parse stops the start of the application.
public sealed class ForwardedHeadersSettings
{
    public const string Section = "ForwardedHeaders";

    public string[] KnownProxies { get; set; } = [];

    public string[] KnownNetworks { get; set; } = [];

    public int ForwardLimit { get; set; } = 1;

    internal bool NamesAProxy => KnownProxies.Length > 0 || KnownNetworks.Length > 0;
}

public static class ForwardedHeadersServiceCollectionExtensions
{
    public static IServiceCollection AddForwardedHeadersOfKnownProxies(this IServiceCollection services)
    {
        services.AddOptions<ForwardedHeadersSettings>()
            .BindConfiguration(ForwardedHeadersSettings.Section)
            .Validate(
                settings => settings.KnownProxies.All(proxy => IPAddress.TryParse(proxy, out _)),
                "ForwardedHeaders:KnownProxies must hold IP addresses only, such as 10.0.0.5.")
            .Validate(
                settings => settings.KnownNetworks.All(network => System.Net.IPNetwork.TryParse(network, out _)),
                "ForwardedHeaders:KnownNetworks must hold networks in CIDR notation only, such as 10.0.0.0/8.")
            .Validate(settings => settings.ForwardLimit > 0, "ForwardedHeaders:ForwardLimit must be a positive number of proxies.")
            .ValidateOnStart();

        services.AddOptions<ForwardedHeadersOptions>().Configure<IOptions<ForwardedHeadersSettings>>((options, settings) =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = settings.Value.ForwardLimit;
            // The proxies of the configuration replace the loopback that ASP.NET Core trusts by default. Both lists are never left
            // empty with the middleware on: ASP.NET Core would then trust the headers of any address.
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            foreach (var proxy in settings.Value.KnownProxies)
                options.KnownProxies.Add(IPAddress.Parse(proxy));
            foreach (var network in settings.Value.KnownNetworks)
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        });
        return services;
    }

    // First in the pipeline of Program.cs, before the rate limiter and anything else that reads the remote address of a request.
    // Without a proxy named in the configuration, nothing is added.
    public static IApplicationBuilder UseForwardedHeadersOfKnownProxies(this IApplicationBuilder app)
    {
        var settings = app.ApplicationServices.GetRequiredService<IOptions<ForwardedHeadersSettings>>().Value;
        return settings.NamesAProxy ? app.UseForwardedHeaders() : app;
    }
}
