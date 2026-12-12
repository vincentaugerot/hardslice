using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MyApp.Shared.Behaviors;
using MyApp.Shared.Http;
using MyApp.Shared.Messaging;
using MyApp.Shared.Persistence;

namespace MyApp.IntegrationTests;

// One running instance of the application on the test database. Several factories on the same database act as several instances.
// A factory on the shared database that changes nothing of the application, new AppFactory(database) used as is, runs on a host
// that PostgresDatabase lends it: built and started once, then lent to one factory at a time, from its first request or use of
// Services until it is disposed, so that a test does not pay for the start of the application. A host serves its tests one after
// another as the application serves its clients: a test reads only the rows it created, and changes a service of the application,
// such as with a fake, in an instance derived with WithWebHostBuilder. A factory that changes its host, with KeepHostedService,
// KeepRateLimits, or WithWebHostBuilder before its own first use, and a factory on an isolated database, start a host of their own,
// disposed with them, as does each instance derived with WithWebHostBuilder. ConfigureWebHost configures a host that may serve
// other factories after this one: what it gives the host belongs to the host, such as the store below, never to this instance alone.
// It runs in its own environment, IntegrationTests: the user secrets of the developer, which only Development loads, never reach a
// test. The test of what the application does in another environment alone, such as the endpoints of a module that hardslice-module
// --environment Development maps there alone, runs in it with new AppFactory(database).InEnvironment("Development"), on a host of its
// own: the settings of AppFactory and of the test come before those of appsettings.Development.json, and the user secrets never load.
// It keeps what Development changes for the tests: every service registration is validated when the host starts, and a request
// that cannot be read is thrown to the exception handlers. No hosted service that the application registers starts, those of its
// packages included, unless the test keeps it with KeepHostedService, and each one it removes is logged before the host starts.
// ASP.NET Core registers its own after them: they always run, as does the publisher of the health checks that AddHealthChecks registers
// in Shared/Http, which publishes nothing until the application registers an IHealthCheckPublisher.
// An endpoint that requires an authorization policy is called with the client of await app.CreateAuthorizedClientAsync(policy), from
// AuthorizedClients, which may sign a member in and open their session.
// The test of data that the application refuses when it starts reads why with app.StartFailure<TException>().
// The limit of requests of the API of Shared/Http is lifted, so that no test meets a 429 it did not ask for, unless the test keeps it
// with KeepRateLimits(). A request of the test server has no remote address: app.CreateClientFrom(address) gives one to every request
// of its client, as the connection of a client or of a proxy would.
// The test of the 409 of two commands that change the same aggregate holds the first one before its commit with
// app.HoldBeforeCommit<TCommand>(), lets the second one commit, then releases the first, which saves nothing and throws
// ConflictException, answered with 409. The test of a command that takes a transaction lock, such as one that counts several
// aggregates under a lock on a constant, holds the first one the same way, sends the second without awaiting it, then awaits
// app.WaitUntilAdvisoryLockAwaitedAsync(key) until PostgreSQL shows the second waiting on that lock, before it releases the first.
// With several commands behind the first one, its parameter waiting, such as waiting: 2, waits until they all are.
// The outbox publishes nothing by itself, OutboxPublisher being a hosted service: await app.PublishOutboxAsync() runs one pass of its
// publication in the flow of the test, by the same code, and returns the messages published, those to attempt again and those that
// failed for good. It publishes only the messages that the commands of this instance, and of the instances derived from it with
// WithWebHostBuilder, wrote: a test on the shared database never triggers the effect of another. The test of an after-commit
// handler replaces the port of its effect with a fake that records its calls, sends the command, checks that nothing went out
// before the publication, publishes, then checks the effect. OutboxPublisher itself reserves the messages of every test of its
// database: a test that keeps it, with KeepHostedService<OutboxPublisher>(), starts it on an isolated database, and AppFactory
// refuses to start it on the shared one once the application has an after-commit handler.
// A store outside the database that the application registers in Shared/Persistence, such as a file or object store, gets a copy of
// its own for each host, given in ConfigureWebHost, such as a temporary folder created there, given by builder.UseSetting and
// deleted when the host stops, by a service registered in ConfigureTestServices: no test writes to the store of the developer, and
// each test writes and reads under names of its own, as in the database.
// What the application makes slow on purpose in production, for its security, such as the hash of a password or the derivation of a
// key, is set lower in the environment IntegrationTests, in ConfigureWebHost, such as the iterations of PasswordHasherOptions by
// builder.ConfigureTestServices: never in the code of the application.
public sealed class AppFactory : WebApplicationFactory<Program>
{
    public const string TestEnvironment = "IntegrationTests";

