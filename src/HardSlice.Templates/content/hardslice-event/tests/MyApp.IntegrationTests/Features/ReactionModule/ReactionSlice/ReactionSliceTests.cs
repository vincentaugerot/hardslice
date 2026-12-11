#if (AfterCommit)
#if (!PortIsNone)
using System.Collections.Concurrent;
using Microsoft.AspNetCore.TestHost;
#endif
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain.ModuleName.Events;
using MyApp.Features.ReactionModule.ReactionSlice;
using MyApp.Shared.Messaging;

namespace MyApp.IntegrationTests.Features.ReactionModule.ReactionSlice;

#if (PortIsNone)
// The outbox calls ReactionSliceHandler with the EventName that an aggregate raised during a command, once that command has
// committed: AppFactory publishes nothing by itself, and app.PublishOutboxAsync() runs one pass of the publication in the test.
// The effect is idempotent by nature, and the test goes through its real service, such as a store that AppFactory gives each host
// in a folder of its own: nothing before the publication, the effect after it, and nothing more at a second pass.
public sealed class ReactionSliceTests(PostgresDatabase database)
{
    [Fact]
    public async Task Produces_the_effect_of_EventName_once_its_command_has_committed()
    {
        await using var app = new AppFactory(database);
        var client = app.CreateClient();

        await SendTheCommandThatRaisesEventNameAsync(client);

        (await HasTheEffectHappenedAsync(app)).ShouldBeFalse("ReactionSliceHandler produced its effect before the publication of the outbox.");
        var published = (await app.PublishOutboxAsync(TestContext.Current.CancellationToken)).Published
            .ShouldHaveSingleItem("The command wrote no outbox message for ReactionSliceHandler, or the publication failed.");
        published.HandlerName.ShouldBe("HandlerStableName");
        (await HasTheEffectHappenedAsync(app)).ShouldBeTrue("The publication of the outbox did not produce the effect of ReactionSliceHandler.");
        (await app.PublishOutboxAsync(TestContext.Current.CancellationToken)).Published.ShouldBeEmpty();
        (await HasTheEffectHappenedAsync(app)).ShouldBeTrue("A second pass of the outbox changed the effect of ReactionSliceHandler.");
    }
#else
// The outbox calls ReactionSliceHandler with the EventName that an aggregate raised during a command, once that command has
// committed: AppFactory publishes nothing by itself, and app.PublishOutboxAsync() runs one pass of the publication in the test.
// The port of the effect is replaced with a fake that records each call: the effect never reaches the outside during a test.
public sealed class ReactionSliceTests(PostgresDatabase database)
{
    [Fact]
    public async Task Produces_the_effect_of_EventName_once_its_command_has_committed()
    {
        var effects = new RecordedEffects();
        await using var app = new AppFactory(database).WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            ReplaceThePortOfTheEffect(services, effects)));
        var client = app.CreateClient();

        await SendTheCommandThatRaisesEventNameAsync(client);

        effects.Calls.ShouldBeEmpty("ReactionSliceHandler produced its effect before the publication of the outbox.");
        var published = (await app.PublishOutboxAsync(TestContext.Current.CancellationToken)).Published
            .ShouldHaveSingleItem("The command wrote no outbox message for ReactionSliceHandler, or the publication failed.");
        published.HandlerName.ShouldBe("HandlerStableName");
        var effect = effects.Calls.ShouldHaveSingleItem();
        effect.Key.ShouldBe(published.Id, "ReactionSliceHandler does not pass delivery.Key to the port as its idempotency key.");
        (await app.PublishOutboxAsync(TestContext.Current.CancellationToken)).Published.ShouldBeEmpty();
        effects.Calls.Count.ShouldBe(1, "A second pass of the outbox produced the effect again.");

        Assert.Fail("TODO(hardslice): assert what the effect carries, effect.Content, such as the address and the subject of the "
            + "e-mail, and what ReactionSliceHandler recorded in an aggregate of the module, read with database.CreateDbContext().");
    }
