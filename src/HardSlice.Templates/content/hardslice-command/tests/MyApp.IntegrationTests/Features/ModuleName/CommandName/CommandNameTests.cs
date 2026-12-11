#if (ScheduleIsGiven)
#if (RetryIsGiven)
using System.Globalization;
#endif
#if (ResponseIsContract)
using MyApp.Features.ModuleName;
#endif
using MyApp.Features.ModuleName.CommandName;
#elif (EndpointIsNone)
#if (!ParametersIsNone && RejectsMissingFields)
using FluentValidation;
#endif
using Microsoft.Extensions.DependencyInjection;
#if (ResponseIsContract)
using MyApp.Features.ModuleName;
#endif
using MyApp.Features.ModuleName.CommandName;
using MyApp.Shared.Messaging;
#else
#if (ReadsRouteFields)
using System.Globalization;
#endif
using System.Net;
using System.Net.Http.Json;
#if ((!ParametersIsNone && RejectsMissingFields) || ReceivesFile)
using Microsoft.AspNetCore.Http;
#endif
using MyApp.Features.ModuleName;
using MyApp.Features.ModuleName.CommandName;
#if (RequireIsConstant)
using MyApp.Shared.Http;
#endif
#endif

namespace MyApp.IntegrationTests.Features.ModuleName.CommandName;

#if (DailyAtIsGiven)
// AddRecurringCommand sends the command every day at its local time: its tests run its cycles one at a time on a FakeTimeProvider, as
// the application does, without any real wait. No other test starts the recurring command.
#elif (EveryIsGiven)
// AddRecurringCommand sends the command at each interval: its tests run its cycles one at a time on a FakeTimeProvider, as the
// application does, without any real wait. No other test starts the recurring command.
#elif (AtStartOnly)
// AddRecurringCommand sends the command once when the application starts: its tests run its cycle at start on a FakeTimeProvider, as
// the application does, without any real wait. No other test starts the recurring command.
#elif (EndpointIsNone)
// A system command has no endpoint: its tests send it through IMediator, in a scope of their own, as the type of module ModuleName
// that sends it does.
#endif
public sealed class CommandNameTests(PostgresDatabase database)
{
#if (ScheduleIsGiven)
#if (DailyAtIsGiven)
    [Fact]
    public async Task Runs_a_cycle_every_day_at_its_local_time()
    {
        await using var app = new AppFactory(database);
#if (ResponseIsId)
        var cycles = new RecurringCommandCycles<CommandNameCommand, Guid>(app);
#else
        var cycles = new RecurringCommandCycles<CommandNameCommand, ResponseTypeName>(app);
#endif
        var zone = TimeZoneInfo.FindSystemTimeZoneById("RecurringTimeZone");
#if (AtStart)

        // The cycle at start comes first, at TestInstants.Start: Runs_a_cycle_at_start_before_the_first_instant_of_its_schedule tests it.
        await cycles.RunNextAsync();
#endif

        for (var day = 1; day <= 2; day++)
        {
            var due = await cycles.NextDueAsync();
            TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(due, zone).DateTime).ShouldBe(new TimeOnly(RecurringHour, RecurringMinute));
            // CommandNameHandler throws its NotImplementedException until it is replaced by the use case.
            var response = await cycles.RunNextAsync();
        }

        Assert.Fail("TODO(hardslice): assert the business outcome of two days of cycles of CommandName, such as the state stored in PostgreSQL, read with database.CreateDbContext().");
    }
#elif (EveryIsGiven)
    [Fact]
    public async Task Runs_a_cycle_at_each_interval()
    {
        await using var app = new AppFactory(database);
#if (ResponseIsId)
        var cycles = new RecurringCommandCycles<CommandNameCommand, Guid>(app);
#else
        var cycles = new RecurringCommandCycles<CommandNameCommand, ResponseTypeName>(app);
#endif
#if (AtStart)

        // The cycle at start comes first, at TestInstants.Start: Runs_a_cycle_at_start_before_the_first_instant_of_its_schedule tests it.
        await cycles.RunNextAsync();
#endif

        for (var cycle = 1; cycle <= 3; cycle++)
        {
            // CommandNameHandler throws its NotImplementedException until it is replaced by the use case.
            var response = await cycles.RunNextAsync();
        }

        Assert.Fail("TODO(hardslice): assert the business outcome of three cycles of CommandName, such as the state stored in PostgreSQL, read with database.CreateDbContext().");
    }