    // No host of the tests reloads its configuration files when they change: the watcher of each one would hold an inotify instance
    // of the user on Linux for as long as the host lives, the whole run for a lent host, against a limit of 128 by default that every
    // process of the user shares. WebApplication.CreateBuilder reads it from the environment, before the settings of ConfigureWebHost.
    static AppFactory() => Environment.SetEnvironmentVariable("DOTNET_hostBuilder__reloadConfigOnChange", "false");

    private readonly string _connectionString;

    // The hosts that this instance may borrow: those of the shared database, none on an isolated one.
    private readonly AppFactoryHosts? _hosts;

    // The host borrowed from _hosts, given back when this instance is disposed.
    private IHost? _borrowedHost;

    private bool _givenBack;

    // An instance on the database that the tests share.
    public AppFactory(PostgresDatabase database)
        : this(database, database.Hosts)
    {
    }

    // An instance that borrows its host from <hosts>, for the tests of the hosts that AppFactory lends.
    internal AppFactory(PostgresDatabase database, AppFactoryHosts hosts)
    {
        _connectionString = database.ConnectionString;
        _hosts = hosts;
    }

    // An instance on a database of one test alone, from database.CreateIsolatedAsync(), as the tests of a job over every row that
    // matches a rule start it. It behaves as one on the shared database.
    public AppFactory(IsolatedDatabase database) => _connectionString = database.ConnectionString;

    // The client of each authorization policy of the application, by the name of the policy, filled once here: it creates a client of
    // the instance it receives, an AppFactory or an instance derived from it with WithWebHostBuilder, that satisfies the policy. One
    // that sends the test key that ConfigureWebHost gives the application with builder.UseSetting, as in
    // [AdminKey.Policy] = AuthorizedBy(client => client.DefaultRequestHeaders.Add(AdminKey.Header, AdminApiKey)). One that opens a
    // session, as in [Policies.Admin] = async app => { ... }: it stores a member with the role that the policy asks in the database
    // of the instance, under an e-mail of its own, and signs them in with a client of app.CreateClient(), which keeps its cookies,
    // with the BaseAddress https://localhost for a Secure cookie. When the application asks an antiforgery token with each write, it
    // reads the token of the session and sends it in a default header of the client.
    internal static readonly Dictionary<string, Func<WebApplicationFactory<Program>, Task<HttpClient>>> AuthorizedClients =
        new(StringComparer.OrdinalIgnoreCase)
        {
        };

    // The entry of AuthorizedClients of a client that <authorize> makes satisfy its policy, such as by a header.
    internal static Func<WebApplicationFactory<Program>, Task<HttpClient>> AuthorizedBy(Action<HttpClient> authorize) =>
        app =>
        {
            var client = app.CreateClient();
            authorize(client);
            return Task.FromResult(client);
        };

    private readonly HashSet<Type> _keptHostedServices = [];

    // Starts THostedService, a hosted service that the application registers, in this instance only: for the tests of that service.
    // Call it before the first request and the first use of Services.
    public AppFactory KeepHostedService<THostedService>() where THostedService : IHostedService
    {
        _keptHostedServices.Add(typeof(THostedService));
        return this;
    }

    private bool _keptRateLimits;

    private string _environment = TestEnvironment;

