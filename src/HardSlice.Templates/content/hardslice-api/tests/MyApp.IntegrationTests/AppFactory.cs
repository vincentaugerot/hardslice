using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MyApp.Shared.Http;
using MyApp.Shared.Messaging;
using MyApp.Shared.Persistence;

namespace MyApp.IntegrationTests;

// One running instance of the application on the test database. Several factories on the same database act as several instances.
// It runs in its own environment, IntegrationTests: the user secrets of the developer, which only Development loads, never reach a
// test. It keeps what Development changes for the tests: every service registration is validated when the host starts, and a request
// that cannot be read is thrown to the exception handlers. No hosted service that the application registers starts, those of its
// packages included, unless the test keeps it with KeepHostedService, and each one it removes is logged before the host starts.
// ASP.NET Core registers its own after them: they always run, as does the publisher of the health checks that AddHealthChecks registers
// in Shared/Http, which publishes nothing until the application registers an IHealthCheckPublisher.
// An endpoint that requires an authorization policy is called with app.CreateAuthorizedClient(policy), from AuthorizedClients.
// The test of data that the application refuses when it starts reads why with app.StartFailure<TException>().
// The limit of requests by address of Shared/Http is lifted, so that no test meets a 429 it did not ask for, unless the test keeps it
// with KeepRateLimits(). A request of the test server has no remote address: app.CreateClientFrom(address) gives one to every request
// of its client, as the connection of a client or of a proxy would.
// The test of the 409 of two commands that change the same aggregate holds the first one before its commit with
// app.HoldBeforeCommit<TCommand>(), lets the second one commit, then releases the first, which saves nothing and throws
// ConflictException, answered with 409.
// The outbox publishes nothing by itself, OutboxPublisher being a hosted service: await app.PublishOutboxAsync() runs one pass of its
// publication in the flow of the test, by the same code, and returns the messages published, those to attempt again and those that
// failed for good. It publishes only the messages that the commands of this instance, and of the instances derived from it with
// WithWebHostBuilder, wrote: a test on the shared database never triggers the effect of another. The test of an after-commit
// handler replaces the port of its effect with a fake that records its calls, sends the command, checks that nothing went out
// before the publication, publishes, then checks the effect.
// A store outside the database that the application registers in Shared/Persistence, such as a file or object store, gets a copy of
// its own for each instance, given in ConfigureWebHost, such as a temporary folder by builder.UseSetting and deleted with the
// factory: no test writes to the store of the developer, nor reads what another instance wrote.
public sealed class AppFactory : WebApplicationFactory<Program>
{
    public const string TestEnvironment = "IntegrationTests";

    private readonly string _connectionString;

    // An instance on the database that the tests share.
    public AppFactory(PostgresDatabase database) => _connectionString = database.ConnectionString;

    // An instance on a database of one test alone, from database.CreateIsolatedAsync(), as the tests of a job over every row that
    // matches a rule start it. It behaves as one on the shared database.
    public AppFactory(IsolatedDatabase database) => _connectionString = database.ConnectionString;

    // The client of each authorization policy of the application, by the name of the policy, filled once here: it makes a client of
    // this instance satisfy the policy, such as one that sends the test key that ConfigureWebHost gives the application with
    // builder.UseSetting, as in [AdminKey.Policy] = client => client.DefaultRequestHeaders.Add(AdminKey.Header, AdminApiKey).
    internal static readonly Dictionary<string, Action<HttpClient>> AuthorizedClients = new(StringComparer.OrdinalIgnoreCase)
    {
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

    // Keeps the limit of requests by address of the configuration in this instance, and in those derived from it with
    // WithWebHostBuilder: for the tests of the limit, which may lower it with builder.UseSetting, such as RateLimiting:PermitLimit.
    // Call it before the first request and the first use of Services.
    public AppFactory KeepRateLimits()
    {
        _keptRateLimits = true;
        return this;
    }

    private readonly CommitHolds _commitHolds = new();

    private readonly OutboxMessagesOfTheInstance _outboxMessages = new();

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

        return _commitHolds.Add(typeof(TCommand));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(TestEnvironment);
        builder.UseDefaultServiceProvider(options => options.ValidateScopes = options.ValidateOnBuild = true);
        builder.UseSetting($"ConnectionStrings:{PersistenceServiceCollectionExtensions.ConnectionStringName}", _connectionString);
        builder.ConfigureTestServices(services =>
        {
            services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
            RemoveHostedServicesOfTheApplication(services);
            if (!_keptRateLimits)
                services.PostConfigure<RateLimitingOptions>(options => options.PermitLimit = int.MaxValue);
            services.AddSingleton<IStartupFilter, RemoteAddressStartupFilter>();
            // Registered after the behaviors of the application, so inside TransactionBehavior: between the handler and the commit.
            services.AddSingleton(_commitHolds);
            services.AddScoped(typeof(IPipelineBehavior<,>), typeof(HoldBeforeCommitBehavior<,>));
            // The ids of the outbox messages that this instance writes, which PublishOutboxAsync publishes.
            services.AddSingleton(_outboxMessages);
            services.AddSingleton<IOutboxMonitor>(_outboxMessages);
        });
    }

    public override async ValueTask DisposeAsync()
    {
        _commitHolds.ReleaseAll();
        await base.DisposeAsync();
    }

    // As WebApplicationFactory builds and starts the host, then a line for each hosted service of the application that it did not
    // start: a test that waits for its work, or for the check of a setting it makes at start, reads why in the logs it captures.
    // The host starts on the thread of Program, which disposes it when its start fails: Start comes first, so that nothing reads
    // its services after that.
    protected override IHost CreateHost(IHostBuilder builder)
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

    private static string Describe(Type type) =>
        type.IsGenericType
            ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(Describe))}>"
            : type.Name;

    // The header by which a client of CreateClientFrom names the remote address of its requests, which the test server leaves empty.
    internal const string RemoteAddressHeader = "X-AppFactory-Remote-Address";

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

    private sealed class CommitHolds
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

    private sealed class HoldBeforeCommitBehavior<TCommand, TResponse>(CommitHolds holds) : IPipelineBehavior<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<TResponse> Handle(TCommand command, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            var response = await next();
            if (holds.Take(typeof(TCommand)) is { } hold)
                await hold.HoldAsync(cancellationToken);
            return response;
        }
    }
}

// The outbox messages written by the commands of an AppFactory and of the instances derived from it.
internal sealed class OutboxMessagesOfTheInstance : IOutboxMonitor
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
        var ids = app.Services.GetRequiredService<OutboxMessagesOfTheInstance>().Ids;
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
    public static HttpClient CreateAuthorizedClient(this WebApplicationFactory<Program> app, string policy)
    {
        if (!AppFactory.AuthorizedClients.TryGetValue(policy, out var authorize))
            throw new InvalidOperationException(
                $"AppFactory has no client for the authorization policy '{policy}'. Add one to AuthorizedClients, in AppFactory.cs of the "
                + "integration tests: an entry named after the policy that makes a client satisfy it, such as one that sends the test key "
                + "that ConfigureWebHost gives the application with builder.UseSetting.");

        var client = app.CreateClient();
        authorize(client);
        return client;
    }
}

public static class AppFactoryRemoteAddresses
{
    // A client of the application <app>, an AppFactory or an instance derived from it with WithWebHostBuilder, whose every request
    // comes from the remote address <remoteAddress>: a client, or a proxy that writes the address of its client in X-Forwarded-For,
    // for the tests of what reads the address of a request, such as the limit of requests by address.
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