#elif (AtStartOnly)
    // RecurringSchedule.AtStart sends the command once when the application starts, and never again until the next start. Each
    // start sends it again: the second one, on the same database, finds what the first one created and writes nothing. The shared
    // database holds what other modules and tests created: assert the rows that CommandName declares, by their keys, never the table.
    [Fact]
    public async Task Creates_at_start_what_is_missing_then_never_writes_it_again()
    {
        await using var app = new AppFactory(database);
#if (ResponseIsId)
        var first = new RecurringCommandCycles<CommandNameCommand, Guid>(app);
#else
        var first = new RecurringCommandCycles<CommandNameCommand, ResponseTypeName>(app);
#endif

        (await first.NextDueAsync()).ShouldBe(TestInstants.Start);
        // CommandNameHandler throws its NotImplementedException until it is replaced by the use case.
        var created = await first.RunNextAsync();
        (await Should.ThrowAsync<InvalidOperationException>(() => first.NextDueAsync())).Message.ShouldContain("has no next cycle");
#if (ResponseIsId)
        var second = new RecurringCommandCycles<CommandNameCommand, Guid>(app, start: TestInstants.Start.AddDays(1));
#else
        var second = new RecurringCommandCycles<CommandNameCommand, ResponseTypeName>(app, start: TestInstants.Start.AddDays(1));
#endif
        var again = await second.RunNextAsync();

        Assert.Fail("TODO(hardslice): assert what the first start of CommandName created, read with database.CreateDbContext() by the keys it declares, never the whole table, and that the second start wrote nothing, such as the same rows with the same RowVersion.");
    }
#endif
#if (AlsoAtStart)

    // AlsoAtStart sends the command once when the application starts, before the first instant of its schedule: the cycles start
    // the application at start, TestInstants.Start here, and its first cycle is due then, without moving the clock. Pass another
    // instant to test the cycle at start at a time of day, such as the evening before in the time zone of a daily schedule.
    [Fact]
    public async Task Runs_a_cycle_at_start_before_the_first_instant_of_its_schedule()
    {
        await using var app = new AppFactory(database);
#if (ResponseIsId)
        var cycles = new RecurringCommandCycles<CommandNameCommand, Guid>(app, start: TestInstants.Start);
#else
        var cycles = new RecurringCommandCycles<CommandNameCommand, ResponseTypeName>(app, start: TestInstants.Start);
#endif

        (await cycles.NextDueAsync()).ShouldBe(TestInstants.Start);
        // CommandNameHandler throws its NotImplementedException until it is replaced by the use case.
        var response = await cycles.RunNextAsync();
        cycles.Clock.GetUtcNow().ShouldBe(TestInstants.Start);
        (await cycles.NextDueAsync()).ShouldBeGreaterThan(TestInstants.Start, "The schedule goes on after the cycle at start.");

        Assert.Fail("TODO(hardslice): assert the business outcome of the cycle at start of CommandName, such as the state stored in PostgreSQL, read with database.CreateDbContext().");
    }