    // Runs this instance, and those derived from it with WithWebHostBuilder, in the environment <environment>, such as Development, for
    // the tests of what the application does there alone, such as the endpoints of a module that hardslice-module --environment maps
    // in it alone, <Module>Module.Environment. The application reads appsettings.<environment>.json, under the settings that AppFactory
    // and the test give with builder.UseSetting, which keep their value, and never the user secrets of the developer. The instance
    // starts a host of its own. Call it before the first request and the first use of Services.
    public AppFactory InEnvironment(string environment)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(environment);
        _environment = environment;
        return this;
    }

    // Keeps the limit of requests of the API of the configuration in this instance, and in those derived from it with
    // WithWebHostBuilder: for the tests of the limit, which may lower it with builder.UseSetting, such as RateLimiting:PermitLimit.
    // Call it before the first request and the first use of Services.
    public AppFactory KeepRateLimits()
    {
        _keptRateLimits = true;
        return this;
    }

    // What this instance asked and wrote: the commands it holds and its outbox messages, on its host, borrowed or its own, and on
    // the hosts of the instances derived from it.
    private readonly AppFactoryInstance _instance = new();

    // Holds the next command TCommand that this instance runs, or an instance derived from it with WithWebHostBuilder: once its
    // handler has returned, before TransactionBehavior publishes its domain events, saves and commits, until the test calls
    // Release() on the hold it returns. await hold.WaitUntilHeldAsync() waits until the command is there, still uncommitted: a
    // second command that changes the same aggregate then loads what the first one loaded, commits, and the first one, released,
    // saves nothing and throws ConflictException. An aggregate that a command leaves unchanged writes nothing and meets no token:
    // the second command must change it too. Commands of another type, and those of TCommand after the first, are never held.
    // It can be called at any time. Disposing of the hold or of this instance releases it.
    public CommitHold HoldBeforeCommit<TCommand>() where TCommand : notnull
    {
        if (!typeof(TCommand).GetInterfaces().Any(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ICommand<>)))
            throw new InvalidOperationException(
                $"HoldBeforeCommit: {Describe(typeof(TCommand))} is no ICommand<TResponse>. Only a command runs in a transaction that commits.");

        return _instance.CommitHolds.Add(typeof(TCommand));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        // The user secrets of the developer, which Development loads, never reach a test.
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            foreach (var secrets in configuration.Sources.OfType<JsonConfigurationSource>().Where(source => source.Path == UserSecretsFile).ToList())
                configuration.Sources.Remove(secrets);
        });
        builder.UseDefaultServiceProvider(options => options.ValidateScopes = options.ValidateOnBuild = true);
        builder.UseSetting($"ConnectionStrings:{PersistenceServiceCollectionExtensions.ConnectionStringName}", _connectionString);
        builder.ConfigureTestServices(services =>
        {
            services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
            RemoveHostedServicesOfTheApplication(services);
            if (_hosts is not null && _keptHostedServices.Contains(typeof(OutboxPublisher)))
                services.AddHostedService<NoOutboxPublisherOnTheSharedDatabase>();
            if (!_keptRateLimits)
                services.PostConfigure<RateLimitingOptions>(options => options.PermitLimit = options.UserPermitLimit = int.MaxValue);
            services.AddSingleton<IStartupFilter, RemoteAddressStartupFilter>();
            // The instance that the host serves, this one until the host is lent to another: the commands it holds and the ids of
            // the outbox messages it writes, which PublishOutboxAsync publishes.
            services.AddSingleton(new ServedInstance(_instance));
            services.AddSingleton<IOutboxMonitor>(provider => provider.GetRequiredService<ServedInstance>());
            services.AddSingleton<IStartupFilter, InstanceOfTheRequestStartupFilter>();
            // Inside TransactionBehavior, registered after the behaviors of the application at that stage: between the handler and the
            // commit.
            services.AddPipelineBehavior(typeof(HoldBeforeCommitBehavior<,>), PipelineStage.InTransaction);
        });
        _hosts?.Configure?.Invoke(builder);
    }

    // Each client names its instance, so that a request of a client of this instance, still running once its borrowed host is lent
    // to another, holds nothing and writes no message of the other.
    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add(InstanceHeader, _instance.Id.ToString());
    }

    public override async ValueTask DisposeAsync()
    {
        _instance.CommitHolds.ReleaseAll();
        if (_borrowedHost is null)
        {
            await base.DisposeAsync();
            return;
        }

        // The host goes back to its hosts, which dispose of it: WebApplicationFactory would dispose of it with this instance.
        if (_givenBack)
            return;
        _givenBack = true;
        foreach (var derived in Factories)
            await derived.DisposeAsync();
        _borrowedHost.Services.GetRequiredService<ServedInstance>().Current = null;
        _hosts!.GiveBack(_borrowedHost);
        GC.SuppressFinalize(this);
    }

    // The host of this instance, borrowed from its hosts when it changes nothing of the application, or the host of an instance
    // derived from it, which WebApplicationFactory asks here too: Factories lists them, so a host asked once one exists, or once
    // this instance has its own, may be theirs and is never borrowed.
    protected override IHost CreateHost(IHostBuilder builder)
    {
        if (_hosts is null || _borrowedHost is not null || Factories.Count > 0 || _keptHostedServices.Count > 0 || _keptRateLimits
            || _environment != TestEnvironment)
            return StartHost(builder);

        _borrowedHost = _hosts.Lend(() => StartHost(builder));
        _borrowedHost.Services.GetRequiredService<ServedInstance>().Current = _instance;
        return _borrowedHost;
    }

    // As WebApplicationFactory builds and starts the host, then a line for each hosted service of the application that it did not
    // start: a test that waits for its work, or for the check of a setting it makes at start, reads why in the logs it captures.
    // The host starts on the thread of Program, which disposes it when its start fails: Start comes first, so that nothing reads
    // its services after that.
    private static IHost StartHost(IHostBuilder builder)
    {
        var host = builder.Build();
        host.Start();
        var logger = host.Services.GetRequiredService<ILogger<AppFactory>>();
        foreach (var service in host.Services.GetRequiredService<RemovedHostedServices>().Types)
        {
            var name = Describe(service);
            logger.LogInformation(
                "AppFactory removed the hosted service {HostedService} of the application: a test that needs it calls KeepHostedService<{KeptService}>() on its AppFactory",
                name,
                name);
        }

        return host;
    }

    private void RemoveHostedServicesOfTheApplication(IServiceCollection services)
    {
        var hostedServices = services
            .Where(service => service.ServiceType == typeof(IHostedService) && !service.IsKeyedService)
            .Select(service => (Descriptor: service, Type: ImplementationOf(service)))
            .Where(service => service.Type.FullName != HealthCheckPublisherHostedService)
            .ToList();

        var unknown = _keptHostedServices.Except(hostedServices.Select(service => service.Type)).Select(Describe).ToList();
        if (unknown.Count > 0)
            throw new InvalidOperationException(
                $"KeepHostedService: the application registers no hosted service {string.Join(", ", unknown)}. Register it with AddHostedService, "
                + "or with AddRecurringCommand<TCommand, TResponse> for a RecurringCommandService.");

        var removed = hostedServices.Where(service => !_keptHostedServices.Contains(service.Type)).ToList();
        foreach (var service in removed)
            services.Remove(service.Descriptor);
        services.AddSingleton(new RemovedHostedServices([.. removed.Select(service => service.Type).Where(type => type.FullName != AspNetCoreHostedService)]));
    }

    // Stops the start of an instance that keeps OutboxPublisher on the shared database, unless it has no after-commit handler: the
    // publisher then reads nothing. It would reserve the messages that the other tests wrote, and these tests would not publish them.
    // StartingAsync runs before the start of any hosted service, once the handlers of every derived instance are registered.
    private sealed class NoOutboxPublisherOnTheSharedDatabase(AfterCommitHandlers handlers) : IHostedLifecycleService
    {
        public Task StartingAsync(CancellationToken cancellationToken) =>
            handlers.IsEmpty
                ? Task.CompletedTask
                : throw new InvalidOperationException(
                    "KeepHostedService<OutboxPublisher>: the application has after-commit handlers, and its publisher would reserve the outbox messages that "
                    + "the other tests wrote on the shared database. Start it on a database of its own, with new AppFactory(isolated) and "
                    + "database.CreateIsolatedAsync(), or publish the messages of this instance alone with app.PublishOutboxAsync().");

        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static string Describe(Type type) =>
        type.IsGenericType
            ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(Describe))}>"
            : type.Name;

    // The header by which a client of CreateClientFrom names the remote address of its requests, which the test server leaves empty.
    internal const string RemoteAddressHeader = "X-AppFactory-Remote-Address";

    // The header by which each client names the instance that created it.
    private const string InstanceHeader = "X-AppFactory-Instance";

    // First in the pipeline: the instance of the client that sends the request, the header removed, for the commands and the
    // outbox messages of the request.
    private sealed class InstanceOfTheRequestStartupFilter(ServedInstance served) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                if (context.Request.Headers.Remove(InstanceHeader, out var instance))
                    served.SetInstanceOfTheRequest(Guid.Parse(instance.ToString()));
                return nextMiddleware(context);
            });
            next(app);
        };
    }

    // First in the pipeline, before the forwarded headers and the rate limiter: the remote address that the header names, as the
    // connection would give it, the header removed.
    private sealed class RemoteAddressStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                if (context.Request.Headers.Remove(RemoteAddressHeader, out var address))
                    context.Connection.RemoteIpAddress = IPAddress.Parse(address.ToString());
                return nextMiddleware(context);
            });
            next(app);
        };
    }

    // The file of the user secrets, which AddUserSecrets reads in Development.
    private const string UserSecretsFile = "secrets.json";

    // ASP.NET Core registers this hosted service of its own once more after the test services: the server always runs, so its
    // removal is not logged.
    private const string AspNetCoreHostedService = "Microsoft.AspNetCore.Hosting.GenericWebHostService";

    // The publisher of the health checks, internal to ASP.NET Core, which a test could not keep by its type: it always runs, without a
    // line, and publishes only to the IHealthCheckPublisher of the application.
    private const string HealthCheckPublisherHostedService = "Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckPublisherHostedService";

    private sealed record RemovedHostedServices(IReadOnlyList<Type> Types);

    // A hosted service registered with a factory is known by the type its factory returns.
    private static Type ImplementationOf(ServiceDescriptor service) =>
        service.ImplementationType ?? service.ImplementationInstance?.GetType() ?? service.ImplementationFactory!.Method.ReturnType;

    // A command held before its commit by HoldBeforeCommit<TCommand>().
    public sealed class CommitHold : IDisposable
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

        private readonly TaskCompletionSource _held = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal CommitHold(Type command) => Command = command;

        internal Type Command { get; }

        // Waits until the command is held, for 30 seconds at most.
        public async Task WaitUntilHeldAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await _held.Task.WaitAsync(Timeout, cancellationToken);
            }
            catch (TimeoutException)
            {
                throw new TimeoutException(
                    $"HoldBeforeCommit: no command {Describe(Command)} reached its commit within {Timeout.TotalSeconds} s. Send it after "
                    + "HoldBeforeCommit, to this AppFactory or an instance derived from it, and check that its validation and its handler passed.");
            }
        }

        // Lets the command save and commit.
        public void Release() => _released.TrySetResult();

        public void Dispose() => Release();

        internal async Task HoldAsync(CancellationToken cancellationToken)
        {
            _held.TrySetResult();
            await _released.Task.WaitAsync(cancellationToken);
        }
    }

    internal sealed class CommitHolds
    {
        private readonly List<CommitHold> _waiting = [];
        private readonly List<CommitHold> _all = [];

        public CommitHold Add(Type command)
        {
            var hold = new CommitHold(command);
            lock (_waiting)
            {
                _waiting.Add(hold);
                _all.Add(hold);
            }

            return hold;
        }

        // The first hold of that command that holds none yet.
        public CommitHold? Take(Type command)
        {
            lock (_waiting)
            {
                var hold = _waiting.FirstOrDefault(hold => hold.Command == command);
                if (hold is not null)
                    _waiting.Remove(hold);
                return hold;
            }
        }

        public void ReleaseAll()
        {
            lock (_waiting)
            {
                foreach (var hold in _all)
                    hold.Release();
            }
        }
    }

    private sealed class HoldBeforeCommitBehavior<TCommand, TResponse>(ServedInstance served) : IPipelineBehavior<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<TResponse> Handle(TCommand command, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            var response = await next();
            if (served.Instance?.CommitHolds.Take(typeof(TCommand)) is { } hold)
                await hold.HoldAsync(cancellationToken);
            return response;
        }
    }
}

