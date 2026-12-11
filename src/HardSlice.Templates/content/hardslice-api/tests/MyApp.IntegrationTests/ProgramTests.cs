using System.Net;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Shared.Messaging;
using MyApp.Shared.Persistence;

namespace MyApp.IntegrationTests;

// The application as Program.cs composes it, modules included. AppFactory validates every service registration when the host
// starts, as Development does.
public sealed class ProgramTests(PostgresDatabase database)
{
    // The contracts by which a module registers the handlers and validators of its slices, reactions included, and the conditions
    // of its recurring commands.
    private static readonly Type[] RegisteredContracts =
        [typeof(IRequestHandler<,>), typeof(IValidator<>), typeof(IDomainEventHandler<>), typeof(IRecurringCommandCondition<>)];

    // An unknown path answers 404 without credentials, a FallbackPolicy included, which lets a request without endpoint through
    // (docs/rules/HS015.md).
    [Fact]
    public async Task Starts_and_answers_HTTP_requests_on_its_migrated_database()
    {
        await using var app = new AppFactory(database);

        var response = await app.CreateClient().GetAsync($"/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Database.CanConnectAsync(TestContext.Current.CancellationToken)).ShouldBeTrue();
        (await db.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken)).ShouldBeEmpty();
    }

    // A slice its module forgot to register compiles, but its endpoint fails at the first request, and a forgotten reaction or
    // condition never runs: every handler, validator and condition declared in the application must be resolved from the
    // container, by its contract.
    [Fact]
    public async Task Resolves_every_handler_and_validator_of_the_application_by_its_contract()
    {
        await using var app = new AppFactory(database);
        await using var scope = app.Services.CreateAsyncScope();

        var unregistered = typeof(Program).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(contract => contract.IsGenericType && RegisteredContracts.Contains(contract.GetGenericTypeDefinition()))
                .Select(contract => (Type: type, Contract: contract)))
            .Where(registration => !scope.ServiceProvider.GetServices(registration.Contract)
                .Any(service => service?.GetType() == registration.Type))
            .Select(registration => $"'{registration.Type.Name}' as '{Describe(registration.Contract)}'")
            .ToArray();

        unregistered.ShouldBeEmpty(
            "These types are not registered: add each to the Add<Module>Module method of its module, by its contract, "
            + "such as .AddScoped<IRequestHandler<TRequest, TResponse>, THandler>(), .AddScoped<IValidator<TRequest>, TValidator>(), "
            + ".AddScoped<IDomainEventHandler<TEvent>, THandler>() or .AddScoped<IRecurringCommandCondition<TCommand>, TCondition>().");
    }

    // An effect slice its module forgot to register writes no outbox message: its effect never happens. Every after-commit handler
    // declared in the application must be registered for its event by AddAfterCommitHandler, under its stable name.
    [Fact]
    public async Task Registers_every_after_commit_handler_of_the_application_for_its_event()
    {
        await using var app = new AppFactory(database);
        var registrations = app.Services.GetServices<AfterCommitRegistration>().ToArray();

        var unregistered = typeof(Program).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IAfterCommitHandler<>))
                .Select(contract => (Type: type, Event: contract.GetGenericArguments()[0])))
            .Where(handler => !registrations.Any(registration => registration.HandlerType == handler.Type && registration.EventType == handler.Event))
            .Select(handler => $"'{handler.Type.Name}' of '{handler.Event.Name}'")
            .ToArray();

        unregistered.ShouldBeEmpty(
            "These after-commit handlers are not registered: add each to the Add<Module>Module method of its module, "
            + "with .AddAfterCommitHandler<TEvent, THandler>(\"<module>.<effect>\"), its stable name.");
    }

    private static string Describe(Type type) =>
        type.IsGenericType
            ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(Describe))}>"
            : type.Name;
}