#endif
#if (RetryIsGiven)

    // FailNext fails the cycle and each of its retries before the pipeline of the command: AddRecurringCommand sends it again
    // RecurringCountOfRetries times, RecurringDelayOfRetries apart, then waits for the next instant of its schedule.
    [Fact]
    public async Task Sends_a_failed_cycle_again_at_each_retry_then_waits_for_its_next_instant()
    {
        await using var app = new AppFactory(database);
#if (ResponseIsId)
        var cycles = new RecurringCommandCycles<CommandNameCommand, Guid>(app);
#else
        var cycles = new RecurringCommandCycles<CommandNameCommand, ResponseTypeName>(app);
#endif
        var retryDelay = TimeSpan.Parse("RecurringDelayOfRetries", CultureInfo.InvariantCulture);
        cycles.FailNext(1 + RecurringCountOfRetries);

        await Should.ThrowAsync<FailedCycleException>(() => cycles.RunNextAsync());
        var failed = cycles.Clock.GetUtcNow();
        for (var retry = 1; retry <= RecurringCountOfRetries; retry++)
        {
            await Should.ThrowAsync<FailedCycleException>(() => cycles.RunNextAsync());
            cycles.Clock.GetUtcNow().ShouldBe(failed + retry * retryDelay);
        }

#if (AtStartOnly)
        (await Should.ThrowAsync<InvalidOperationException>(() => cycles.NextDueAsync())).Message.ShouldContain("has no next cycle", customMessage: "A schedule at start only waits for the next start after its last retry.");
#else
        var next = await cycles.NextDueAsync();
        next.ShouldBeGreaterThan(cycles.Clock.GetUtcNow());
#if (DailyAtIsGiven)
        var zone = TimeZoneInfo.FindSystemTimeZoneById("RecurringTimeZone");
        TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(next, zone).DateTime).ShouldBe(new TimeOnly(RecurringHour, RecurringMinute));
        (next - cycles.Clock.GetUtcNow()).ShouldBeLessThanOrEqualTo(TimeSpan.FromHours(25), "The next day comes after the last retry.");
#else
        var interval = TimeSpan.Parse("RecurringInterval", CultureInfo.InvariantCulture);
        ((next - TestInstants.Start).Ticks % interval.Ticks).ShouldBe(0, "The next cycle comes at an instant of the interval from the start.");
        (next - cycles.Clock.GetUtcNow()).ShouldBeLessThanOrEqualTo(interval, "The next interval comes after the last retry.");
#endif
#endif
    }
#endif
#elif (EndpointIsNone)
#if (ParametersIsNone)
    // No parameter, so no invalid command: test its success here, and a failure of the domain when one can happen.
    [Fact]
    public async Task Handles_the_command()
    {
#if (AggregateIsSingleton)
        // AggregateName is a singleton, one row that the tests of its other commands change too: the test runs on a database of its own.
        await using var isolated = await database.CreateIsolatedAsync();
        await using var app = new AppFactory(isolated);
#else
        await using var app = new AppFactory(database);
#endif
        await using var scope = app.Services.CreateAsyncScope();

        // CommandNameHandler throws its NotImplementedException until it is replaced by the use case.
        var response = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new CommandNameCommand(), TestContext.Current.CancellationToken);

#if (AggregateIsSingleton)
        Assert.Fail("TODO(hardslice): assert the business outcome of CommandName, such as the state of AggregateName stored in PostgreSQL, read with isolated.CreateDbContext().");
#else
        Assert.Fail("TODO(hardslice): assert the business outcome of CommandName, such as the state stored in PostgreSQL, read with database.CreateDbContext().");
#endif
    }
#else
    [Fact]
    public async Task Handles_a_valid_command()
    {
#if (AggregateIsSingleton)
        // AggregateName is a singleton, one row that the tests of its other commands change too: the test runs on a database of its own.
        await using var isolated = await database.CreateIsolatedAsync();
        await using var app = new AppFactory(isolated);
#else
        await using var app = new AppFactory(database);
#endif
        await using var scope = app.Services.CreateAsyncScope();
#if (FieldsIsList)
        var command = new CommandNameCommand(ParameterValues);
#else
        var command = new CommandNameCommand(Guid.NewGuid());
#endif

        // CommandNameHandler throws its NotImplementedException until it is replaced by the use case.
        var response = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, TestContext.Current.CancellationToken);

#if (AggregateIsSingleton)
        Assert.Fail("TODO(hardslice): assert the business outcome of CommandName, such as the state of AggregateName stored in PostgreSQL, read with isolated.CreateDbContext().");
#else
        Assert.Fail("TODO(hardslice): assert the business outcome of CommandName, such as the state stored in PostgreSQL, read with database.CreateDbContext().");
