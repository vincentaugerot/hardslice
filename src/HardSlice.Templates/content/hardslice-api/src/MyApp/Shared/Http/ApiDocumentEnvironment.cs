using System.Reflection;
using Microsoft.Extensions.Options;
using MyApp.Shared.Persistence;

namespace MyApp.Shared.Http;

// The environment ApiDocument, in which the application runs when the build starts it to write its OpenAPI document to a file, as
// Microsoft.Extensions.ApiDescription.Server does once the application adds it (docs/deploying.md): its process, GetDocument.Insider,
// runs Program.cs up to app.Run() with a server that listens to nothing, without the environment, the configuration or the secrets of a
// deployment. The document needs the endpoints alone. So, in this environment, the application validates no option at start and starts
// no hosted service but the one that maps the endpoints: the outbox, the recurring commands, the health checks, Data Protection and the
// singletons built at start never reach for a database or a secret that the build does not have, and no error reaches the build.
// A service that a module registers, which the document does not need and which reads a secret or the network as soon as it is built,
// checks builder.Environment.IsApiDocument() in its registration. The application never runs in this environment otherwise.
public static class ApiDocumentEnvironment
{
    public const string Name = "ApiDocument";

    // The process of Microsoft.Extensions.ApiDescription.Server that starts the application at build time, which ASP.NET Core documents
    // as the way to recognize it.
    private const string DocumentProcess = "GetDocument.Insider";

    // The hosted service of ASP.NET Core that builds the pipeline of the application, and with it the endpoints that the document
    // describes. GetDocument.Insider gives it a server that listens to nothing.
    private const string WebHostService = "GenericWebHostService";

    // The options of WebApplication.CreateBuilder in Program.cs: the environment ApiDocument in the process that writes the document,
    // otherwise the environment that the host gives, from ASPNETCORE_ENVIRONMENT, Production without it.
    public static WebApplicationOptions Options(string[] args) => new()
    {
        Args = args,
        EnvironmentName = Assembly.GetEntryAssembly()?.GetName().Name == DocumentProcess ? Name : null,
    };

    public static bool IsApiDocument(this IHostEnvironment environment) =>
        environment.IsEnvironment(Name);

    // In the environment ApiDocument alone, the container of the application is built without the validation at start and the hosted
    // services, whatever the order of the lines of Program.cs: those that a module registers after this call are left out too.
    public static WebApplicationBuilder LeaveOutWhatTheApiDocumentDoesNotNeed(this WebApplicationBuilder builder)
    {
        if (builder.Environment.IsApiDocument())
            builder.Host.UseServiceProviderFactory(new ContainerOfTheApiDocument());
        return builder;
    }

    private sealed class ContainerOfTheApiDocument : IServiceProviderFactory<IServiceCollection>
    {
        public IServiceCollection CreateBuilder(IServiceCollection services)
        {
            foreach (var service in services.Where(IsLeftOut).ToList())
                services.Remove(service);
            return services;
        }

        public IServiceProvider CreateServiceProvider(IServiceCollection containerBuilder) =>
            containerBuilder.BuildServiceProvider();

        private static bool IsLeftOut(ServiceDescriptor service) =>
            !service.IsKeyedService
            && (service.ServiceType == typeof(IStartupValidator)
                || (service.ServiceType == typeof(IHostedService) && service.ImplementationType?.Name != WebHostService)
                || (service.ServiceType == typeof(IStartupFilter) && BuiltAtStartServiceCollectionExtensions.IsBuildAtStart(service.ImplementationType)));
    }
}