// What an AppFactory and the instances derived from it asked and wrote.
internal sealed class AppFactoryInstance
{
    public Guid Id { get; } = Guid.NewGuid();

    public AppFactory.CommitHolds CommitHolds { get; } = new();

    public OutboxMessagesOfTheInstance OutboxMessages { get; } = new();
}

// The instance that a host serves: the AppFactory that started it or borrowed it last, or none between two loans. A request names
// the instance of its client, the code of a test runs for the instance whose host it uses.
internal sealed class ServedInstance(AppFactoryInstance instance) : IOutboxMonitor
{
    // The instance of the client of the request in progress: null outside a request, none when its client is of another instance.
    private static readonly AsyncLocal<RequestInstance?> OfTheRequest = new();

    private volatile AppFactoryInstance? _current = instance;

    public AppFactoryInstance? Current
    {
        get => _current;
        set => _current = value;
    }

    public AppFactoryInstance? Instance => OfTheRequest.Value is { } request ? request.Instance : Current;

    // Called first in the pipeline, in the flow of the request.
    public void SetInstanceOfTheRequest(Guid id)
    {
        var current = Current;
        OfTheRequest.Value = new RequestInstance(current?.Id == id ? current : null);
    }

    public void Written(IReadOnlyList<Guid> ids) => Instance?.OutboxMessages.Written(ids);