#endif
    }
#if (RejectsMissingFields)

    [Fact]
    public async Task Rejects_an_invalid_command_before_its_handler()
    {
        await using var app = new AppFactory(database);
        await using var scope = app.Services.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

#if (FieldsIsList)
        var exception = await Should.ThrowAsync<ValidationException>(
            () => mediator.Send(new CommandNameCommand(ParameterNulls), TestContext.Current.CancellationToken));

        exception.Errors.Select(error => error.PropertyName).ShouldBe([ParameterPropertyNames]);
#else
        var exception = await Should.ThrowAsync<ValidationException>(
            () => mediator.Send(new CommandNameCommand(Guid.Empty), TestContext.Current.CancellationToken));

        exception.Errors.Select(error => error.PropertyName).ShouldBe(["Id"]);
#endif
    }
#else

    // Every field is optional, so no command is refused for a missing field: the unit tests of CommandNameValidator test its rules.
#endif
#endif
#else
#if (RouteHasParameters && !ReadsRouteFields)
    // TODO(hardslice): replace each route parameter between braces in Route with a value of the test, and bind it in the endpoint of CommandName, such as a parameter of its delegate.
#endif
#if (RouteIsGroup)
    private const string Route = ModuleNameModule.Route;
#else
    private const string Route = ModuleNameModule.Route + "/command-route";
#endif
#if (ReadsRouteFields)

    // Route with the value of each field of the route of the command in place of its route parameter.
    private static string RouteOf(CommandNameCommand command) =>
        Route
            RouteFieldReplacements;
