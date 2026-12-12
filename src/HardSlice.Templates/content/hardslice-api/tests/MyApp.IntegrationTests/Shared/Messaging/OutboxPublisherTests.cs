using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using MyApp.Domain;
using MyApp.Shared.Messaging;
using MyApp.Shared.Persistence;
using Npgsql;
using System.Data.Common;

namespace MyApp.IntegrationTests.Shared.Messaging;

// The outbox, on the handlers of OutboxProbes that only these tests register: the messages written in the transaction of the
// command, then published after its commit by app.PublishOutboxAsync(), the code of OutboxPublisher.
public sealed class OutboxPublisherTests(PostgresDatabase database)
{
    // The instruction of docs/deploying.md that requeues a message failed for good.
    internal const string RequeueSql =
        "UPDATE outbox_messages SET failed_at = NULL, attempts = 0, next_attempt_at = written_at, last_error = NULL WHERE id = '<id of the message>';";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Writes_a_message_per_handler_in_the_transaction_and_publishes_it_after_the_commit_only()
    {
        var id = Guid.NewGuid();
        await using var test = await AppAsync(services => services
            .AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name)
            .AddAfterCommitHandler<OutboxProbeTouched, OtherOutboxHandler>(OtherOutboxHandler.Name));
        var app = test.App;
        var script = test.Script;

        await SendAsync(app, new TouchOutboxProbe(id));

        script.Calls.ShouldBeEmpty();
        var written = await MessagesOfAsync(id);
        written.Select(message => message.HandlerName).Order().ShouldBe([OtherOutboxHandler.Name, RecordingOutboxHandler.Name]);
        written.ShouldAllBe(message => message.EventName == "tests.outbox-probe-touched" && message.PublishedAt == null);

        var publication = await app.PublishOutboxAsync(Token);

