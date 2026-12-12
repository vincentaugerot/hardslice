using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using MyApp.IntegrationTests.Shared.Messaging;
using MyApp.Shared.Messaging;
using MyApp.Shared.Persistence;

namespace MyApp.IntegrationTests;

// The hosts that AppFactory lends to the factories that change nothing of the application, on hosts of these tests alone.
public sealed class AppFactoryTests(PostgresDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Lends_a_host_to_one_factory_at_a_time_and_lends_it_again_once_the_factory_is_disposed()
    {
        await using var hosts = new AppFactoryHosts();
        IServiceProvider lent;

        await using (var first = new AppFactory(database, hosts))
        {
            lent = first.Services;
            await using var beside = new AppFactory(database, hosts);
            beside.Services.ShouldNotBeSameAs(lent);
        }

        await using var next = new AppFactory(database, hosts);
        next.Services.ShouldBeSameAs(lent);
        hosts.Count.ShouldBe(2);
    }

    // Without the after-commit handlers of the application, so that the OutboxPublisher kept reads nothing of the shared database.
    [Fact]
    public async Task Starts_a_host_of_its_own_for_a_factory_that_changes_it_and_for_each_instance_derived_from_a_factory()
    {
        await using var hosts = new AppFactoryHosts(builder => builder.ConfigureTestServices(services => services.RemoveAll<AfterCommitRegistration>()));
        IServiceProvider lent;
        await using (var first = new AppFactory(database, hosts))
            lent = first.Services;

        await using (var app = new AppFactory(database, hosts).KeepRateLimits())
            app.Services.ShouldNotBeSameAs(lent);
        await using (var app = new AppFactory(database, hosts).KeepHostedService<OutboxPublisher>())
            app.Services.ShouldNotBeSameAs(lent);
        await using (var app = new AppFactory(database, hosts))
        {
            using var derived = app.WithWebHostBuilder(_ => { });
            derived.Services.ShouldNotBeSameAs(lent);
            app.Services.ShouldNotBeSameAs(lent, "A factory used after an instance derived from it never borrows a host.");
        }

        await using (var app = new AppFactory(database, hosts))
        {
            app.Services.ShouldBeSameAs(lent);
            using var derived = app.WithWebHostBuilder(_ => { });
            derived.Services.ShouldNotBeSameAs(lent);
        }

        hosts.Count.ShouldBe(1);
    }

    // PB-169: an OutboxPublisher on the shared database reserves the due messages of every test, ten at once for the length of a lease,
    // and the tests that wrote them no longer publish them. It starts on a database of its own, or without an after-commit handler.
    [Fact]
    public async Task Refuses_to_keep_the_publisher_of_the_outbox_on_the_shared_database_once_an_after_commit_handler_is_registered()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        await using var shared = new AppFactory(database).KeepHostedService<OutboxPublisher>();
        await using var alone = new AppFactory(isolated).KeepHostedService<OutboxPublisher>();

        shared.WithWebHostBuilder(AddHandler).StartFailure<InvalidOperationException>().Message.ShouldBe(
            "KeepHostedService<OutboxPublisher>: the application has after-commit handlers, and its publisher would reserve the outbox messages that the other "
            + "tests wrote on the shared database. Start it on a database of its own, with new AppFactory(isolated) and database.CreateIsolatedAsync(), or "
            + "publish the messages of this instance alone with app.PublishOutboxAsync().");
        alone.WithWebHostBuilder(AddHandler).Services.GetServices<IHostedService>().OfType<OutboxPublisher>().ShouldHaveSingleItem()
            .ExecuteTask!.IsCompleted.ShouldBeFalse();

        void AddHandler(IWebHostBuilder builder) => builder.ConfigureTestServices(services => services
            .AddSingleton(new OutboxScript(database.ConnectionString))
            .AddAfterCommitHandler<OutboxProbeTouched, OtherOutboxHandler>(OtherOutboxHandler.Name));
    }

    // The test of what the application does in another environment alone, such as a module mapped in Development alone, runs in it on
    // a host of its own: the settings of the test come before those of appsettings.Development.json, which points to the database of
    // the developer, and the user secrets of the developer never load.
    [Fact]
    public async Task Runs_in_the_environment_it_is_given_on_a_host_of_its_own_with_the_settings_of_the_test_and_no_user_secret()
    {
        await using var hosts = new AppFactoryHosts();
        IServiceProvider lent;
        await using (var first = new AppFactory(database, hosts))
            lent = first.Services;

        await using var app = new AppFactory(database, hosts).InEnvironment(Environments.Development);
        using var derived = app.WithWebHostBuilder(builder => builder.UseSetting("Probe:Setting", "of the test"));

        app.Services.ShouldNotBeSameAs(lent);
        foreach (var services in new[] { app.Services, derived.Services })
        {
            services.GetRequiredService<IHostEnvironment>().IsDevelopment().ShouldBeTrue();
            var configuration = (IConfigurationRoot)services.GetRequiredService<IConfiguration>();
            configuration.GetConnectionString(PersistenceServiceCollectionExtensions.ConnectionStringName).ShouldBe(database.ConnectionString);
            var files = configuration.Providers.OfType<JsonConfigurationProvider>().Select(file => file.Source.Path).ToList();
            files.ShouldContain("appsettings.Development.json");
            files.ShouldNotContain("secrets.json", "The user secrets of the developer reached a test.");
        }

        derived.Services.GetRequiredService<IConfiguration>()["Probe:Setting"].ShouldBe("of the test");
        hosts.Count.ShouldBe(1);
    }

    // A host lent for the whole run watches no configuration file: each watcher would hold an inotify instance of the user on Linux,
    // whose limit the other processes of the machine share.
    [Fact]
    public async Task Watches_no_configuration_file_of_its_hosts()
    {
        await using var app = new AppFactory(database);
        using var derived = app.WithWebHostBuilder(_ => { });

        foreach (var services in new[] { app.Services, derived.Services })
        {
            var files = ((IConfigurationRoot)services.GetRequiredService<IConfiguration>()).Providers.OfType<FileConfigurationProvider>().ToList();
            files.ShouldNotBeEmpty();
            files.ShouldAllBe(file => !file.Source.ReloadOnChange);
        }
    }

    // Factories in parallel, each on a host that another one used before it: each publishes only the outbox messages that its own
    // requests and commands wrote, and holds only the commands that it asked to hold. Each one leaves behind a message it never
    // publishes, a hold it never uses and a request held before its commit, released when it is disposed and finished on a host
    // that another factory already borrowed.
    [Fact]
    public async Task Publishes_and_holds_only_what_its_own_factory_wrote_or_asked_on_hosts_lent_in_turn()
    {
        const int Workers = 4;
        await OutboxProbeTable.CreateAsync(database.ConnectionString, Token);
        var script = new OutboxScript(database.ConnectionString);
        await using var hosts = new AppFactoryHosts(builder => builder.ConfigureTestServices(services => services
            .ConfigureDbContext<AppDbContext>(options => options.ReplaceService<IModelCustomizer, OutboxProbeModelCustomizer>())
            .AddSingleton(script)
            .AddScoped<IRequestHandler<TouchOutboxProbe, bool>, TouchOutboxProbeHandler>()
            .AddAfterCommitHandler<OutboxProbeTouched, OtherOutboxHandler>(OtherOutboxHandler.Name)
            .AddSingleton<IStartupFilter, TouchProbeEndpoint>()));
        var stragglers = new ConcurrentBag<Task<HttpResponseMessage>>();

        await Parallel.ForEachAsync(Enumerable.Range(0, Workers * 4), new ParallelOptions { MaxDegreeOfParallelism = Workers, CancellationToken = Token },
            async (_, cancellationToken) =>
            {
                var probe = Guid.NewGuid();
                await using var app = new AppFactory(database, hosts);
                var client = app.CreateClient();

                (await client.PostAsync($"{TouchProbeEndpoint.Route}/{probe}?create=true", null, cancellationToken)).EnsureSuccessStatusCode();
                using (var hold = app.HoldBeforeCommit<TouchOutboxProbe>())
                {
                    var held = SendInScopeAsync(app.Services, new TouchOutboxProbe(probe, Create: false));
                    await hold.WaitUntilHeldAsync(cancellationToken);

                    var published = (await app.PublishOutboxAsync(cancellationToken)).Published.ShouldHaveSingleItem();

                    script.Calls.Single(call => call.Delivery.Key == published.Id).ProbeId.ShouldBe(probe);
                    hold.Release();
                    await held;
                }

                using var straggling = app.HoldBeforeCommit<TouchOutboxProbe>();
                stragglers.Add(client.PostAsync($"{TouchProbeEndpoint.Route}/{probe}", null, cancellationToken));
                await straggling.WaitUntilHeldAsync(cancellationToken);
                using var unused = app.HoldBeforeCommit<TouchOutboxProbe>();
            });

        foreach (var straggler in stragglers)
            (await straggler).EnsureSuccessStatusCode();
        hosts.Count.ShouldBeLessThanOrEqualTo(Workers);
    }

    private static async Task SendInScopeAsync(IServiceProvider services, ICommand<bool> command)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, Token);
    }

    // POST /tests/touch-probe/{id}, ?create=true to create the probe: sends TouchOutboxProbe in the request, as an endpoint would.
    private sealed class TouchProbeEndpoint : IStartupFilter
    {
        public const string Route = "/tests/touch-probe";

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                if (!context.Request.Path.StartsWithSegments(Route, out var rest))
                {
                    await nextMiddleware(context);
                    return;
                }

                var command = new TouchOutboxProbe(Guid.Parse(rest.Value!.TrimStart('/')), Create: context.Request.Query.ContainsKey("create"));
                await context.RequestServices.GetRequiredService<IMediator>().Send(command, context.RequestAborted);
                context.Response.StatusCode = StatusCodes.Status204NoContent;
            });
            next(app);
        };
    }
}
