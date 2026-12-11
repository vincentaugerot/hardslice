using MyApp.IntegrationTests.Shared.Messaging;

namespace MyApp.IntegrationTests;

public sealed class RecurringCommandCyclesTests(PostgresDatabase database)
{
    // The tests of a condition name the command alone: RecurringCommandCycles.Of reads what it returns, bool for this probe, from its
    // ISystemCommand<bool>, without starting the instance that runs its cycles.
    [Fact]
    public async Task Of_reads_what_the_command_returns_from_its_declaration()
    {
        await using var app = new AppFactory(database);

        var cycles = RecurringCommandCycles.Of(app, (TouchOutboxProbeOnSchedule command) => command);

        cycles.ShouldBeOfType<RecurringCommandCycles<TouchOutboxProbeOnSchedule, bool>>();
    }
}
