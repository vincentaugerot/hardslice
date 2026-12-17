---
name: add-domain-event
description: Adds a domain event to this HardSlice solution with dotnet new hardslice-event, raises it from the method of the aggregate where the fact happens, and adds the reaction slice that handles it with its tests, or the effect slice that produces its external effect after the commit of the command, then runs the check. Use when asked to react to something that happened in the domain, to publish or raise an event, or to update another aggregate or module when a fact occurs, such as when a product is renamed. Also use to send an e-mail, call another system or produce any external effect after a command, and when a message names `Skill: add-domain-event` (HS009, HS012, HS019, HS020).
---

# Add a domain event

A domain event is a fact that an aggregate records, a `sealed record` named in the past tense in `src/MyApp.Domain/<Module>/Events/`. A reaction slice holds the handler that reacts to it, in `src/MyApp/Features/<Module>/<Reaction>/`, with its integration tests. The template creates both: never write that structure by hand.

The pipeline publishes the events of a command to their handlers after the command handler and before the commit, in the same transaction: an exception of a handler rolls the whole command back. Events are not stored, except as the messages of the outbox, for the effects after the commit: see [An external effect after the commit](#an-external-effect-after-the-commit).

Run every command from the root of the solution, the folder of `MyApp.slnx`. If the solution was never built, run `dotnet build` first: the template reads the web project.

## Steps

1. Find the method of the aggregate where the fact happens, in `src/MyApp.Domain/<Module>/`, and the command slice that calls it. If neither exists yet, use the `add-slice` skill first.
2. Name the event as a past fact, in PascalCase: `ProductRenamed`, never `RenameProduct` nor `ProductRename`. Name the reaction after what it does: `RecountCategoryOnProductRenamed`. The reaction may live in another module than the event: it depends on the domain only.
3. Generate the event and its reaction:

   ```text
   dotnet new hardslice-event --project src/MyApp/MyApp.csproj --module <Module> --name <Event> --reaction <ReactionModule>/<Reaction>
   ```

   Leave out `--reaction <ReactionModule>/<Reaction>` for an event that nothing handles yet. For an external effect, such as an e-mail, add `--after-commit` and follow [An external effect after the commit](#an-external-effect-after-the-commit) instead of the steps 6 to 8. To add a reaction to an event that already exists, run the same command with `--reaction-only` too: it creates the reaction slice alone and leaves the event as it is. Never pass `--force`: it rewrites the event, and the values you gave it are lost. If the template refuses or warns that the name is not a past fact, read its message, fix the name and run it again: a refusal prints `created successfully` first, then fails with exit code 105 and creates nothing.
4. For a new event, complete it in `src/MyApp.Domain/<Module>/Events/<Event>.cs`: replace `Id` with the values of the fact that a handler needs, such as the identifier of the aggregate and the new name. Values only: an identifier, never the aggregate itself.
5. Raise it from the aggregate: in the method where the fact happens, after its rules hold, add `_domainEvents.Add(new <Event>(...));`. Do not raise it when the method changes nothing. Add to the unit tests of the aggregate, in `tests/MyApp.Tests/Domain/<Module>/`, an assertion that the method records the event with its values in `DomainEvents`, and that a refused call records none.
6. Register the reaction with the lines the template printed, in `src/MyApp/Features/<ReactionModule>/<ReactionModule>Module.cs`: the usings the file does not have yet and `.AddScoped<IDomainEventHandler<<Event>>, <Reaction>Handler>()` in `Add<ReactionModule>Module`. A forgotten registration fails `ProgramTests`, which names the type.
7. Implement the handler in `src/MyApp/Features/<ReactionModule>/<Reaction>/<Reaction>.cs`: inject `AppDbContext`, load the aggregate to change with `Set<TAggregate>()`, and call its method. It never calls `SaveChangesAsync`, never sends a request through `IMediator`, and never has an external effect, such as an e-mail or an HTTP call, which would happen even if the transaction rolls back.
8. Replace every `TODO(hardslice):` marker of the reaction and of its tests, such as the building of an existing event with its values: search for `TODO(hardslice):` under `src/` and `tests/`. The integration test asserts what the handler changed, read back from PostgreSQL. An empty test, or one that asserts nothing, does not replace a marker.
9. Add the reaction to the entry of its module in the "Modules and slices" map of `AGENTS.md`, as a reaction to `<Event>`.
10. Run the check, and fix the code until it exits 0:

    ```text
    bash scripts/check.sh --changed     # macOS, Linux, Git Bash
    pwsh scripts/check.ps1 --changed    # Windows, PowerShell
    ```

    It runs the integration tests that your change concerns, as [Verify](../../../AGENTS.md#verify) says: the full check runs in CI, and before the commit once the pre-commit hook is on.

## An external effect after the commit

An e-mail, an SMS, a payment or a message to another system happens outside the database: produced inside the transaction of a command, it stays done when the command rolls back, and HS020 fails the build of a command, query or reaction handler that receives its port. It is produced by an effect slice, whose after-commit handler the outbox calls once the command has committed, never for a command rolled back. `docs/deploying.md` says how the outbox runs in production.

1. Generate the event and the effect slice, named after the effect, such as `SendInvitation`, with `--reaction-only` too for an event that exists:

   ```text
   dotnet new hardslice-event --project src/MyApp/MyApp.csproj --module <Module> --name <Event> --reaction <ReactionModule>/<Effect> --after-commit
   ```

2. Register the handler with the line that the template printed, `.AddAfterCommitHandler<<Event>, <Effect>Handler>("<module>.<effect>")`, in `Add<ReactionModule>Module`. The event carries its stable name, `[DomainEventName("<module>.<event>")]`, which `--reaction-only` prints for an existing event. Each message of the outbox stores both names: neither ever changes once a message is written under it. A forgotten registration fails `ProgramTests`, and an event without its stable name stops the application at its start.
3. Declare the port of the effect in the public contract of the module that owns it, `src/MyApp/Features/<ReactionModule>/`, such as `public interface IEmailSender : IExternalEffect`, with the values it sends and the key of the message as parameters. Its adapter, an `internal` class beside it that calls the provider through `IHttpClientFactory` and the options of the module, is registered by `Add<ReactionModule>Module`, such as `.AddScoped<IEmailSender, ResendEmailSender>()`. The solution takes no package of the provider for granted: add one only when the task asks for it.
4. Implement the handler in `src/MyApp/Features/<ReactionModule>/<Effect>/<Effect>.cs`: inject the port, and call it with the values of the event and `delivery.Key`. The outbox publishes at least once: an instance that stops after the effect and before the mark of the message calls the handler again, with the same key. Pass it to the provider as its idempotency key, such as the `Idempotency-Key` header of an e-mail API, so that a second call sends nothing more. A provider that accepts no key may, rarely, receive the effect twice: say so to the user.
5. Record the result in an aggregate of the module when the module keeps it, such as an `OutgoingEmail` marked as sent with the id of the provider: inject `AppDbContext`, load it and call its method. Its changes commit with the mark of the message, or not at all: never call `SaveChangesAsync`, and never send a request through `IMediator`. An exception, a conflict on a concurrency token included, retries the message later. After its last attempt, the message fails for good: it is logged as an error and shown by `GET /health/outbox`, and `OnFailedAsync(<Event>, OutboxDelivery, Exception, CancellationToken)`, a method of the interface that does nothing by default, records the failure, such as the e-mail marked as failed.
6. An event carries a secret, such as the token of an invitation whose aggregate keeps only a hash, only when the effect that reads it needs it: the outbox keeps the payload of its message until the publication, then erases it. Never log it.
7. Complete the generated test, in `tests/MyApp.IntegrationTests/Features/<ReactionModule>/<Effect>/`: a fake of the port, a class of the test file that records the key and the content of each call, replaces the adapter through `ConfigureTestServices`. The test sends the command through the API, checks that nothing went out before `await app.PublishOutboxAsync()`, that the effect went out once with the key of the published message, and that a second pass sends nothing more, then asserts what the effect carries and what the handler recorded. A second test reads the event back from its message, value by value.
8. Changing an event that has pending messages: renaming or moving its type changes nothing, a new property needs a default value, and removing one changes nothing. Renaming a property, changing its type or the meaning of the event needs a new event under a new stable name, the old one and its handler kept until none of its messages is pending, which a query of `docs/deploying.md` counts. A name is never reused for another meaning.
9. Add the effect to the entry of its module in the "Modules and slices" map of `AGENTS.md`, as an effect of `<Event>` after the commit, then run the check.

An effect idempotent by nature, which a second call finds done, such as the deletion of the stored objects of a purged file, needs neither a port of the module nor a key: generate its slice with `--after-commit --port none` too. Its handler receives the service of the effect as it is, such as the store of a package that the module registers, and its test goes through the real effect and the outbox: the effect is absent before `await app.PublishOutboxAsync()`, there after it, and a second pass publishes nothing and leaves it as it is. An effect that a second call would repeat, such as an e-mail, keeps its port and its key.

A package that never references the application, such as an e-mail library whose `IEmailTransport` knows no `IExternalEffect`, still sends: a port of the module that implements `IExternalEffect` wraps it, and its adapter builds the transport without registering it. A maintainer may instead declare the type of the package in the list `externalEffects` of the configuration of HardSlice, `"Chassis.Email.IEmailTransport, Chassis.Email"`, which HS020 then treats as a port, itself and what implements it: that file is protected, listed in [Forbidden](../../../AGENTS.md#forbidden), and its change is the maintainer's, never yours.

## Never

These are the workarounds of [Forbidden](../../../AGENTS.md#forbidden); if the check cannot pass without one, stop and explain the conflict instead.

- Write the event or the reaction slice yourself, or make the event a `class`: the template creates both, the reaction alone included.
- Run the template with `--force` on an event that exists.
- Raise the event from a handler or an endpoint instead of the aggregate.
- Make the handler `public`, give the reaction slice a request or an endpoint, or use a type of another slice or of another module outside its public contract.
- Produce an external effect from a command, a query or a reaction inside the transaction, or reach its port there through `IServiceProvider` or a service that wraps it, to escape HS020.
- Change the stable name of an event or of an after-commit handler that may have pending messages.
- Leave an empty test or an assertion that checks nothing in place of a `TODO(hardslice):` marker.
- Suppress a HardSlice diagnostic, lower its severity or turn the analyzers off.
- Create, edit or delete a protected file: the list of [Forbidden](../../../AGENTS.md#forbidden) names them all.
