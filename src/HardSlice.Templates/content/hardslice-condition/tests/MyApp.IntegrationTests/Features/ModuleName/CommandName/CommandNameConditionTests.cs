using MyApp.Features.ModuleName.CommandName;

namespace MyApp.IntegrationTests.Features.ModuleName.CommandName;

// CommandNameCondition decides before each cycle whether AddRecurringCommand sends CommandNameCommand.
// Its tests run the cycles one at a time on a FakeTimeProvider, as the application does, without any real wait. The argument
// configure of RecurringCommandCycles sets up the instance that runs them, such as configure: builder => builder.UseSetting(key,
// value), and its argument start the instant at which the application starts, which is the instant of its cycle at start.
#if (!ResponseGiven)
// RecurringCommandCycles.Of reads what the command returns from its declaration.
#endif
public sealed class CommandNameConditionTests(PostgresDatabase database)
{
#if (!NeverHoldsBack)
    [Fact]
    public async Task Holds_a_cycle_back_with_its_reason()
    {
        await using var app = new AppFactory(database);
        // TODO(hardslice): set up the state in which CommandNameCondition holds CommandNameCommand back: store it in PostgreSQL with database.CreateDbContext(), or set it on the instance that runs the cycles, in the argument configure of RecurringCommandCycles.
#if (ResponseGiven)
        var cycles = new RecurringCommandCycles<CommandNameCommand, ResponseTypeName>(app);
#else
        var cycles = RecurringCommandCycles.Of(app, (CommandNameCommand command) => command);
#endif

        // CommandNameCondition throws its NotImplementedException until it is replaced by its rule.
        var held = await Should.ThrowAsync<HeldCycleException>(cycles.RunNextAsync());

        held.Message.ShouldBe("TODO(hardslice): the reason that CommandNameCondition gives in that state.");
        (await cycles.NextDueAsync()).ShouldBeGreaterThan(cycles.Clock.GetUtcNow(), "A cycle held back is not retried: the next instant of the schedule comes.");
    }

    [Fact]
    public async Task Lets_a_cycle_go_and_sends_the_command()
    {
        await using var app = new AppFactory(database);
        // TODO(hardslice): set up the state in which CommandNameCondition lets CommandNameCommand go, the opposite of the test above.
#if (ResponseGiven)
        var cycles = new RecurringCommandCycles<CommandNameCommand, ResponseTypeName>(app);
#else
        var cycles = RecurringCommandCycles.Of(app, (CommandNameCommand command) => command);
#endif

        // A cycle that the condition lets go sends the command: RunNextAsync returns its response, or throws the exception of the
        // condition or of the command, such as HeldCycleException when the condition holds it back.
        await cycles.RunNextAsync();
    }
#else
    // CommandNameCondition never holds CommandNameCommand back: it lets each cycle go, at once or once what it waits for is there.
    [Fact]
    public async Task Lets_a_cycle_go_and_sends_the_command()
    {
        await using var app = new AppFactory(database);
        // TODO(hardslice): set up the state in which CommandNameCondition lets CommandNameCommand go, and assert what the cycle did, such as its response.
#if (ResponseGiven)
        var cycles = new RecurringCommandCycles<CommandNameCommand, ResponseTypeName>(app);
#else
        var cycles = RecurringCommandCycles.Of(app, (CommandNameCommand command) => command);
#endif

        // A cycle that the condition lets go sends the command: RunNextAsync returns its response, or throws the exception of the
        // condition or of the command.
        await cycles.RunNextAsync();
    }
#endif
}
