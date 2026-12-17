using System.Text.Json.Nodes;
using static HardSlice.Tool.Tests.HookHarness;

namespace HardSlice.Tool.Tests;

// PB-174: the check before an agent hands back holds in endOfTurn.maxSeconds of hardslice.json, 60 s by default. Every step but the
// integration tests always runs: these run when they fit in what is left, reduced to the modules changed, then left to the full check,
// and the user reads which ones did not run. The solution is the one of HookHarness.WithModules.
public sealed class EndOfTurnLimitTests : IDisposable
{
    private const string UnitTests = "dotnet test --project tests/Demo.Tests/Demo.Tests.csproj --no-build";
    private const string ArchitectureTests = "dotnet test --project tests/Demo.ArchitectureTests/Demo.ArchitectureTests.csproj --no-build";
    private const string IntegrationTests = "dotnet test --project tests/Demo.IntegrationTests/Demo.IntegrationTests.csproj --no-build";
    private const string ContainerRuntime = "docker info";
    private const string Bookings = "src/Demo/Features/Bookings/BookingsModule.cs";
    private const string Limited = "the check at the end of a turn is limited to 60 s (endOfTurn.maxSeconds of hardslice.json). Run scripts/check.sh to run them. The full check runs in CI.";

    private readonly HookHarness _hook = WithModules();

    public void Dispose() => _hook.Dispose();

    [Theory]
    [InlineData("""{ "version": 1 }""", 60)]
    [InlineData("""{ "version": 1, "endOfTurn": { "maxSeconds": 60 } }""", 60)]
    [InlineData("""{ "version": 1, /* comment */ "endOfTurn": { "maxSeconds": 90 } }""", 90)]
    [InlineData("""{ "version": 1, "endOfTurn": { "maxSeconds": 0 } }""", 0)]
    [InlineData("""{ "version": 1, "endOfTurn": { "maxSeconds": "unlimited" } }""", null)]
    [InlineData("""{ "version": 1, "endOfTurn": { "maxSeconds": 2147483647 } }""", null)]
    // The architecture tests refuse these: meanwhile, the default limit applies.
    [InlineData("""{ "version": 1, "endOfTurn": { "maxSeconds": -1 } }""", 60)]
    [InlineData("""{ "version": 1, "endOfTurn": { "maxSeconds": "90" } }""", 60)]
    [InlineData("""{ "version": 1, "endOfTurn": 0 }""", 60)]
    [InlineData("""{ "version": 1, """, 60)]
    [InlineData(null, 60)]
    public void The_limit_is_60_seconds_unless_hardslice_json_says_otherwise(string? settings, int? seconds)
    {
        if (settings is null)
            File.Delete(Path.Combine(_hook.Root, "hardslice.json"));
        else
            _hook.Solution.Write("hardslice.json", settings);

        EndOfTurnLimit.Read(_hook.Root).ShouldBe(seconds is { } limit ? TimeSpan.FromSeconds(limit) : null);
    }