#endif
#if (ParametersIsNone)

    // No parameter, so no invalid request: test its success here, and a failure of the domain when one can happen, such as the
    // 409 of a state that forbids it.
    [Fact]
    public async Task Handles_the_command()
    {
#if (AggregateIsSingleton)
        // AggregateName is a singleton, one row that the tests of its other commands change too: the test runs on a database of its own.
        await using var isolated = await database.CreateIsolatedAsync();
        await using var app = new AppFactory(isolated);
#else
        await using var app = new AppFactory(database);
#endif

#if (MethodIsDelete)
        var response = await app.CreateClient().DeleteAsync(Route, TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().PostAsync(Route, content: null, TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(
#if (ResponseIsAlwaysAccepted)
            HttpStatusCode.Accepted,
#elif (ResponseIsNone)
            HttpStatusCode.NoContent,
#else
            HttpStatusCode.OK,
#endif
            "CommandNameHandler answers 500 until its NotImplementedException is replaced by the use case.");
#if (AggregateIsSingleton)
        Assert.Fail("TODO(hardslice): assert the business outcome of CommandName, such as the state of AggregateName stored in PostgreSQL, read with isolated.CreateDbContext().");
#else
        Assert.Fail("TODO(hardslice): assert the business outcome of CommandName, such as the state stored in PostgreSQL, read with database.CreateDbContext().");
#endif
    }
#if (ResponseIsAlwaysAccepted)

    // The endpoint answers 202 whether CommandNameHandler returns true or false, so that the response never tells which: this test
    // sends the command in a state that the handler answers with false.
    [Fact]
    public async Task Answers_202_when_its_handler_returns_false()
    {
        await using var app = new AppFactory(database);

#if (MethodIsDelete)
        var response = await app.CreateClient().DeleteAsync(Route, TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().PostAsync(Route, content: null, TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(
            HttpStatusCode.Accepted,
            "CommandNameHandler answers 500 until its NotImplementedException is replaced by the use case.");
        Assert.Fail("TODO(hardslice): store the state in which CommandNameHandler returns false before the request, then assert that CommandName changed nothing.");
    }
#endif
#if (SendsPolicyClient)

#if (RequireIsGiven)
    // The policy AuthorizationPolicyName refuses a request without authentication before the endpoint: its 401 is not in the signature
    // of the endpoint (HS015), this test stands for it. The other tests send the client of the policy, which AppFactory holds.
#else
    // The policy of the group of the module, ModuleNameModule.Policy, refuses a request without authentication before the endpoint: its
    // 401 is not in the signature of the endpoint (HS015), this test stands for it. The other tests send the client of the policy,
    // which AppFactory holds.
#endif
    [Fact]
    public async Task Rejects_a_request_without_authentication_before_its_handler()
    {
        await using var app = new AppFactory(database);
        var anonymous = app.CreateClient();

#if (MethodIsDelete)
        var response = await anonymous.DeleteAsync(Route, TestContext.Current.CancellationToken);
#else
        var response = await anonymous.PostAsync(Route, content: null, TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // TODO(hardslice): when the policy admits some authenticated clients and refuses others, such as members by their role, test the 403 of a client that it refuses; otherwise remove this marker.
#endif
#else

    [Fact]
    public async Task Handles_a_valid_command()
    {
#if (AggregateIsSingleton)
        // AggregateName is a singleton, one row that the tests of its other commands change too: the test runs on a database of its own.
        await using var isolated = await database.CreateIsolatedAsync();
        await using var app = new AppFactory(isolated);
#else
        await using var app = new AppFactory(database);
#endif
#if (FieldsIsList)
        var command = new CommandNameCommand(ParameterValues);
#else
        var command = new CommandNameCommand(Guid.NewGuid());
#endif

#if (ReadsIdFromRoute)
        var response = await app.CreateClient().DeleteAsync($"{Route}/{command.Id}", TestContext.Current.CancellationToken);
#elif (ReadsRouteFields && HasBodyFields)
        var response = await app.CreateClient().PostAsJsonAsync(RouteOf(command), command, TestContext.Current.CancellationToken);
#elif (ReadsRouteFields && MethodIsDelete)
        var response = await app.CreateClient().DeleteAsync(RouteOf(command), TestContext.Current.CancellationToken);
#elif (ReadsRouteFields)
        var response = await app.CreateClient().PostAsync(RouteOf(command), content: null, TestContext.Current.CancellationToken);
#elif (ReceivesFile)
        var response = await app.CreateClient().PostAsync(Route, FormWith(command.FileFieldName), TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().PostAsJsonAsync(Route, command, TestContext.Current.CancellationToken);
#endif

#if (ResponseIsAlwaysAccepted)
        response.StatusCode.ShouldBe(
            HttpStatusCode.Accepted,
#elif (ResponseIsNone)
        response.StatusCode.ShouldBe(
            HttpStatusCode.NoContent,
#else
        response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
#endif
            "CommandNameHandler answers 500 until its NotImplementedException is replaced by the use case.");
#if (AggregateIsSingleton)
        Assert.Fail("TODO(hardslice): assert the business outcome of CommandName, such as the state of AggregateName stored in PostgreSQL, read with isolated.CreateDbContext().");
#else
        Assert.Fail("TODO(hardslice): assert the business outcome of CommandName, such as the state stored in PostgreSQL, read with database.CreateDbContext().");
#endif
    }
#if (ResponseIsAlwaysAccepted)

    // The endpoint answers 202 whether CommandNameHandler returns true or false, so that the response never tells which: this test
    // sends a command that the handler answers with false.
    [Fact]
    public async Task Answers_202_when_its_handler_returns_false()
    {
        await using var app = new AppFactory(database);
#if (FieldsIsList)
        var command = new CommandNameCommand(ParameterValues);
#else
        var command = new CommandNameCommand(Guid.NewGuid());
#endif

#if (ReadsIdFromRoute)
        var response = await app.CreateClient().DeleteAsync($"{Route}/{command.Id}", TestContext.Current.CancellationToken);
#elif (ReadsRouteFields && HasBodyFields)
        var response = await app.CreateClient().PostAsJsonAsync(RouteOf(command), command, TestContext.Current.CancellationToken);
#elif (ReadsRouteFields && MethodIsDelete)
        var response = await app.CreateClient().DeleteAsync(RouteOf(command), TestContext.Current.CancellationToken);
#elif (ReadsRouteFields)
        var response = await app.CreateClient().PostAsync(RouteOf(command), content: null, TestContext.Current.CancellationToken);
#elif (ReceivesFile)
        var response = await app.CreateClient().PostAsync(Route, FormWith(command.FileFieldName), TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().PostAsJsonAsync(Route, command, TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(
            HttpStatusCode.Accepted,
            "CommandNameHandler answers 500 until its NotImplementedException is replaced by the use case.");
        Assert.Fail("TODO(hardslice): give the command values that CommandNameHandler answers with false, such as an address that no account holds, then assert that CommandName changed nothing.");
    }
#endif
#if (ReadsRouteFields && !HasBodyFields)

    // Every field comes from the route, so the request has no body to refuse: the unit tests of CommandNameValidator test its rules.
#elif (!RejectsMissingFields)

    // Every field of the body is optional, so the request without them is valid: the unit tests of CommandNameValidator test its rules.
#else

#if (ReadsRouteFields && HasOptionalFields)
    // The fields of the route hold valid values, so the 400 names the required fields of the body alone: the unit tests of
    // CommandNameValidator test the rules of the others.
#elif (ReadsRouteFields)
    // The fields of the route hold valid values, so the 400 names the fields of the body alone: the unit tests of CommandNameValidator
    // test the rules of the others.
#elif (HasOptionalFields)
    // The request leaves out every field: the 400 names the required ones alone, since an optional field may be left out.
#endif
    [Fact]
    public async Task Rejects_an_invalid_command_with_a_validation_problem_before_its_handler()
    {
        await using var app = new AppFactory(database);
#if (ReadsRouteFields)
        var command = new CommandNameCommand(RouteValuesAndBodyNulls);
#endif

#if (ReadsIdFromRoute)
        var response = await app.CreateClient().DeleteAsync($"{Route}/{Guid.Empty}", TestContext.Current.CancellationToken);
#elif (ReadsRouteFields)
        var response = await app.CreateClient().PostAsJsonAsync(RouteOf(command), command, TestContext.Current.CancellationToken);
#elif (ReceivesFile)
        var response = await app.CreateClient().PostAsync(Route, FormWith(null), TestContext.Current.CancellationToken);
#elif (FieldsIsList)
        var response = await app.CreateClient().PostAsJsonAsync(Route, new CommandNameCommand(ParameterNulls), TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().PostAsJsonAsync(Route, new CommandNameCommand(Guid.Empty), TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(TestContext.Current.CancellationToken);
        problem.ShouldNotBeNull();
#if (FieldsIsList)
        problem.Errors.Keys.ShouldBe([parameter-keys]);
#else
        problem.Errors.Keys.ShouldBe(["id"]);
#endif
        // Each message names its field as the client writes it, such as 'id' must not be empty.
        problem.Errors.ShouldAllBe(error => error.Value.All(message => message.Contains($"'{error.Key}'")));
    }
#endif
#if (ReceivesFile)

    // The endpoint reads one byte past the limit of CommandNameValidator, which refuses the file before the handler.
    [Fact]
    public async Task Rejects_a_file_beyond_its_limit_with_a_validation_problem_before_its_handler()
    {
        await using var app = new AppFactory(database);

        var response = await app.CreateClient().PostAsync(Route, FormWith(new byte[CommandNameValidator.MaxFileBytes + 1]), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(TestContext.Current.CancellationToken);
        problem.ShouldNotBeNull();
        problem.Errors.Keys.ShouldBe(["file-form-name"]);
    }
#endif
#if (DtoOrNotFound)

#if (FieldsIsList)
    // The handler returns null when the aggregate that the command names does not exist, answered with 404. The test runs on a
    // database of its own, which holds no aggregate whatever the fields name, while the other tests store theirs beside it.
#else
    // The handler returns null when the aggregate that the command names does not exist, answered with 404.
#endif
    [Fact]
    public async Task Returns_404_when_its_aggregate_does_not_exist()
    {
#if (FieldsIsList)
        await using var isolated = await database.CreateIsolatedAsync();
        await using var app = new AppFactory(isolated);
        var command = new CommandNameCommand(ParameterValues);
#else
        await using var app = new AppFactory(database);
        var command = new CommandNameCommand(Guid.NewGuid());
#endif

#if (ReadsIdFromRoute)
        var response = await app.CreateClient().DeleteAsync($"{Route}/{command.Id}", TestContext.Current.CancellationToken);
#elif (ReadsRouteFields && HasBodyFields)
        var response = await app.CreateClient().PostAsJsonAsync(RouteOf(command), command, TestContext.Current.CancellationToken);
#elif (ReadsRouteFields && MethodIsDelete)
        var response = await app.CreateClient().DeleteAsync(RouteOf(command), TestContext.Current.CancellationToken);
#elif (ReadsRouteFields)
        var response = await app.CreateClient().PostAsync(RouteOf(command), content: null, TestContext.Current.CancellationToken);
#elif (ReceivesFile)
        var response = await app.CreateClient().PostAsync(Route, FormWith(command.FileFieldName), TestContext.Current.CancellationToken);
#else
        var response = await app.CreateClient().PostAsJsonAsync(Route, command, TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(
            HttpStatusCode.NotFound,
            "CommandNameHandler answers 500 until its NotImplementedException is replaced by the use case.");
    }
#endif
#if (SendsPolicyClient)

#if (RequireIsGiven)
    // The policy AuthorizationPolicyName refuses a request without authentication before the endpoint: its 401 is not in the signature
    // of the endpoint (HS015), this test stands for it. The other tests send the client of the policy, which AppFactory holds.
#else
    // The policy of the group of the module, ModuleNameModule.Policy, refuses a request without authentication before the endpoint: its
    // 401 is not in the signature of the endpoint (HS015), this test stands for it. The other tests send the client of the policy,
    // which AppFactory holds.
#endif
    [Fact]
    public async Task Rejects_a_request_without_authentication_before_its_handler()
    {
        await using var app = new AppFactory(database);
        var anonymous = app.CreateClient();
#if (ReadsRouteFields && HasBodyFields)
        var command = new CommandNameCommand(ParameterValues);
#endif

#if (ReadsIdFromRoute)
        var response = await anonymous.DeleteAsync($"{Route}/{Guid.NewGuid()}", TestContext.Current.CancellationToken);
#elif (ReadsRouteFields && HasBodyFields)
        var response = await anonymous.PostAsJsonAsync(RouteOf(command), command, TestContext.Current.CancellationToken);
#elif (ReadsRouteFields && MethodIsDelete)
        var response = await anonymous.DeleteAsync(RouteOf(new CommandNameCommand(ParameterValues)), TestContext.Current.CancellationToken);
#elif (ReadsRouteFields)
        var response = await anonymous.PostAsync(RouteOf(new CommandNameCommand(ParameterValues)), content: null, TestContext.Current.CancellationToken);
#elif (ReceivesFile)
        var response = await anonymous.PostAsync(Route, FormWith(new CommandNameCommand(ParameterValues).FileFieldName), TestContext.Current.CancellationToken);
#elif (FieldsIsList)
        var response = await anonymous.PostAsJsonAsync(Route, new CommandNameCommand(ParameterValues), TestContext.Current.CancellationToken);
#else
        var response = await anonymous.PostAsJsonAsync(Route, new CommandNameCommand(Guid.NewGuid()), TestContext.Current.CancellationToken);
#endif

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // TODO(hardslice): when the policy admits some authenticated clients and refuses others, such as members by their role, test the 403 of a client that it refuses; otherwise remove this marker.
#endif
#if (ReceivesFile)

    // The body in multipart/form-data that sends <content> as the file file-form-name, or, when it is null, a form without the file:
    // a body in multipart/form-data holds one part at least.
    private static MultipartFormDataContent FormWith(byte[]? content)
    {
        var form = new MultipartFormDataContent();
        if (content is null)
            form.Add(new StringContent("without file"), "note");
        else
            form.Add(new ByteArrayContent(content), "file-form-name", "file-form-name.bin");
        return form;
    }
#endif
#endif
#endif
}