    private sealed record RequestInstance(AppFactoryInstance? Instance);
}

// The hosts of the application that AppFactory lends to the factories that change nothing of it, one factory at a time, each
// started once with the configuration <Configure> when none is free: those of the shared database, which PostgresDatabase holds and
// disposes of at the end of the run.
public sealed class AppFactoryHosts : IAsyncDisposable
{
    private readonly Stack<IHost> _free = new();
    private readonly List<IHost> _all = [];
    private bool _disposed;

    // Hosts of the configuration <configure>, given to each host after that of AppFactory, for the tests of the loans.
    internal AppFactoryHosts(Action<IWebHostBuilder>? configure = null) => Configure = configure;

    internal Action<IWebHostBuilder>? Configure { get; }

    // The hosts started so far.
    internal int Count
    {
        get
        {
            lock (_free)
                return _all.Count;
        }
    }

    internal IHost Lend(Func<IHost> start)
    {
        lock (_free)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_free.TryPop(out var free))
                return free;
        }

        var host = start();
        lock (_free)
            _all.Add(host);
        return host;
    }

    internal void GiveBack(IHost host)
    {
        lock (_free)
        {
            if (!_disposed)
                _free.Push(host);
        }
    }

    public async ValueTask DisposeAsync()
    {
        IHost[] hosts;
        lock (_free)
        {
            _disposed = true;
            hosts = [.. _all];
            _free.Clear();
        }

        foreach (var host in hosts)
        {
            await host.StopAsync();
            host.Dispose();
        }
    }
}