        publication.Published.Select(message => message.Id).Order().ShouldBe(written.Select(message => message.Id).Order());
        script.Calls.Select(call => call.Handler).Order().ShouldBe([OtherOutboxHandler.Name, RecordingOutboxHandler.Name]);
        var recorded = script.Calls.Single(call => call.Handler == RecordingOutboxHandler.Name);
        recorded.ProbeCommitted.ShouldBeTrue();
        recorded.Delivery.ShouldBe(new OutboxDelivery(written.Single(message => message.HandlerName == RecordingOutboxHandler.Name).Id, 1, false));
        (await app.PublishOutboxAsync(Token)).Published.ShouldBeEmpty();
        script.Calls.Count.ShouldBe(2);
    }

    // The mark of the publication clears the payload, which may carry a secret, such as the token that an e-mail sends.
    [Fact]
    public async Task Commits_the_changes_of_the_handler_with_the_mark_of_the_message_and_clears_its_payload()
    {
        var id = Guid.NewGuid();
        await using var test = await AppAsync(services => services.AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name));
        var app = test.App;
        await SendAsync(app, new TouchOutboxProbe(id));
        (await MessagesOfAsync(id)).ShouldHaveSingleItem().Payload!.ShouldContain(OutboxProbe.Secret);

        var published = (await app.PublishOutboxAsync(Token)).Published.ShouldHaveSingleItem();

        (await NoteOfAsync(id)).ShouldStartWith("sent 1 by ");
        var message = await MessageAsync(published.Id);
        message.PublishedAt.ShouldNotBeNull();
        message.Payload.ShouldBeNull();
        message.Attempts.ShouldBe(0);
    }

    [Fact]
    public async Task Commits_neither_the_changes_nor_the_mark_of_a_handler_that_throws_and_counts_its_attempt()
    {
        var id = Guid.NewGuid();
        var logs = new RecordedLogs();
        await using var test = await AppAsync(services => services.AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name), logs);
        var app = test.App;
        var script = test.Script;
        script.FailingCalls = 1;
        await SendAsync(app, new TouchOutboxProbe(id));

        var retried = (await app.PublishOutboxAsync(Token)).Retried.ShouldHaveSingleItem();

        (await NoteOfAsync(id)).ShouldBe("touched 1");
        var message = await MessageAsync(retried.Id);
        message.PublishedAt.ShouldBeNull();
        message.FailedAt.ShouldBeNull();
        message.Attempts.ShouldBe(1);
        message.Payload!.ShouldContain(OutboxProbe.Secret);
        message.LastError.ShouldBe($"System.InvalidOperationException: The external service refused the message {retried.Id}.");
        var warning = logs.Lines.Single(line => line.Level == LogLevel.Warning && line.Category == typeof(OutboxProcessor).FullName);
        warning.Message.ShouldContain($"on the outbox message {retried.Id} at attempt 1 of 10");
        logs.Lines.ShouldNotContain(line => line.Level >= LogLevel.Error);
    }

    [Fact]
    public async Task Writes_no_message_for_a_command_that_fails_after_raising_the_event()
    {
        var id = Guid.NewGuid();
        await using var test = await AppAsync(services => services
            .AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name)
            .AddScoped<IDomainEventHandler<OutboxProbeTouched>, FailingOutboxProbeReaction>());
        var app = test.App;
        var script = test.Script;
        script.FailCommands = true;

        await Should.ThrowAsync<DomainException>(() => SendAsync(app, new TouchOutboxProbe(id)));

        (await MessagesOfAsync(id)).ShouldBeEmpty();
        (await app.PublishOutboxAsync(Token)).Published.ShouldBeEmpty();
        script.Calls.ShouldBeEmpty();
    }

    // The first command, held before its commit, has written nothing yet: nothing is published. Released after a concurrent command
    // committed, it fails with a conflict and writes no message: the second command alone wrote one.
    [Fact]
    public async Task Publishes_nothing_of_a_command_held_before_its_commit_which_then_fails_with_a_conflict_without_a_message()
    {
        var id = Guid.NewGuid();
        await using var test = await AppAsync(services => services.AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name));
        var app = test.App;
        var script = test.Script;
        await SendAsync(app, new TouchOutboxProbe(id, Events: 0));
        using var hold = test.Factory.HoldBeforeCommit<TouchOutboxProbe>();

        var first = SendAsync(app, new TouchOutboxProbe(id, Create: false));
        await hold.WaitUntilHeldAsync(Token);
        (await app.PublishOutboxAsync(Token)).Published.ShouldBeEmpty();
        await SendAsync(app, new TouchOutboxProbe(id, Create: false));
        hold.Release();

        await Should.ThrowAsync<ConflictException>(() => first);
        (await MessagesOfAsync(id)).ShouldHaveSingleItem();
        (await app.PublishOutboxAsync(Token)).Published.ShouldHaveSingleItem();
        script.Calls.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Attempts_a_failed_message_again_after_its_doubled_delay_then_fails_it_for_good_after_the_last_attempt()
    {
        var id = Guid.NewGuid();
        var clock = new FakeTimeProvider(TestInstants.Start);
        var logs = new RecordedLogs();
        await using var test = await AppAsync(services => services.AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name),
            logs, clock, builder => builder.UseSetting("Outbox:MaxAttempts", "3"));
        var app = test.App;
        var script = test.Script;
        script.FailingCalls = int.MaxValue;
        await SendAsync(app, new TouchOutboxProbe(id));

        (await app.PublishOutboxAsync(Token)).Retried.ShouldHaveSingleItem().Attempt.ShouldBe(1);
        clock.Advance(TimeSpan.FromSeconds(9));
        (await app.PublishOutboxAsync(Token)).ShouldPublishNothing();
        clock.Advance(TimeSpan.FromSeconds(1));
        (await app.PublishOutboxAsync(Token)).Retried.ShouldHaveSingleItem().Attempt.ShouldBe(2);
        clock.Advance(TimeSpan.FromSeconds(19));
        (await app.PublishOutboxAsync(Token)).ShouldPublishNothing();
        clock.Advance(TimeSpan.FromSeconds(1));
        var failed = (await app.PublishOutboxAsync(Token)).Failed.ShouldHaveSingleItem();
        clock.Advance(TimeSpan.FromDays(1));
        (await app.PublishOutboxAsync(Token)).ShouldPublishNothing();

        failed.Attempt.ShouldBe(3);
        script.Calls.Select(call => call.Delivery).ShouldBe([new OutboxDelivery(failed.Id, 1, false), new OutboxDelivery(failed.Id, 2, false), new OutboxDelivery(failed.Id, 3, true)]);
        var onFailed = script.Failures.ShouldHaveSingleItem();
        onFailed.Delivery.ShouldBe(new OutboxDelivery(failed.Id, 3, true));
        onFailed.Exception.Message.ShouldBe($"The external service refused the message {failed.Id}.");
        (await NoteOfAsync(id)).ShouldBe("failed");
        var message = await MessageAsync(failed.Id);
        message.FailedAt.ShouldBe(TestInstants.Start.AddSeconds(30));
        message.Attempts.ShouldBe(3);
        message.Payload!.ShouldContain(OutboxProbe.Secret);
        var error = logs.Lines.Where(line => line.Level >= LogLevel.Error).ShouldHaveSingleItem();
        error.Message.ShouldBe(
            $"The after-commit handler {RecordingOutboxHandler.Name} of tests.outbox-probe-touched failed for good on the outbox message {failed.Id} after 3 attempts: "
            + "it is no longer attempted until it is requeued, as docs/deploying.md says");
        error.Exception.ShouldBeOfType<InvalidOperationException>();
        logs.Lines.Count(line => line.Level == LogLevel.Warning && line.Category == typeof(OutboxProcessor).FullName).ShouldBe(2);
        logs.Lines.ShouldNotContain(line => line.Message.Contains(OutboxProbe.Secret));
    }

    // OnFailedAsync that throws in turn: the message is failed for good all the same, without the changes of OnFailedAsync, and both
    // exceptions are logged.
    [Fact]
    public async Task Marks_the_message_failed_without_the_changes_of_OnFailedAsync_when_it_throws_too()
    {
        var id = Guid.NewGuid();
        var logs = new RecordedLogs();
        await using var test = await AppAsync(services => services.AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name),
            logs, configure: builder => builder.UseSetting("Outbox:MaxAttempts", "1"));
        var app = test.App;
        var script = test.Script;
        script.FailingCalls = int.MaxValue;
        script.FailOnFailed = true;
        await SendAsync(app, new TouchOutboxProbe(id));

        var failed = (await app.PublishOutboxAsync(Token)).Failed.ShouldHaveSingleItem();

        script.Failures.ShouldHaveSingleItem();
        (await NoteOfAsync(id)).ShouldBe("touched 1");
        (await MessageAsync(failed.Id)).FailedAt.ShouldNotBeNull();
        logs.Lines.Where(line => line.Level >= LogLevel.Error).Select(line => line.Exception?.Message)
            .ShouldBe([$"The external service refused the message {failed.Id}.", "OnFailedAsync failed too."]);
    }

    // The instruction of docs/deploying.md puts a message failed for good back in the queue: its payload, kept, reads again.
    [Fact]
    public async Task Publishes_a_failed_message_once_requeued_by_the_instruction_of_the_deployment_sheet()
    {
        var id = Guid.NewGuid();
        await using var test = await AppAsync(services => services.AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name),
            configure: builder => builder.UseSetting("Outbox:MaxAttempts", "1"));
        var app = test.App;
        var script = test.Script;
        script.FailingCalls = 1;
        await SendAsync(app, new TouchOutboxProbe(id));
        var failed = (await app.PublishOutboxAsync(Token)).Failed.ShouldHaveSingleItem();

        await ExecuteAsync(RequeueSql.Replace("<id of the message>", failed.Id.ToString(), StringComparison.Ordinal));
        var published = (await app.PublishOutboxAsync(Token)).Published.ShouldHaveSingleItem();

        published.Id.ShouldBe(failed.Id);
        published.Attempt.ShouldBe(1);
        (await NoteOfAsync(id)).ShouldStartWith("sent 1 by ");
        (await MessageAsync(failed.Id)).Payload.ShouldBeNull();
    }

    // The first instance holds the message in its handler past the end of its lease: the second one reserves it and publishes it,
    // and the first one, once its handler returns, commits nothing.
    [Fact]
    public async Task Commits_nothing_of_an_instance_whose_lease_ended_and_another_instance_took_the_message_over()
    {
        var id = Guid.NewGuid();
        var clock = new FakeTimeProvider(TestInstants.Start);
        await using var test = await AppAsync(services => services.AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name),
            clock: clock);
        var first = test.App;
        var script = test.Script;
        var second = first.WithWebHostBuilder(_ => { });
        await SendAsync(first, new TouchOutboxProbe(id));
        script.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var held = first.PublishOutboxAsync(Token);
        await script.FirstCallStarted.Task.WaitAsync(Token);
        clock.Advance(TimeSpan.FromMinutes(5));
        var publishedBySecond = (await second.PublishOutboxAsync(Token)).Published.ShouldHaveSingleItem();
        var noteOfSecond = await NoteOfAsync(id);
        script.Gate.SetResult();
        var takenOver = (await held).TakenOver.ShouldHaveSingleItem();

        takenOver.Id.ShouldBe(publishedBySecond.Id);
        (await NoteOfAsync(id)).ShouldBe(noteOfSecond);
        (await MessageAsync(publishedBySecond.Id)).PublishedAt.ShouldBe(TestInstants.Start.AddMinutes(5));
    }

    // One message per probe: the handler writes its probe, and two instances that handled two messages of the same probe at once
    // would meet its concurrency token, one of them attempted again after its delay. A failure says what became of each message.
    [Fact]
    public async Task Publishes_each_message_once_when_two_instances_publish_at_the_same_time()
    {
        var ids = Enumerable.Range(0, 24).Select(_ => Guid.NewGuid()).ToList();
        await using var test = await AppAsync(services => services.AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name));
        var app = test.App;
        var script = test.Script;
        foreach (var id in ids)
            await SendAsync(app, new TouchOutboxProbe(id));
        var first = app.WithWebHostBuilder(_ => { });
        var second = app.WithWebHostBuilder(_ => { });
        _ = (first.Services, second.Services);

        var publications = await Task.WhenAll(first.PublishOutboxAsync(Token), second.PublishOutboxAsync(Token));

        var published = publications.SelectMany(publication => publication.Published).Select(message => message.Id).ToList();
        var fates = await FatesAsync(app, publications);
        publications.SelectMany(publication => publication.Retried).ShouldBeEmpty(fates);
        published.Count.ShouldBe(24, fates);
        published.Distinct().Count().ShouldBe(24, fates);
        script.Calls.Select(call => call.Delivery.Key).Distinct().Count().ShouldBe(24, fates);
        script.Calls.Count.ShouldBe(24, fates);
    }

    // PB-169: a publisher that is none of the two instances reserves messages of the test and stops without publishing them. Their
    // fate names its lease, and tells them from a message that no instance reserved, not due yet on a clock set back.
    [Fact]
    public async Task Says_what_became_of_each_message_that_the_instances_of_a_test_did_not_publish()
    {
        var clock = new FakeTimeProvider(TestInstants.Start);
        await using var test = await AppAsync(services => services.AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name),
            clock: clock);
        var app = test.App;
        foreach (var _ in Enumerable.Range(0, 2))
            await SendAsync(app, new TouchOutboxProbe(Guid.NewGuid()));
        var ids = app.Services.GetRequiredService<ServedInstance>().Instance!.OutboxMessages.Ids;
        clock.Advance(TimeSpan.FromSeconds(1));
        await SendAsync(app, new TouchOutboxProbe(Guid.NewGuid()));
        var late = app.Services.GetRequiredService<ServedInstance>().Instance!.OutboxMessages.Ids.Except(ids).ShouldHaveSingleItem();
        clock.AdjustTime(TestInstants.Start);
        var lease = Guid.NewGuid();
        await using (var scope = app.Services.CreateAsyncScope())
        {
            (await scope.ServiceProvider.GetRequiredService<OutboxClaims>()
                .ClaimAsync(lease, TestInstants.Start, TestInstants.Start.AddMinutes(5), 1, [ids[0]], Token)).ShouldHaveSingleItem();
        }

        var publication = await app.PublishOutboxAsync(Token);

        publication.Published.ShouldHaveSingleItem().Id.ShouldBe(ids[1]);
        var fates = await FatesAsync(app, publication);
        fates.ShouldContain($"{ids[0]}: reserved by another publisher, under the lease {lease} until {TestInstants.Start.AddMinutes(5):O}");
        fates.ShouldContain($"{ids[1]}: Published at attempt 1 by the instance 1");
        fates.ShouldContain($"{late}: never reserved, due at {TestInstants.Start.AddSeconds(1):O}");
    }

    // A cycle that fails after it raised the event writes nothing: its retry, committed, writes the only message, published after it.
    // RecurringCommandCycles keeps a recurring command that the application registers: this one, registered by the test, runs with a
    // monitor of its own. PB-161: the journal of the cycles hears each end once its transaction has rolled back or committed.
    [Fact]
    public async Task Publishes_the_message_of_a_recurring_command_after_its_cycle_once_for_a_cycle_retried_and_journals_each_cycle_after_its_transaction()
    {
        var clock = new FakeTimeProvider(TestInstants.Start);
        var monitor = new OutboxCycleMonitor();
        await using var test = await AppAsync(services => services
            .AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name)
            .AddScoped<IRequestHandler<TouchOutboxProbeOnSchedule, bool>, TouchOutboxProbeOnScheduleHandler>()
            .AddSingleton<IRecurringCommandMonitor<TouchOutboxProbeOnSchedule, bool>>(monitor)
            .AddSingleton<OutboxCycleJournal>()
            .AddSingleton<IRecurringCycleJournal>(provider => provider.GetRequiredService<OutboxCycleJournal>())
            .AddRecurringCommand<TouchOutboxProbeOnSchedule, bool>(
                "Tests:TouchOutboxProbeOnSchedule", RecurringSchedule.Every(TimeSpan.FromHours(1)).WithRetries(TimeSpan.FromMinutes(1), 1)),
            clock: clock);
        var app = test.App;
        var script = test.Script;
        script.FailingCycles = 1;

        clock.SetUtcNow(await monitor.Waits.Reader.ReadAsync(Token));
        (await monitor.Outcomes.Reader.ReadAsync(Token)).ShouldNotBeNull().Message.ShouldBe("The cycle fails after its event is raised.");
        (await MessagesOfAsync(script.RecurringProbe)).ShouldBeEmpty();
        clock.SetUtcNow(await monitor.Waits.Reader.ReadAsync(Token));
        (await monitor.Outcomes.Reader.ReadAsync(Token)).ShouldBeNull();

        app.Services.GetRequiredService<OutboxCycleJournal>().Ends.ShouldBe([(RecurringCycleOutcome.Failed, 0, false), (RecurringCycleOutcome.Succeeded, 1, true)]);
        var written = (await MessagesOfAsync(script.RecurringProbe)).ShouldHaveSingleItem();
        script.Calls.ShouldBeEmpty();
        (await app.PublishOutboxAsync(Token)).Published.ShouldHaveSingleItem().Id.ShouldBe(written.Id);
        script.Calls.ShouldHaveSingleItem().ProbeId.ShouldBe(script.RecurringProbe);
    }

    // The type of an event renamed, under the same stable name, reads the messages that the former type wrote.
    [Fact]
    public async Task Publishes_a_pending_message_to_the_handler_of_the_event_renamed_under_the_same_name()
    {
        var id = Guid.NewGuid();
        await using var test = await AppAsync(_ => { });
        var app = test.App;
        var script = test.Script;
        var before = app.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name)));
        var after = app.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddAfterCommitHandler<RenamedOutboxProbeTouched, RenamedOutboxHandler>(RecordingOutboxHandler.Name)));
        await SendAsync(before, new TouchOutboxProbe(id));

        var published = (await after.PublishOutboxAsync(Token)).Published.ShouldHaveSingleItem();

        published.EventName.ShouldBe("tests.outbox-probe-touched");
        var call = script.Calls.ShouldHaveSingleItem();
        call.ProbeId.ShouldBe(id);
        call.Delivery.Key.ShouldBe(published.Id);
    }

    [Theory]
    [InlineData("tests.unknown-event", RecordingOutboxHandler.Name, """{"ProbeId":"00000000-0000-0000-0000-000000000001","Secret":"s"}""", "No after-commit handler")]
    [InlineData("tests.outbox-probe-touched", "tests.unknown-handler", """{"ProbeId":"00000000-0000-0000-0000-000000000001","Secret":"s"}""", "No after-commit handler")]
    [InlineData("tests.outbox-probe-touched", RecordingOutboxHandler.Name, """{"ProbeId":"not a guid","Secret":"s"}""", "The payload of the message no longer reads as OutboxProbeTouched")]
    [InlineData("tests.outbox-probe-touched", RecordingOutboxHandler.Name, "null", "The payload of the message no longer reads as OutboxProbeTouched")]
    public async Task Fails_for_good_at_its_first_attempt_a_message_of_an_unknown_name_or_an_unreadable_payload(
        string eventName, string handlerName, string payload, string error)
    {
        await using var test = await AppAsync(services => services.AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name));
        var app = test.App;
        var script = test.Script;
        var id = Guid.CreateVersion7();
        await ExecuteAsync(
            "INSERT INTO outbox_messages (id, event_name, handler_name, payload, written_at, attempts, next_attempt_at) "
            + $"VALUES ('{id}', '{eventName}', '{handlerName}', '{payload}'::jsonb, now(), 0, now())");
        app.Services.GetRequiredService<ServedInstance>().Written([id]);

        var failed = (await app.PublishOutboxAsync(Token)).Failed.ShouldHaveSingleItem();

        failed.Attempt.ShouldBe(1);
        failed.Exception.ShouldNotBeNull().Message.ShouldStartWith(error);
        script.Calls.ShouldBeEmpty();
        script.Failures.ShouldBeEmpty();
        var message = await MessageAsync(id);
        message.FailedAt.ShouldNotBeNull();
        message.Payload.ShouldNotBeNull();
    }

    [Theory]
    [InlineData("missing",
        "AddAfterCommitHandler: The domain event OutboxProbeArchived has the after-commit handlers UnnamedOutboxHandler of OutboxProbeArchived, but no stable name: "
        + "declare [DomainEventName(\"<module>.<event>\")] on OutboxProbeArchived, a name that never changes once a message is written under it.")]
    [InlineData("two events",
        "AddAfterCommitHandler: The domain events OutboxProbeTouched and OutboxProbeClosed have the same stable name 'tests.outbox-probe-touched': "
        + "give each one a name of its own, and never reuse a name for another meaning.")]
    [InlineData("two handlers",
        "AddAfterCommitHandler: The after-commit handlers RecordingOutboxHandler of OutboxProbeTouched and OtherOutboxHandler of OutboxProbeTouched are registered "
        + "under the same name 'tests.record-probe': give each AddAfterCommitHandler a name of its own, and register a handler once for its event.")]
    public async Task Refuses_to_start_with_a_stable_name_missing_or_shared(string invalid, string message)
    {
        await using var app = new AppFactory(database);
        using var instance = app.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(new OutboxScript(database.ConnectionString));
            _ = invalid switch
            {
                "missing" => services.AddAfterCommitHandler<OutboxProbeArchived, UnnamedOutboxHandler>("tests.unnamed"),
                "two events" => services
                    .AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name)
                    .AddAfterCommitHandler<OutboxProbeClosed, ClosedOutboxHandler>("tests.closed"),
                _ => services
                    .AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name)
                    .AddAfterCommitHandler<OutboxProbeTouched, OtherOutboxHandler>(RecordingOutboxHandler.Name),
            };
        }));

        instance.StartFailure<InvalidOperationException>().Message.ShouldBe(message);
    }

    // Without an after-commit handler, OutboxPublisher stops at once, and nothing reads the outbox. The handlers that the modules of
    // the application register are removed, so that the test holds once it has its first one.
    [Fact]
    public async Task Reads_nothing_of_the_outbox_without_an_after_commit_handler()
    {
        var commands = new OutboxCommands();
        await using var app = new AppFactory(database).KeepHostedService<OutboxPublisher>();
        using var instance = app.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.RemoveAll<AfterCommitRegistration>()
                .ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(commands))));

        var publisher = instance.Services.GetServices<IHostedService>().OfType<OutboxPublisher>().ShouldHaveSingleItem();
        await publisher.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(30), Token);
        (await instance.PublishOutboxAsync(Token)).ShouldPublishNothing();

        commands.Count.ShouldBe(0);
    }

    // The purge deletes the messages published longer than Outbox:Retention ago, never a failed one, on a database of its own: it
    // works on every row.
    [Fact]
    public async Task Purges_the_messages_published_longer_than_the_retention_ago_and_keeps_the_failed_ones()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        var clock = new FakeTimeProvider(TestInstants.Start);
        var (published, failed) = (Guid.NewGuid(), Guid.NewGuid());
        await using var test = await AppAsync(services => services.AddAfterCommitHandler<OutboxProbeTouched, RecordingOutboxHandler>(RecordingOutboxHandler.Name),
            clock: clock, configure: builder => builder.UseSetting("Outbox:MaxAttempts", "1"), isolated: isolated);
        var app = test.App;
        var script = test.Script;
        await SendAsync(app, new TouchOutboxProbe(published));
        (await app.PublishOutboxAsync(Token)).Published.ShouldHaveSingleItem();
        script.FailingCalls = 1;
        await SendAsync(app, new TouchOutboxProbe(failed));
        (await app.PublishOutboxAsync(Token)).Failed.ShouldHaveSingleItem();
        var processor = app.Services.GetRequiredService<OutboxProcessor>();

        clock.Advance(TimeSpan.FromDays(7));
        (await processor.PurgeAsync(Token)).ShouldBe(0);
        clock.Advance(TimeSpan.FromSeconds(1));
        (await processor.PurgeAsync(Token)).ShouldBe(1);

        await using var db = isolated.CreateDbContext();
        (await db.Set<OutboxMessage>().Select(message => message.FailedAt != null).ToListAsync(Token)).ShouldBe([true]);
    }

    // The tests of the outbox and AppFactoryTests run at the same time, each creating the table of the probes on the shared database.
    [Fact]
    public async Task Creates_the_table_of_the_probes_from_tests_that_create_it_at_once()
    {
        await using var isolated = await database.CreateIsolatedAsync();

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => OutboxProbeTable.CreateAsync(isolated.ConnectionString, Token)));

        await using var db = isolated.CreateDbContext();
        (await db.Database.SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM outbox_probes").SingleAsync(Token)).ShouldBe(0);
    }

    // An instance of the application with the probes of the tests, and the handlers that the test registers, on the shared database
    // or on isolated, with the logs, the clock and the configuration of the test.
    private async Task<OutboxTest> AppAsync(
        Action<IServiceCollection> handlers,
        RecordedLogs? logs = null,
        FakeTimeProvider? clock = null,
        Action<IWebHostBuilder>? configure = null,
        IsolatedDatabase? isolated = null)
    {
        var connectionString = isolated?.ConnectionString ?? database.ConnectionString;
        await OutboxProbeTable.CreateAsync(connectionString, Token);
        var script = new OutboxScript(connectionString);
        var factory = isolated is null ? new AppFactory(database) : new AppFactory(isolated);
        var app = factory.WithWebHostBuilder(builder =>
        {
            configure?.Invoke(builder);
            if (logs is not null)
                builder.ConfigureLogging(logging => logging.AddProvider(logs));
            builder.ConfigureTestServices(services =>
            {
                services.ConfigureDbContext<AppDbContext>(options => options.ReplaceService<IModelCustomizer, OutboxProbeModelCustomizer>());
                services.AddSingleton(script);
                services.AddScoped<IRequestHandler<TouchOutboxProbe, bool>, TouchOutboxProbeHandler>();
                if (clock is not null)
                    services.AddSingleton<TimeProvider>(clock);
                handlers(services);
            });
        });
        _ = app.Services;
        return new OutboxTest(factory, app, script);
    }

    // Disposing of the factory disposes of the instances derived from it.
    private sealed record OutboxTest(AppFactory Factory, WebApplicationFactory<Program> App, OutboxScript Script) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => Factory.DisposeAsync();
    }

    private static async Task SendAsync(WebApplicationFactory<Program> app, ICommand<bool> command)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, Token);
    }

    // The messages of the events of a probe, read by the payload, which their publication clears.
    private async Task<List<OutboxMessage>> MessagesOfAsync(Guid probeId)
    {
        await using var db = database.CreateDbContext();
        return await db.Set<OutboxMessage>()
            .FromSql($"SELECT * FROM outbox_messages WHERE payload ->> 'ProbeId' = {probeId.ToString()}")
            .AsNoTracking()
            .ToListAsync(Token);
    }

    private async Task<OutboxMessage> MessageAsync(Guid id)
    {
        await using var db = database.CreateDbContext();
        return await db.Set<OutboxMessage>().AsNoTracking().SingleAsync(message => message.Id == id, Token);
    }

    // What became of each outbox message that the commands of <app> wrote, one line each: its outcome in a pass of <publications>, or
    // else its row, taken by a publisher that is none of these instances, or left without any reservation.
    private async Task<string> FatesAsync(WebApplicationFactory<Program> app, params OutboxPublication[] publications)
    {
        var ids = app.Services.GetRequiredService<ServedInstance>().Instance!.OutboxMessages.Ids;
        var now = app.Services.GetRequiredService<TimeProvider>().GetUtcNow();
        await using var db = database.CreateDbContext();
        var rows = await db.Set<OutboxMessage>().AsNoTracking().Where(message => ids.Contains(message.Id)).OrderBy(message => message.Id).ToListAsync(Token);
        var outcomes = publications
            .SelectMany((publication, index) => new[]
                {
                    (Kind: OutboxOutcomeKind.Published, Messages: publication.Published),
                    (Kind: OutboxOutcomeKind.Retried, Messages: publication.Retried),
                    (Kind: OutboxOutcomeKind.Failed, Messages: publication.Failed),
                    (Kind: OutboxOutcomeKind.TakenOver, Messages: publication.TakenOver),
                }
                .SelectMany(outcome => outcome.Messages.Select(message => (message.Id, Text:
                    $"{outcome.Kind} at attempt {message.Attempt} by the instance {index + 1}{(message.Exception is { } exception ? $", {exception.GetType().Name}: {exception.Message}" : "")}"))))
            .ToLookup(outcome => outcome.Id, outcome => outcome.Text);

        return string.Join(Environment.NewLine, rows
            .Select(row => $"{row.Id}: {(outcomes.Contains(row.Id) ? string.Join("; ", outcomes[row.Id]) : FateOf(row))}")
            .Prepend($"The {rows.Count} outbox messages of the test, read at {now:O}:"));

        static string FateOf(OutboxMessage row) => row switch
        {
            { PublishedAt: { } published } => $"published by another publisher at {published:O}",
            { FailedAt: { } failed } => $"failed for good under another publisher at {failed:O}, {row.LastError}",
            { LeaseId: { } lease } => $"reserved by another publisher, under the lease {lease} until {row.LeaseUntil:O}",
            { Attempts: > 0 } => $"attempted {row.Attempts} times by another publisher, due again at {row.NextAttemptAt:O}, {row.LastError}",
            _ => $"never reserved, due at {row.NextAttemptAt:O}",
        };
    }

    private async Task<string> NoteOfAsync(Guid probeId)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand("SELECT \"Note\" FROM outbox_probes WHERE \"Id\" = @id", connection);
        command.Parameters.AddWithValue("id", probeId);
        return (string)(await command.ExecuteScalarAsync(Token))!;
    }

    private Task ExecuteAsync(string sql) => ExecuteAsync(sql, database.ConnectionString);

    private static async Task ExecuteAsync(string sql, string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(Token);
    }

    // Counts the SQL commands that read or write the outbox.
    private sealed class OutboxCommands : DbCommandInterceptor
    {
        private int _count;

        public int Count => _count;

        public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
        {
            Record(command);
            return result;
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Record(command);
            return ValueTask.FromResult(result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Record(command);
            return ValueTask.FromResult(result);
        }

        private void Record(DbCommand command)
        {
            if (command.CommandText.Contains("outbox_messages", StringComparison.Ordinal))
                Interlocked.Increment(ref _count);
        }
    }
}