    public static TheoryData<string, string, string> FailuresOfAlwaysRunSteps()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var limit in new[] { "0", "60", "\"unlimited\"" })
        {
            data.Add(limit, FullBuild, Hs010);
            data.Add(limit, FullBuild, "/home/dev/Demo/src/Demo/Program.cs(1,1): error CS0103: The name 'app' does not exist in the current context");
            data.Add(limit, UnitTests, "failed Demo.Tests.Domain.Bookings.BookingTests.Confirms (3ms)");
            data.Add(limit, ArchitectureTests, "failed Demo.ArchitectureTests.SharedTests.HS017 (3ms)");
            data.Add(limit, "", "src/Demo/Features/Bookings/BookingsModule.cs:1: // TODO(hardslice): finish it.");
        }

        return data;
    }

    // Whatever the limit, a rule, the compiler, a unit test, an architecture test and a marker left keep the agent working.
    [Theory]
    [MemberData(nameof(FailuresOfAlwaysRunSteps))]
    public void The_steps_that_always_run_refuse_the_end_whatever_the_limit(string limit, string failing, string failure)
    {
        Limit(limit);
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write(Bookings, failing.Length == 0 ? "// TODO(hardslice): finish it.\n" : "// changed by the agent\n");

        // Stopped at the limit too, the integration tests never hide the failure.
        var runner = new FakeRunner().Stopping(IntegrationTests);
        if (failing.Length > 0)
            runner.Failing(failing, 1, failure);
        var (exitCode, _, error) = Stop(runner);

        exitCode.ShouldBe(2);
        error.ShouldContain("HardSlice: the check fails, so the work is not done.");
        error.ShouldContain(failure);
    }

    [Fact]
    public void Without_a_measure_the_integration_tests_start_with_the_time_left()
    {
        var runner = new FakeRunner();
        Message(Stop(runner)).ShouldBe("HardSlice: the check passed.");

        runner.Commands.ShouldContain(IntegrationTests);
        runner.Limits.ShouldHaveSingleItem().ShouldBeInRange(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(60));
    }

    [Fact]
    public void An_integration_test_that_fails_before_the_limit_refuses_the_end()
    {
        var (exitCode, _, error) = Stop(new FakeRunner().Failing(IntegrationTests, 2, "failed Demo.IntegrationTests.Features.Invoices.InvoiceTests.Bills (1s 20ms)"));

        exitCode.ShouldBe(2);
        error.ShouldContain("InvoiceTests.Bills");
    }

    // dotnet test writes a failed test at once, in the language of the SDK: the tests that the limit stopped do not hide it.
    [Theory]
    [InlineData("failed Demo.IntegrationTests.Features.Invoices.InvoiceTests.Bills (12ms)")]
    [InlineData("\u001b[31mfailed\u001b[m Demo.IntegrationTests.Features.Invoices.InvoiceTests.Bills\u001b[90m (12ms)\u001b[m")]
    [InlineData("échec Demo.IntegrationTests.Features.Invoices.InvoiceTests.Bills(amount: 12) (1m 02s 120ms)")]
    [InlineData("失敗 Demo.IntegrationTests.Features.Invoices.InvoiceTests.Bills (9s 111ms)")]
    public void A_test_that_failed_before_the_run_was_stopped_refuses_the_end(string line)
    {
        var (exitCode, _, error) = Stop(new FakeRunner().Stopping(IntegrationTests, line + "\n  Expected 1 but was 2 (3ms)"));

        exitCode.ShouldBe(2);
        error.ShouldContain(line);
        error.ShouldContain("error: 1 integration test failed before the run was stopped at the limit of the end of a turn, 60 s (endOfTurn.maxSeconds of hardslice.json)");
        Directory.EnumerateFiles(_hook.State, "deferred-*.txt").ShouldBeEmpty();
    }

    // At the limit, the agent may finish, the message names the modules and the command, and nothing is recorded as passed.
    [Fact]
    public void Tests_stopped_at_the_limit_let_the_agent_finish_and_are_never_recorded_as_passed()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        var passed = File.ReadAllText(Directory.EnumerateFiles(_hook.State, "passed-*.txt").ShouldHaveSingleItem());
        _hook.Solution.Write(Bookings, "// changed by the agent\n");

        const string lines = """
            Running tests from /home/dev/Demo/tests/Demo.IntegrationTests/bin/Debug/net10.0/Demo.IntegrationTests.dll (net10.0|x64)
            skipped Demo.IntegrationTests.Features.Invoices.InvoiceTests.Bills_later
              later
            /home/dev/Demo/tests/Demo.IntegrationTests/bin/Debug/net10.0/Demo.IntegrationTests.dll (net10.0|x64) passed (14s 606ms)
            """;
        const string message = "The build, the unit tests and the architecture tests passed. The integration tests of modules Bookings, Rooms and those outside every module were stopped before their end: " + Limited;
        Message(Stop(new FakeRunner().Stopping(IntegrationTests, lines))).ShouldBe("HardSlice: " + message);

        File.ReadAllText(Directory.EnumerateFiles(_hook.State, "passed-*.txt").ShouldHaveSingleItem()).ShouldBe(passed);
        Directory.EnumerateFiles(_hook.State, "targeted-*.txt").ShouldBeEmpty();

        // A turn that changes nothing does not run the same steps again, and says again what did not run. The commit runs everything.
        var unchanged = new FakeRunner();
        Message(Stop(unchanged)).ShouldBe("HardSlice: nothing that the check reads changed since it last ran. " + message);
        unchanged.Commands.ShouldBeEmpty();
        var commit = new FakeRunner();
        _hook.Check(commit, "--commit").ExitCode.ShouldBe(0);
        commit.Commands.ShouldContain(IntegrationTests);
        commit.Limits.ShouldBeEmpty();
        Message(Stop(new FakeRunner())).ShouldBe(PassedCheck.NothingChanged);
    }

    // The full check that fails on the same files, by hand or in the pre-commit hook, makes the tool forget what it had left out.
    [Fact]
    public void A_full_check_that_fails_forgets_the_check_that_left_tests_out()
    {
        Stop(new FakeRunner().Stopping(IntegrationTests)).ExitCode.ShouldBe(0);
        _hook.Check(new FakeRunner().Failing(IntegrationTests, 2)).ExitCode.ShouldBe(1);

        var runner = new FakeRunner();
        Stop(runner).ExitCode.ShouldBe(0);

        runner.Commands.ShouldContain(FullBuild);
    }

    [Fact]
    public void A_limit_of_0_runs_no_integration_test_and_needs_no_container_runtime()
    {
        Limit("0");
        _hook.Solution.Write("tests/Demo.IntegrationTests/Features/Bookings/BookingTests.cs", "namespace Demo.IntegrationTests.Features.Bookings;\n");
        var runner = new FakeRunner().Failing(ContainerRuntime, 1);

        Message(Stop(runner)).ShouldBe(
            "HardSlice: The build, the unit tests and the architecture tests passed. The integration tests of modules Bookings, Invoices and those outside every module did not run: "
            + "endOfTurn.maxSeconds of hardslice.json is 0. Run scripts/check.sh to run them. The full check runs in CI.");

        runner.Commands.ShouldContain(UnitTests);
        runner.Commands.ShouldContain(ArchitectureTests);
        runner.Commands.ShouldNotContain(ContainerRuntime);
        runner.Commands.ShouldNotContain(command => command.StartsWith(IntegrationTests, StringComparison.Ordinal));
    }

    [Fact]
    public void Unlimited_always_runs_the_planned_tests_to_their_end()
    {
        Limit("\"unlimited\"");
        Measure(null, 1000, ("Bookings", 1000));
        var runner = new FakeRunner();

        Message(Stop(runner)).ShouldBe("HardSlice: the check passed.");

        runner.Commands.ShouldContain(IntegrationTests);
        runner.Limits.ShouldBeEmpty();
    }

    // The planned tests are those of Bookings and of Rooms, which reads it: those of Rooms do not fit, then neither do.
    [Theory]
    [InlineData(10, 20, "Bookings, Rooms", null)]
    [InlineData(10, 200, "Bookings", "The build, the unit tests, the architecture tests and the integration tests of module Bookings passed. The integration tests of module Rooms did not run: ")]
    [InlineData(100, 20, null, "The build, the unit tests and the architecture tests passed. The integration tests of modules Bookings, Rooms and those outside every module did not run: ")]
    public void Tests_known_not_to_fit_give_way_to_those_of_the_modules_changed_then_to_none(int bookings, int rooms, string? tested, string? message)
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        Measure(null, 5, ("Bookings", bookings), ("Rooms", rooms), ("Invoices", 500));
        _hook.Solution.Write(Bookings, "// changed by the agent\n");

        var runner = new FakeRunner();
        Message(Stop(runner)).ShouldBe(message is null ? "HardSlice: targeted check passed for modules Bookings, Rooms. The full check runs in CI." : $"HardSlice: {message}{Limited}");

        runner.Commands.Where(command => command.StartsWith(IntegrationTests, StringComparison.Ordinal))
            .ShouldBe(tested is null ? [] : [$"{IntegrationTests} --filter-query {Query(tested)} --ignore-exit-code 8"]);
        Directory.EnumerateFiles(_hook.State, "targeted-*.txt").Count().ShouldBe(message is null ? 1 : 0);
    }

    // A slice and its migration plan every integration test: past the limit, those of the module of the slice still run. Without a full
    // check that passed, git tells which modules changed.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_full_check_that_does_not_fit_runs_the_tests_of_the_modules_changed(bool passedBefore)
    {
        if (passedBefore)
            Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        Measure(null, 5, ("Bookings", 10), ("Invoices", 500));
        _hook.Solution.Write(Bookings, "// changed by the agent\n");
        _hook.Solution.Write("src/Demo/Shared/Persistence/Migrations/20261217_AddBookings.cs", "namespace Demo.Shared.Persistence.Migrations;\n");

        var runner = new FakeRunner();
        Message(Stop(runner)).ShouldBe(
            "HardSlice: The build, the unit tests, the architecture tests and the integration tests of module Bookings passed. The integration tests of module Invoices did not run: " + Limited);

        runner.Commands.ShouldContain($"{IntegrationTests} --filter-query {Query("Bookings")} --ignore-exit-code 8");
        runner.Commands.ShouldNotContain(IntegrationTests);
    }

    // Tests stopped once would be stopped again: those of the modules changed run instead, and these always start, so that one slow run
    // never leaves them out for good.
    [Fact]
    public void Tests_stopped_at_the_limit_give_way_to_those_of_the_modules_changed_the_next_time()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write(Bookings, "// changed by the agent\n");
        Stop(new FakeRunner().Stopping(IntegrationTests)).ExitCode.ShouldBe(0);

        for (var turn = 0; turn < 2; turn++)
        {
            _hook.Solution.Write(Bookings, $"// changed again by the agent, {turn}\n");
            var runner = new FakeRunner().Stopping(IntegrationTests);
            Stop(runner).ExitCode.ShouldBe(0);
            runner.Commands.ShouldContain($"{IntegrationTests} --filter-query {Query("Bookings")} --ignore-exit-code 8");
        }
    }

    // Any check that passes measures the modules, here the one run by hand, from the report of xUnit v3 that it asks for.
    [Fact]
    public void A_check_that_passes_measures_the_integration_tests_of_each_module()
    {
        BringXunit();
        var runner = new FakeRunner();
        runner.After(IntegrationTests, () => WriteReport(runner.Commands[^1]));
        _hook.Check(runner).ExitCode.ShouldBe(0);

        var command = runner.Commands.Single(command => command.StartsWith(IntegrationTests, StringComparison.Ordinal));
        command.ShouldStartWith($"{IntegrationTests} --report-xunit-trx --report-xunit-trx-filename hardslice-durations.trx --results-directory ");
        Directory.Exists(ResultsDirectory(command)).ShouldBeFalse();
        File.ReadAllLines(Directory.EnumerateFiles(_hook.State, "durations-*.txt").ShouldHaveSingleItem())
            .Select(line => line.Split(' ')).Where(line => line[0] == "module").Select(line => line[2]).ShouldBe(["-", "Bookings", "Rooms"]);
    }

    // The same option given twice fails the tests: a project that sets its own arguments keeps its command, without a measure.
    [Fact]
    public void A_project_with_its_own_arguments_of_its_tests_is_not_measured()
    {
        BringXunit();
        _hook.Solution.Write("tests/Directory.Build.props", "<Project><PropertyGroup><TestingPlatformCommandLineArguments>--report-xunit-trx</TestingPlatformCommandLineArguments></PropertyGroup></Project>");
        var runner = new FakeRunner();

        _hook.Check(runner).ExitCode.ShouldBe(0);

        runner.Commands.ShouldContain(IntegrationTests);
    }

    // The time between the first and the last test is shared out by the durations of each module, the rest is the start of the run.
    [Fact]
    public void The_report_shares_the_time_of_the_run_between_the_modules()
    {
        var report = Path.Combine(_hook.State, "report.trx");
        File.WriteAllText(report, Report);

        var run = TestDurations.Read(report, "Demo", TimeSpan.FromSeconds(18)).ShouldNotBeNull();

        run.Start.ShouldBe(TimeSpan.FromSeconds(8));
        run.Modules.ToDictionary(module => module.Key, module => Math.Round(module.Value.TotalSeconds, 3))
            .ShouldBe(new Dictionary<string, double> { ["Bookings"] = 5, ["Rooms"] = 2.5, ["-"] = 2.5 }, ignoreOrder: true);
        File.WriteAllText(report, "<TestRun>");
        TestDurations.Read(report, "Demo", TimeSpan.FromSeconds(18)).ShouldBeNull();
    }

    [Fact]
    public void A_run_of_some_modules_keeps_the_measure_of_the_others_and_clears_what_was_stopped()
    {
        var durations = Measure(null, 5, ("Bookings", 10), ("Rooms", 20));
        durations.KeepStopped(["Bookings"], TimeSpan.FromSeconds(30));
        durations.KeepStopped(null, TimeSpan.FromSeconds(30));
        Measure(["Bookings"], 6, ("Bookings", 12), ("-", 1));

        durations.AtLeast(["Bookings"]).ShouldBe(TimeSpan.FromSeconds(19));
        durations.AtLeast(null).ShouldBe(TimeSpan.FromSeconds(39));
        durations.WereStopped(["Bookings", "Rooms"], TimeSpan.FromSeconds(30)).ShouldBeFalse();
        durations.WereStopped(null, TimeSpan.FromSeconds(30)).ShouldBeTrue();
        durations.WereStopped(null, TimeSpan.FromSeconds(40)).ShouldBeFalse();
    }

    // The other steps took the whole limit: no integration test starts, even without a measure.
    [Fact]
    public void Nothing_is_left_to_the_integration_tests_after_steps_that_took_the_whole_limit()
    {
        var clock = new Clock();
        var budget = new EndOfTurnBudget(TimeSpan.FromSeconds(60), new TestDurations(null), ["Bookings"], clock.GetTimestamp(), clock);
        budget.Choose(null, ["Bookings", "Rooms"]).ShouldBe((true, null));

        clock.Seconds = 60;

        budget.Choose(null, ["Bookings", "Rooms"]).Run.ShouldBeFalse();
    }

    [Fact]
    public void Changed_holds_in_the_same_limit_and_exits_with_0()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write(Bookings, "// changed by the agent\n");

        var (exitCode, output, error) = _hook.Check(new FakeRunner().Stopping(IntegrationTests), "--changed");

        exitCode.ShouldBe(0, error);
        output.ShouldEndWith(
            "==> The build, the unit tests and the architecture tests passed. The integration tests of modules Bookings, Rooms and those outside every module were stopped before their end: "
            + Limited.Replace(" The full", $"{Environment.NewLine}==> The full", StringComparison.Ordinal) + Environment.NewLine);
        var end = new FakeRunner();
        Message(Stop(end)).ShouldStartWith("HardSlice: nothing that the check reads changed since it last ran. The build, ");
        end.Commands.ShouldBeEmpty();
    }

    [Fact]
    public void Outside_git_the_limit_holds_too()
    {
        using var outside = new HookHarness();

        var (exitCode, output, _) = outside.Run("claude", "Stop", outside.Payload("claude/Stop.json"), new FakeRunner().Stopping(IntegrationTests));

        exitCode.ShouldBe(0);
        output.ShouldContain("The integration tests were stopped before their end");
    }

    private void Limit(string value) =>
        _hook.Solution.Write("hardslice.json", $$"""{ "version": 1, "endOfTurn": { "maxSeconds": {{value}} } }""");

    private TestDurations Measure(IReadOnlyList<string>? modules, int start, params (string Name, int Seconds)[] run)
    {
        var durations = new PassedCheck(new ProcessRunner(_ => null), _hook.State, _hook.Root).Durations;
        durations.Keep(modules, new TestDurations.Run(TimeSpan.FromSeconds(start), run.ToDictionary(module => module.Name, module => TimeSpan.FromSeconds(module.Seconds))));
        return durations;
    }

    private void BringXunit() =>
        _hook.Solution.WriteAssets("tests/Demo.IntegrationTests/Demo.IntegrationTests.csproj",
            TemporarySolution.Assets().Replace("\"libraries\": {", "\"libraries\": { \"xunit.v3.core.mtp-v2/4.0.2\": { \"type\": \"package\" },", StringComparison.Ordinal));

    private static string ResultsDirectory(string command) => command[(command.IndexOf("--results-directory ", StringComparison.Ordinal) + "--results-directory ".Length)..];

    private static void WriteReport(string command) =>
        File.WriteAllText(Path.Combine(ResultsDirectory(command), "hardslice-durations.trx"), Report);

    // As xUnit v3 4.0.2 writes it, its other attributes left out: 10 s between the first and the last test, 40 s of tests in parallel.
    private const string Report = """
        <?xml version="1.0" encoding="utf-8"?>
        <TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
          <Results>
            <UnitTestResult testId="1" testName="Confirms a booking" outcome="Passed" duration="00:00:20.0000000" startTime="2026-12-17T09:14:25.0000000+00:00" endTime="2026-12-17T09:14:35.0000000+00:00" />
            <UnitTestResult testId="2" testName="Lists" outcome="Passed" duration="00:00:10.0000000" startTime="2026-12-17T09:14:26.0000000+00:00" endTime="2026-12-17T09:14:30.0000000+00:00" />
            <UnitTestResult testId="3" testName="Migrates" outcome="Passed" duration="00:00:07.0000000" startTime="2026-12-17T09:14:26.0000000+00:00" endTime="2026-12-17T09:14:30.0000000+00:00" />
            <UnitTestResult testId="4" testName="Counts" outcome="Passed" duration="00:00:03.0000000" startTime="2026-12-17T09:14:26.0000000+00:00" endTime="2026-12-17T09:14:30.0000000+00:00" />
          </Results>
          <TestDefinitions>
            <UnitTest name="Confirms a booking" id="1"><TestMethod className="Demo.IntegrationTests.Features.Bookings.ConfirmBooking.ConfirmBookingTests" name="Confirms" /></UnitTest>
            <UnitTest name="Lists" id="2"><TestMethod className="Demo.IntegrationTests.Features.Rooms.RoomsTests" name="Lists" /></UnitTest>
            <UnitTest name="Migrates" id="3"><TestMethod className="Demo.IntegrationTests.Shared.Persistence.MigrationsTests" name="Migrates" /></UnitTest>
            <UnitTest name="Counts" id="4"><TestMethod className="Demo.IntegrationTests.Features.FeaturesTests" name="Counts" /></UnitTest>
          </TestDefinitions>
        </TestRun>
        """;

    private static string Query(string modules) => new ModuleScope([], modules.Split(", ")).IntegrationTestsQuery("Demo");

    private static string Message((int ExitCode, string Output, string Error) stop)
    {
        stop.ExitCode.ShouldBe(0, stop.Error);
        return JsonNode.Parse(stop.Output)!["systemMessage"]!.GetValue<string>();
    }

    private (int ExitCode, string Output, string Error) Stop(FakeRunner runner) =>
        _hook.Run("claude", "Stop", _hook.Payload("claude/Stop.json"), runner);

    private sealed class Clock : TimeProvider
    {
        public int Seconds { get; set; }

        public override long TimestampFrequency => 1;

        public override long GetTimestamp() => Seconds;
    }
}