// The outbox messages written by the commands of an AppFactory and of the instances derived from it.
internal sealed class OutboxMessagesOfTheInstance
{
    private readonly HashSet<Guid> _ids = [];

    public void Written(IReadOnlyList<Guid> ids)
    {
        lock (_ids)
            _ids.UnionWith(ids);
    }

    public Guid[] Ids
    {
        get
        {
            lock (_ids)
                return [.. _ids];
        }
    }
}

public static class AppFactoryOutbox
{
    // Publishes the outbox messages due now that the commands of the application <app>, an AppFactory or an instance derived from
    // it with WithWebHostBuilder, wrote, by the code of OutboxPublisher: reservation, after-commit handlers, then the mark of each
    // message with the changes of its handler. Due now by the TimeProvider of the application: a message attempted again waits for
    // its delay, which a test on a FakeTimeProvider reaches by advancing it. Returns what became of each message.
    public static async Task<OutboxPublication> PublishOutboxAsync(this WebApplicationFactory<Program> app, CancellationToken cancellationToken = default)
    {
        var ids = app.Services.GetRequiredService<ServedInstance>().Instance?.OutboxMessages.Ids ?? [];
        var outcomes = await app.Services.GetRequiredService<OutboxProcessor>().PublishDueAsync(ids, cancellationToken);
        return new OutboxPublication(
            Of(OutboxOutcomeKind.Published),
            Of(OutboxOutcomeKind.Retried),
            Of(OutboxOutcomeKind.Failed),
            Of(OutboxOutcomeKind.TakenOver));

        IReadOnlyList<PublishedMessage> Of(OutboxOutcomeKind kind) =>
            [.. outcomes.Where(outcome => outcome.Kind == kind)
                .Select(outcome => new PublishedMessage(outcome.Id, outcome.EventName, outcome.HandlerName, outcome.Attempt, outcome.Exception))];
    }
}