#endif

    // The outbox keeps EventName as JSON from the commit of its command to its publication, across a deployment: every value of
    // the fact reads back as it was written, under the stable names of the event and of its handler.
    [Fact]
    public async Task Reads_EventName_back_from_its_outbox_message()
    {
        await using var app = new AppFactory(database);
        var registration = app.Services.GetServices<AfterCommitRegistration>().SingleOrDefault(registration => registration.HandlerType == typeof(ReactionSliceHandler));
        registration.ShouldNotBeNull("ReactionModuleModule does not register ReactionSliceHandler with AddAfterCommitHandler<EventName, ReactionSliceHandler>.");
        registration.EventType.ShouldBe(typeof(EventName));
#if (ReactionOnly)
        registration.StableNameOfEvent.ShouldNotBeNull("EventName has no stable name: declare [DomainStableNameAttribute(\"EventStableName\")] on it.");
        var domainEvent = BuildEventName();
#else
        registration.StableNameOfEvent.ShouldBe("EventStableName");
        var domainEvent = new EventName(Guid.NewGuid());
#endif
        registration.HandlerName.ShouldBe("HandlerStableName");

        registration.Read(registration.Write(domainEvent)).ShouldBe(domainEvent);
    }

#if (PortIsNone)
    // Whether the effect of ReactionSliceHandler for the EventName of the command is there, read through its real service, such as
    // the objects of a store, gone once it deletes them.
    private static Task<bool> HasTheEffectHappenedAsync(AppFactory app) =>
        throw new NotImplementedException("TODO(hardslice): read through the real service of the effect whether it happened for the "
            + "EventName that the command raised, such as whether the objects of a store are still there, with app.Services.");
#else
    // Replaces the port that ReactionSliceHandler receives with a fake that records each call in effects, with the key it is given.
    private static void ReplaceThePortOfTheEffect(IServiceCollection services, RecordedEffects effects) =>
        throw new NotImplementedException("TODO(hardslice): replace the port of the effect with a fake that records each call, such as "
            + "services.RemoveAll<IEmailSender>() then services.AddSingleton<IEmailSender>(new FakeEmailSender(effects)), "
            + "where FakeEmailSender, a class of this file, calls effects.Record(idempotencyKey, the message it would send).");
#endif

    // Sends through the API the command whose aggregate raises EventName, and checks its success.
    private static Task SendTheCommandThatRaisesEventNameAsync(HttpClient client) =>
        throw new NotImplementedException("TODO(hardslice): send the command whose aggregate raises EventName through its endpoint, "
            + "such as await client.PostAsJsonAsync(...), and check that it succeeds.");
#if (ReactionOnly)

    // The EventName that an aggregate raises, with the values of the fact that ReactionSliceHandler reads.
    private static EventName BuildEventName() =>
        throw new NotImplementedException("TODO(hardslice): build the EventName that the aggregate raises, with the values of the fact.");
#endif
#if (!PortIsNone)

    // The calls of the fake port: the idempotency key it received, and what it would have sent.
    private sealed class RecordedEffects
    {
        public ConcurrentQueue<(Guid Key, object Content)> Calls { get; } = new();

        public void Record(Guid key, object content) => Calls.Enqueue((key, content));
    }
#endif
}
#else
using Microsoft.Extensions.DependencyInjection;
using MyApp.Domain.ModuleName.Events;
using MyApp.Features.ReactionModule.ReactionSlice;
using MyApp.Shared.Messaging;
using MyApp.Shared.Persistence;

namespace MyApp.IntegrationTests.Features.ReactionModule.ReactionSlice;

// The pipeline calls ReactionSliceHandler with the EventName that an aggregate raised during a command, then saves the command.
// This test does the same with an event it builds. Once an aggregate raises EventName, also send the command that raises it
// through its endpoint: the reaction then runs inside its transaction.
public sealed class ReactionSliceTests(PostgresDatabase database)
{
    [Fact]
    public async Task Reacts_to_EventName()
    {
        await using var app = new AppFactory(database);
        await using var scope = app.Services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetServices<IDomainEventHandler<EventName>>().OfType<ReactionSliceHandler>().SingleOrDefault();
        handler.ShouldNotBeNull("ReactionModuleModule does not register ReactionSliceHandler as IDomainEventHandler<EventName>.");
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
#if (ReactionOnly)
        var domainEvent = BuildEventName();
#else
        var domainEvent = new EventName(Guid.NewGuid());
#endif

        await handler.Handle(domainEvent, TestContext.Current.CancellationToken);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.Fail("TODO(hardslice): assert what ReactionSliceHandler changed for domainEvent, such as the state stored in PostgreSQL, read with database.CreateDbContext().");
    }
#if (ReactionOnly)

    // The EventName that an aggregate raises, with the values of the fact that ReactionSliceHandler reads.
    private static EventName BuildEventName() =>
        throw new NotImplementedException("TODO(hardslice): build the EventName that the aggregate raises, with the values of the fact, "
            + "such as the identifier of an aggregate that the test stored first.");
#endif
}
#endif