public static class AppFactoryAdvisoryLocks
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(20);

    // Waits until a connection to the database of the application <app>, an AppFactory or an instance derived from it, waits for the
    // transaction lock that pg_advisory_xact_lock(<key>) takes, such as a second command sent while the test holds the first one
    // before its commit with HoldBeforeCommit: the test then releases the first one, knowing that the second reads after it. A lock
    // taken on two keys, pg_advisory_xact_lock(<class>, <value>), is awaited by its class with
    // WaitUntilAdvisoryLockOfClassAwaitedAsync. Returns once at least <waiting> connections wait, such as waiting: 2 for two commands
    // sent behind the first one. Polls pg_locks, for 30 seconds at most.
    public static Task WaitUntilAdvisoryLockAwaitedAsync(
        this WebApplicationFactory<Program> app, long key, CancellationToken cancellationToken = default, int waiting = 1) =>
        WaitAsync(app, $"pg_advisory_xact_lock({key})", waiting, (db, token) => db.Database
            .SqlQuery<int>($"""
                SELECT count(*)::int AS "Value" FROM pg_locks
                WHERE locktype = 'advisory' AND NOT granted AND objsubid = 1
                  AND database = (SELECT oid FROM pg_database WHERE datname = current_database())
                  AND classid::bigint = {(key >> 32) & 0xFFFFFFFF} AND objid::bigint = {key & 0xFFFFFFFF}
                """)
            .SingleAsync(token), cancellationToken);

    // Waits until a connection to the database of <app>, or at least <waiting> of them, waits for a transaction lock of
    // pg_advisory_xact_lock(<lockClass>, <value>), whatever its value, such as the lock that a creation takes on the hash of its
    // unique value.
    public static Task WaitUntilAdvisoryLockOfClassAwaitedAsync(
        this WebApplicationFactory<Program> app, int lockClass, CancellationToken cancellationToken = default, int waiting = 1) =>
        WaitAsync(app, $"pg_advisory_xact_lock({lockClass}, <value>)", waiting, (db, token) => db.Database
            .SqlQuery<int>($"""
                SELECT count(*)::int AS "Value" FROM pg_locks
                WHERE locktype = 'advisory' AND NOT granted AND objsubid = 2
                  AND database = (SELECT oid FROM pg_database WHERE datname = current_database())
                  AND classid::bigint = {lockClass & 0xFFFFFFFFL}
                """)
            .SingleAsync(token), cancellationToken);

    private static async Task WaitAsync(
        WebApplicationFactory<Program> app,
        string lockTaken,
        int waiting,
        Func<AppDbContext, CancellationToken, Task<int>> countWaitingAsync,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(waiting);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(Timeout);
        // The most seen too: a connection that waits as long as this wait meets the timeout of its own command, and the last count
        // misses it.
        var (seen, most) = (0, 0);
        try
        {
            while ((seen = await countWaitingAsync(db, deadline.Token)) < waiting)
            {
                most = Math.Max(most, seen);
                await Task.Delay(Poll, deadline.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"WaitUntilAdvisoryLockAwaitedAsync: expected at least {waiting} connection(s) waiting for {lockTaken} within {Timeout.TotalSeconds} s, "
                + $"last saw {seen} and at most {most}. Send each command behind the first one without awaiting it, while the first one holds the lock, and check that "
                + "its handler takes that lock before its read.");
        }
    }
}

// What a pass of AppFactory.PublishOutboxAsync did with the messages of its instance: published, failed and attempted again after
// their delay, failed for good, or taken over by another instance once their lease ended.
public sealed record OutboxPublication(
    IReadOnlyList<PublishedMessage> Published,
    IReadOnlyList<PublishedMessage> Retried,
    IReadOnlyList<PublishedMessage> Failed,
    IReadOnlyList<PublishedMessage> TakenOver);

// A message of the outbox, by its id, the key of its delivery, the stable names of its event and its handler, its attempt, and the
// exception of a failed one.
public sealed record PublishedMessage(Guid Id, string EventName, string HandlerName, int Attempt, Exception? Exception);

public static class AppFactoryClients
{
    // A client of the application that satisfies the authorization policy <policy>, from AppFactory.AuthorizedClients, for the tests
    // of an endpoint that requires it: on an AppFactory, or on an instance derived from it with WithWebHostBuilder. A request without
    // authentication goes through CreateClient(), as the test of its 401 does.
    public static Task<HttpClient> CreateAuthorizedClientAsync(this WebApplicationFactory<Program> app, string policy)
    {
        if (!AppFactory.AuthorizedClients.TryGetValue(policy, out var create))
            throw new InvalidOperationException(
                $"AppFactory has no client for the authorization policy '{policy}'. Add one to AuthorizedClients, in AppFactory.cs of the "
                + "integration tests: an entry named after the policy that creates a client that satisfies it, such as one that sends the "
                + "test key that ConfigureWebHost gives the application with builder.UseSetting, or one that signs a member in.");

        return create(app);
    }
}

public static class AppFactoryRemoteAddresses
{
    // A client of the application <app>, an AppFactory or an instance derived from it with WithWebHostBuilder, whose every request
    // comes from the remote address <remoteAddress>: a client, or a proxy that writes the address of its client in X-Forwarded-For,
    // for the tests of what reads the address of a request, such as the limit of requests of the API.
    public static HttpClient CreateClientFrom(this WebApplicationFactory<Program> app, IPAddress remoteAddress)
    {
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add(AppFactory.RemoteAddressHeader, remoteAddress.ToString());
        return client;
    }
}

public static class AppFactoryStartFailures
{
    // The exception TException that stops the start of the application <app>, an AppFactory or an instance derived from it with
    // WithWebHostBuilder, such as the exception of the factory of a service registered with AddSingletonBuiltAtStart, with its
    // message: for the test of data that the application refuses when it starts. It starts an instance derived from <app>, whose
    // start must fail, and reads the exception in the logs of its host, written before Program disposes of the host on its own
    // thread, while WebApplicationFactory throws either that exception or ObjectDisposedException. It throws when the application
    // starts, or when its start fails with no exception TException.
    public static TException StartFailure<TException>(this WebApplicationFactory<Program> app) where TException : Exception
    {
        var logs = new ErrorLogs();
        using var instance = app.WithWebHostBuilder(builder => builder.ConfigureLogging(logging => logging.AddProvider(logs)));
        try
        {
            _ = instance.Services;
        }
        catch (Exception thrown)
        {
            var failures = logs.Exceptions.Append(thrown).SelectMany(WithInnerExceptions).ToList();
            return failures.OfType<TException>().FirstOrDefault()
                ?? throw new InvalidOperationException(
                    $"StartFailure: the start of the application failed with no {typeof(TException).Name}, but with "
                    + string.Join("; ", failures.Select(failure => $"{failure.GetType().Name}: {failure.Message}").Distinct())
                    + ".",
                    thrown);
        }

        throw new InvalidOperationException(
            $"StartFailure: the application started, without {typeof(TException).Name}. Make its start fail in the test, such as with "
            + "WithWebHostBuilder and ConfigureTestServices, which give a store data that the factory of a service registered with "
            + "AddSingletonBuiltAtStart refuses.");
    }

    private static IEnumerable<Exception> WithInnerExceptions(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
            yield return current;
    }

    // The exceptions that the application logs as errors.
    private sealed class ErrorLogs : ILoggerProvider
    {
        public ConcurrentQueue<Exception> Exceptions { get; } = new();

        public ILogger CreateLogger(string categoryName) => new Logger(Exceptions);

        public void Dispose()
        {
        }

        private sealed class Logger(ConcurrentQueue<Exception> exceptions) : ILogger
        {
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (logLevel >= LogLevel.Error && exception is not null)
                    exceptions.Enqueue(exception);
            }

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        }
    }
}
