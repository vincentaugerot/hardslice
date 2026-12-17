using System.Text.Json.Nodes;
using static HardSlice.Tool.Tests.HookHarness;

namespace HardSlice.Tool.Tests;

// What the check runs before an agent hands back, by the hook or by check --changed. PB-176: endOfTurn.level of hardslice.json, light
// for the build and the markers alone, standard by default, strict for every planned test to its end. PB-174: at the level standard, the
// check holds in endOfTurn.maxSeconds, 60 s by default. Every step but the integration tests always runs: these run when they fit in
// what is left, without those outside every module first, then reduced to the modules changed, then left to the full check, and the
// user reads which ones did not run. The solution is the one of HookHarness.WithModules.
public sealed class EndOfTurnTests : IDisposable
{
    private const string UnitTests = "dotnet test --project tests/Demo.Tests/Demo.Tests.csproj --no-build";
    private const string ArchitectureTests = "dotnet test --project tests/Demo.ArchitectureTests/Demo.ArchitectureTests.csproj --no-build";
    private const string IntegrationTests = "dotnet test --project tests/Demo.IntegrationTests/Demo.IntegrationTests.csproj --no-build";
    private const string ContainerRuntime = "docker info";
    private const string LightLevel = "\"level\": \"light\"";
    private const string StrictLevel = "\"level\": \"strict\"";
    private const string Bookings = "src/Demo/Features/Bookings/BookingsModule.cs";
    private const string Limited = "the end of a turn is at the level standard, limited to 60 s (endOfTurn of hardslice.json). Run scripts/check.sh to run them. The full check runs in CI.";
    private const string Light = "The build with its rules passed, and no TODO(hardslice): marker is left. The tests did not run: the end of a turn is at the level light (endOfTurn.level of hardslice.json). Run scripts/check.sh to run them. The full check runs in CI.";

    private readonly HookHarness _hook = WithModules();

    public void Dispose() => _hook.Dispose();

    [Theory]
    [InlineData("""{ "version": 1 }""", "standard", 60)]
    [InlineData("""{ "version": 1, "endOfTurn": { } }""", "standard", 60)]
    [InlineData("""{ "version": 1, "endOfTurn": { "level": "standard" } }""", "standard", 60)]
    [InlineData("""{ "version": 1, "endOfTurn": { "level": "standard", "maxSeconds": 45 } }""", "standard", 45)]
    [InlineData("""{ "version": 1, /* comment */ "endOfTurn": { "maxSeconds": 90 } }""", "standard", 90)]
    [InlineData("""{ "version": 1, "endOfTurn": { "maxSeconds": 0 } }""", "standard", 0)]
    [InlineData("""{ "version": 1, "endOfTurn": { "maxSeconds": 2147483647 } }""", "standard", 86400)]
    [InlineData("""{ "version": 1, "endOfTurn": { "level": "light" } }""", "light", null)]
    [InlineData("""{ "version": 1, "endOfTurn": { "level": "strict" } }""", "strict", null)]
    // The build reports these (HS900).
    [InlineData("""{ "version": 1, """, "standard", 60)]
    [InlineData("""[]""", "standard", 60)]
    [InlineData("""{ "version": 2, "endOfTurn": { "level": "later" } }""", "standard", 60)]
    [InlineData(null, "standard", 60)]
    public void The_level_is_standard_and_its_limit_60_seconds_unless_hardslice_json_says_otherwise(string? settings, string level, int? seconds)
    {
        if (settings is null)
            File.Delete(Path.Combine(_hook.Root, "hardslice.json"));
        else
            _hook.Solution.Write("hardslice.json", settings);

        var (read, problem) = EndOfTurn.Read(_hook.Root);

        problem.ShouldBeNull();
        read!.LevelName.ShouldBe(level);
        read.Limit.ShouldBe(seconds is { } limit ? TimeSpan.FromSeconds(limit) : null);
    }

    // PB-176: at the level light, the architecture tests that validate the file do not run: the tool says it, to the agent once, since only
    // a maintainer changes the file, and in the check that the maintainer then runs.
    [Theory]
    [InlineData("""{ "level": "fast" }""", "'endOfTurn.level' is \"fast\", not \"light\", \"standard\" or \"strict\"")]
    [InlineData("""{ "level": "Light" }""", "'endOfTurn.level' is \"Light\", not \"light\", \"standard\" or \"strict\"")]
    [InlineData("""{ "level": 1 }""", "'endOfTurn.level' is 1, not \"light\", \"standard\" or \"strict\"")]
    [InlineData("""{ "level": "light", "maxSeconds": 60 }""", "'endOfTurn.maxSeconds' is set at the level \"light\", which has no limit: keep it at the level \"standard\" only")]
    [InlineData("""{ "level": "strict", "maxSeconds": 0 }""", "'endOfTurn.maxSeconds' is set at the level \"strict\", which has no limit")]
    [InlineData("""{ "maxSeconds": "unlimited" }""", "'endOfTurn.maxSeconds' is \"unlimited\", not a whole number of seconds such as 60, or 0")]
    [InlineData("""{ "maxSeconds": -1 }""", "'endOfTurn.maxSeconds' is -1, not a whole number of seconds")]
    [InlineData("""{ "maxSeconds": 1.5 }""", "'endOfTurn.maxSeconds' is 1.5, not a whole number of seconds")]
    [InlineData("""{ "level": "light", "seconds": 60 }""", "'endOfTurn' has an unknown key 'seconds': its keys are 'level' and 'maxSeconds'")]
    [InlineData(""" "light" """, "'endOfTurn' is \"light\", not a JSON object")]
    public void Settings_that_cannot_be_followed_stop_the_check_before_the_build(string endOfTurn, string problem)
    {
        _hook.Solution.Write("hardslice.json", $$"""{ "version": 1, "endOfTurn": {{endOfTurn}} }""");

        foreach (var arguments in new string[][] { [], ["--changed"], ["--commit"] })
        {
            var check = new FakeRunner();
            var (code, _, refusal) = _hook.Check(check, arguments);
            code.ShouldBe(1);
            refusal.ShouldStartWith("error: hardslice.json: " + problem);
            refusal.ShouldContain("Fix: a maintainer, since hardslice.json is protected");
            refusal.ShouldContain("Doc: https://");
            check.Commands.ShouldBeEmpty();
        }

        var runner = new FakeRunner();
        var (exitCode, _, error) = Stop(runner);
        exitCode.ShouldBe(2);
        error.ShouldContain("the check stops before the build on a protected HardSlice file");
        error.ShouldContain(problem);
        runner.Commands.ShouldBeEmpty();
        Message(Stop(new FakeRunner())).ShouldStartWith("HardSlice: the check stops on a protected HardSlice file");
    }

    public static TheoryData<string, string, string> FailuresOfAlwaysRunSteps()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var settings in new[] { LightLevel, StrictLevel, "\"level\": \"standard\"", "\"maxSeconds\": 0" })
        {
            data.Add(settings, FullBuild, Hs010);
            data.Add(settings, FullBuild, "/home/dev/Demo/src/Demo/Program.cs(1,1): error CS0103: The name 'app' does not exist in the current context");
            data.Add(settings, "", "src/Demo/Features/Bookings/BookingsModule.cs:1: // TODO(hardslice): finish it.");
            if (settings == LightLevel)
                continue;

            data.Add(settings, UnitTests, "failed Demo.Tests.Domain.Bookings.BookingTests.Confirms (3ms)");
            data.Add(settings, ArchitectureTests, "failed Demo.ArchitectureTests.SharedTests.HS017 (3ms)");
        }

        return data;
    }

    // Whatever the level and the limit, a rule, the compiler and a marker left keep the agent working, as do a unit test and an
    // architecture test but at the level light.
    [Theory]
    [MemberData(nameof(FailuresOfAlwaysRunSteps))]
    public void The_steps_that_always_run_refuse_the_end_at_every_level(string settings, string failing, string failure)
    {
        Settings(settings);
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
    public void Without_a_measure_the_integration_tests_start_with_the_time_left_but_the_one_to_stop_them()
    {
        var runner = new FakeRunner();
        Message(Stop(runner)).ShouldBe("HardSlice: the check passed.");

        runner.Commands.ShouldContain(IntegrationTests);
        runner.Limits.ShouldHaveSingleItem().ShouldBeInRange(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(57));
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
        const string message = "The build, the unit tests and the architecture tests passed. The integration tests of modules Bookings, Invoices, Rooms and those outside every module did not run to their end: " + Limited;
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
        Settings("\"maxSeconds\": 0");
        _hook.Solution.Write("tests/Demo.IntegrationTests/Features/Bookings/BookingTests.cs", "namespace Demo.IntegrationTests.Features.Bookings;\n");
        var runner = new FakeRunner().Failing(ContainerRuntime, 1);

        Message(Stop(runner)).ShouldBe(
            "HardSlice: The build, the unit tests and the architecture tests passed. The integration tests of modules Bookings, Invoices and those outside every module did not run: "
            + "the end of a turn is at the level standard, with endOfTurn.maxSeconds of hardslice.json at 0. Run scripts/check.sh to run them. The full check runs in CI.");

        runner.Commands.ShouldContain(UnitTests);
        runner.Commands.ShouldContain(ArchitectureTests);
        runner.Commands.ShouldNotContain(ContainerRuntime);
        runner.Commands.ShouldNotContain(command => command.StartsWith(IntegrationTests, StringComparison.Ordinal));
    }

    // PB-176: the level strict runs what the end of a turn ran before PB-174, whatever the tests last: the full check, then the targeted one.
    [Fact]
    public void Strict_always_runs_the_planned_tests_to_their_end()
    {
        Settings(StrictLevel);
        Measure(null, 1000, ("Bookings", 1000));
        var runner = new FakeRunner();
        Message(Stop(runner)).ShouldBe("HardSlice: the check passed.");
        runner.Commands.ShouldContain(IntegrationTests);
        runner.Limits.ShouldBeEmpty();

        _hook.Solution.Write(Bookings, "// changed by the agent\n");
        var targeted = new FakeRunner();
        Message(Stop(targeted)).ShouldBe(
            "HardSlice: targeted check passed for modules Bookings, Rooms, at the level strict of the end of a turn. "
            + "The integration tests of the other modules did not run. Run scripts/check.sh to run them. The full check runs in CI.");
        targeted.Commands.ShouldContain($"{IntegrationTests} --filter-query {Query("Bookings, Rooms", outside: true)} --ignore-exit-code 8");
        targeted.Limits.ShouldBeEmpty();
    }

    // PB-176: the level light builds and looks for the markers: no test, so no container runtime, by the hook and by check --changed alike.
    [Fact]
    public void Light_runs_no_test_and_never_asks_for_the_container_runtime()
    {
        Settings(LightLevel);
        var runner = new FakeRunner().Failing(ContainerRuntime, 1);
        Message(Stop(runner)).ShouldBe("HardSlice: " + Light);
        runner.Commands.ShouldBe([FullBuild]);

        var unchanged = new FakeRunner();
        Message(Stop(unchanged)).ShouldBe("HardSlice: nothing that the check reads changed since it last ran. " + Light);
        unchanged.Commands.ShouldBeEmpty();

        _hook.Solution.Write(Bookings, "// changed by the agent\n");
        var changed = new FakeRunner();
        var (exitCode, output, error) = _hook.Check(changed, "--changed");
        exitCode.ShouldBe(0, error);
        changed.Commands.ShouldBe(runner.Commands);
        output.ShouldStartWith(Cli.ChangedRunsNoTest + Environment.NewLine);
        output.ShouldEndWith($"==> {Light.Replace(" The full", $"{Environment.NewLine}==> The full", StringComparison.Ordinal)}{Environment.NewLine}");
        Message(Stop(new FakeRunner())).ShouldStartWith(PassedCheck.NothingChangedSinceDeferred);
    }

    // The check without argument, the one of the commit and the one of CI stay full at the level light, whose own check never counts for
    // them, and the end of a turn then has nothing to run.
    [Theory]
    [InlineData(LightLevel)]
    [InlineData("\"maxSeconds\": 0")]
    public void The_check_of_a_lower_level_never_counts_as_the_full_check(string settings)
    {
        Settings(settings);
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        Directory.EnumerateFiles(_hook.State, "passed-*.txt").ShouldBeEmpty();
        Directory.EnumerateFiles(_hook.State, "targeted-*.txt").ShouldBeEmpty();

        var commit = new FakeRunner();
        _hook.Check(commit, "--commit").ExitCode.ShouldBe(0);

        string[] steps = [FullBuild, UnitTests, ArchitectureTests, ContainerRuntime, IntegrationTests];
        steps.Except(commit.Commands).ShouldBeEmpty();
        commit.Limits.ShouldBeEmpty();
        Message(Stop(new FakeRunner())).ShouldBe(PassedCheck.NothingChanged);
    }

    // A maintainer who raises the level gets what the last check left out, without any other change, even where git ignores hardslice.json.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_higher_level_runs_what_the_last_check_left_out(bool ignored)
    {
        if (ignored)
            IgnoreSettings();

        Settings(LightLevel);
        Message(Stop(new FakeRunner())).ShouldContain("at the level light");

        Settings("\"maxSeconds\": 0");
        var standard = new FakeRunner();
        Message(Stop(standard)).ShouldContain("at the level standard");
        standard.Commands.ShouldContain(UnitTests);

        Settings(StrictLevel);
        var strict = new FakeRunner();
        Message(Stop(strict)).ShouldBe("HardSlice: the check passed.");
        strict.Commands.ShouldContain(IntegrationTests);
    }

    // Settings that can no longer be followed stop the next check even after one that passed, full or targeted, and even where git
    // ignores hardslice.json: no record of a check that passed answers for them.
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Invalid_settings_stop_the_check_after_one_that_passed(bool ignored, bool targeted)
    {
        if (ignored)
            IgnoreSettings();
        Settings(StrictLevel);
        Message(Stop(new FakeRunner())).ShouldBe("HardSlice: the check passed.");
        if (targeted)
        {
            _hook.Solution.Write(Bookings, "// changed by the agent\n");
            Message(Stop(new FakeRunner())).ShouldStartWith("HardSlice: targeted check passed for modules Bookings, Rooms");
        }

        Settings("\"level\": \"fast\"");

        foreach (var mode in new[] { "--changed", "--commit" })
        {
            var check = new FakeRunner();
            var (code, _, refusal) = _hook.Check(check, mode);
            code.ShouldBe(1, mode);
            refusal.ShouldStartWith("error: hardslice.json: 'endOfTurn.level' is \"fast\"");
            check.Commands.ShouldBeEmpty();

            // A check that fails forgets the one that passed: pass it again, for the next mode to find its record.
            Settings(StrictLevel);
            _hook.Check(new FakeRunner()).ExitCode.ShouldBe(0);
            if (targeted)
            {
                _hook.Solution.Write(Bookings, $"// changed again by the agent, {mode}\n");
                _hook.Check(new FakeRunner(), "--changed").ExitCode.ShouldBe(0);
            }

            Settings("\"level\": \"fast\"");
        }

        var (exitCode, _, error) = Stop(new FakeRunner());
        exitCode.ShouldBe(2);
        error.ShouldContain("'endOfTurn.level' is \"fast\"");
    }

    // The planned tests are those of Bookings, of Rooms, which reads it, and those outside every module. PB-176: past the limit, these are
    // left out first, then those of Rooms, then all of them. The message also names Invoices, which the targeted check never planned.
    [Theory]
    [InlineData(10, 10, 10, "Bookings, Rooms", true, null)]
    [InlineData(10, 10, 100, "Bookings, Rooms", false, "The build, the unit tests, the architecture tests and the integration tests of modules Bookings, Rooms passed. The integration tests of module Invoices and those outside every module did not run: ")]
    [InlineData(10, 200, 10, "Bookings", false, "The build, the unit tests, the architecture tests and the integration tests of module Bookings passed. The integration tests of modules Invoices, Rooms and those outside every module did not run: ")]
    [InlineData(100, 10, 10, null, false, "The build, the unit tests and the architecture tests passed. The integration tests of modules Bookings, Invoices, Rooms and those outside every module did not run: ")]
    public void Tests_known_not_to_fit_leave_out_those_outside_every_module_then_the_readers_then_all(int bookings, int rooms, int outside, string? tested, bool withOutside, string? message)
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        Measure(null, 5, ("Bookings", bookings), ("Rooms", rooms), ("Invoices", 500), ("-", outside));
        _hook.Solution.Write(Bookings, "// changed by the agent\n");

        var runner = new FakeRunner();
        Message(Stop(runner)).ShouldBe(message is null
            ? "HardSlice: targeted check passed for modules Bookings, Rooms, at the level standard of the end of a turn. The integration tests of the other modules did not run. Run scripts/check.sh to run them. The full check runs in CI."
            : $"HardSlice: {message}{Limited}");

        IntegrationRuns(runner).ShouldBe(tested is null ? [] : [$"{IntegrationTests} --filter-query {Query(tested, withOutside)} --ignore-exit-code 8"]);
        runner.Commands.Contains(ContainerRuntime).ShouldBe(tested is not null);
        Directory.EnumerateFiles(_hook.State, "targeted-*.txt").Count().ShouldBe(message is null ? 1 : 0);
    }

    // An integration test of the module changed that fails keeps the agent working, even when those outside every module do not fit.
    [Fact]
    public void A_failed_test_of_a_module_changed_refuses_the_end_without_the_tests_outside_every_module()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        Measure(null, 5, ("Bookings", 10), ("Rooms", 10), ("-", 100));
        _hook.Solution.Write(Bookings, "// changed by the agent\n");

        var (exitCode, _, error) = Stop(new FakeRunner().Failing(IntegrationTests, 2, "failed Demo.IntegrationTests.Features.Rooms.RoomsTests.Lists (20ms)"));

        exitCode.ShouldBe(2);
        error.ShouldContain("RoomsTests.Lists");
        error.ShouldContain("==> Running the integration tests of modules Bookings, Rooms" + Environment.NewLine);
    }

    // A slice and its migration plan every integration test: past the limit, those of the module of the slice and of its readers still
    // run. Without a full check that passed, git tells which modules changed.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_full_check_that_does_not_fit_runs_the_tests_of_the_modules_changed_and_of_their_readers(bool passedBefore)
    {
        if (passedBefore)
            Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        Measure(null, 5, ("Bookings", 10), ("Invoices", 500));
        _hook.Solution.Write(Bookings, "// changed by the agent\n");
        _hook.Solution.Write("src/Demo/Shared/Persistence/Migrations/20261217_AddBookings.cs", "namespace Demo.Shared.Persistence.Migrations;\n");

        var runner = new FakeRunner();
        Message(Stop(runner)).ShouldBe(
            "HardSlice: The build, the unit tests, the architecture tests and the integration tests of modules Bookings, Rooms passed. The integration tests of module Invoices and those outside every module did not run: " + Limited);

        IntegrationRuns(runner).ShouldBe([$"{IntegrationTests} --filter-query {Query("Bookings, Rooms")} --ignore-exit-code 8"]);
    }

    // A change of Shared/ plans every test: those of every module still run when those outside them alone do not fit.
    [Fact]
    public void A_full_check_whose_tests_outside_every_module_do_not_fit_runs_those_of_every_module()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        Measure(null, 5, ("Invoices", 10), ("-", 500));
        _hook.Solution.Write("src/Demo/Shared/Http/Problems.cs", "// changed by the agent\n");

        var runner = new FakeRunner();
        Message(Stop(runner)).ShouldBe(
            "HardSlice: The build, the unit tests, the architecture tests and the integration tests of module Invoices passed. The integration tests outside every module did not run: " + Limited);

        IntegrationRuns(runner).ShouldBe([$"{IntegrationTests} --filter-query {Query("Invoices")} --ignore-exit-code 8"]);
    }

    // PB-176: the cold state of PB-175, no full check passed and nothing measured, took the whole limit at each end of a turn without a
    // verdict. Every test starts once, then those of the modules changed and of their readers, whose measure tells whether every test
    // is worth starting again: not on a large application, and on a small one, whose first run downloaded the image, at once.
    [Theory]
    [InlineData(20, false)]
    [InlineData(2, true)]
    public void Tests_stopped_in_the_cold_state_give_way_to_those_of_the_modules_changed_and_of_their_readers(int seconds, bool every)
    {
        _hook.Solution.Write(Bookings, "// changed by the agent\n");
        var first = new FakeRunner().Stopping(IntegrationTests);
        Message(Stop(first)).ShouldContain("did not run to their end");
        IntegrationRuns(first).ShouldBe([IntegrationTests]);

        _hook.Solution.Write(Bookings, "// changed again by the agent\n");
        var second = new FakeRunner();
        Message(Stop(second)).ShouldStartWith("HardSlice: The build, the unit tests, the architecture tests and the integration tests of modules Bookings, Rooms passed.");
        var readers = $"{IntegrationTests} --filter-query {Query("Bookings, Rooms")} --ignore-exit-code 8";
        IntegrationRuns(second).ShouldBe([readers]);
        Measure(new ModuleScope(["Bookings"], ["Bookings", "Rooms"], OutsideModules: false), 10, ("Bookings", seconds), ("Rooms", seconds));

        _hook.Solution.Write(Bookings, "// changed a third time by the agent\n");
        var third = new FakeRunner();
        Stop(third).ExitCode.ShouldBe(0);
        IntegrationRuns(third).ShouldBe([every ? IntegrationTests : readers]);
    }

    // Tests stopped at the limit never take as much time for nothing at each end of a turn. The smallest ones start once more, since the
    // first run may have waited for the image of the database, then none does, unless more time is left or a day passed.
    [Fact]
    public void Tests_stopped_at_the_limit_give_way_to_fewer_tests_then_to_none_for_a_day()
    {
        var clock = new Clock { Seconds = 1_000_000 };
        var durations = new TestDurations(Path.Combine(_hook.State, "durations.txt"), clock);
        var planned = new ModuleScope(["Bookings"], ["Bookings", "Rooms"]);
        (bool Run, ModuleScope? Scope) Choose(int limit = 60) =>
            new EndOfTurnBudget(TimeSpan.FromSeconds(limit), durations, planned, clock.GetTimestamp(), clock).Choose(planned, ["Bookings", "Invoices", "Rooms"]);

        var started = new List<string>();
        while (started.Count < 10 && Choose() is (true, { } scope))
        {
            started.Add(scope.IntegrationTestsQuery("Demo"));
            durations.KeepStopped(scope, TimeSpan.FromSeconds(57));
        }

        started.ShouldBe([Query("Bookings, Rooms", outside: true), Query("Bookings, Rooms"), Query("Bookings"), Query("Bookings")]);
        Choose(limit: 120).ShouldBe((true, planned));
        clock.Seconds += 86_400;
        Choose().ShouldBe((true, planned));
    }

    // The time left changes from one turn to the next with the other steps: a try with less of it never forgets the longest one, which
    // would start the same tests again for as long as the two alternate.
    [Theory]
    [InlineData(45, 30)]
    [InlineData(30, 45)]
    public void Tests_stopped_with_more_and_less_time_in_turn_no_longer_start(int first, int second)
    {
        var durations = new TestDurations(Path.Combine(_hook.State, "durations.txt"), new Clock { Seconds = 1_000_000 });
        var smallest = new ModuleScope(["Bookings"], ["Bookings"], OutsideModules: false);

        var started = new List<int>();
        foreach (var seconds in Enumerable.Repeat(new[] { first, second }, 5).SelectMany(pair => pair))
        {
            if (durations.WereStopped(smallest, TimeSpan.FromSeconds(seconds), times: 2))
                continue;
            started.Add(seconds);
            durations.KeepStopped(smallest, TimeSpan.FromSeconds(seconds));
        }

        started.Count.ShouldBeLessThanOrEqualTo(3);
        durations.WereStopped(smallest, TimeSpan.FromSeconds(45), times: 2).ShouldBeTrue();
        durations.WereStopped(smallest, TimeSpan.FromSeconds(60), times: 2).ShouldBeFalse();
    }

    // Without a module that changed, no smaller run exists: every test starts twice, then none.
    [Fact]
    public void Every_test_stopped_twice_at_the_limit_no_longer_starts()
    {
        for (var turn = 0; turn < 3; turn++)
        {
            _hook.Solution.Write("src/Demo/Shared/Http/Problems.cs", $"// changed by the agent, {turn}\n");
            var runner = new FakeRunner().Stopping(IntegrationTests);
            Message(Stop(runner)).ShouldContain(turn < 2 ? "did not run to their end: " : "did not run: ");
            IntegrationRuns(runner).ShouldBe(turn < 2 ? [IntegrationTests] : []);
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
        var bookings = new ModuleScope(["Bookings"], ["Bookings"]);
        var bookingsAlone = bookings with { OutsideModules = false };
        var durations = Measure(null, 5, ("Bookings", 10), ("Rooms", 20));
        durations.KeepStopped(bookings, TimeSpan.FromSeconds(30));
        durations.KeepStopped(null, TimeSpan.FromSeconds(30));
        Measure(bookings, 6, ("Bookings", 12), ("-", 1));

        durations.AtLeast(bookings).ShouldBe(TimeSpan.FromSeconds(19));
        durations.AtLeast(bookingsAlone).ShouldBe(TimeSpan.FromSeconds(18));
        durations.AtLeast(null).ShouldBe(TimeSpan.FromSeconds(39));
        // Invoices, never measured, counts as the average of the three others.
        durations.Expected(null, ["Bookings", "Invoices", "Rooms"]).ShouldBe(TimeSpan.FromSeconds(50));
        durations.Measured(bookings).ShouldBeTrue();
        durations.Measured(new ModuleScope([], ["Invoices"])).ShouldBeFalse();
        durations.WereStopped(bookings with { Tested = ["Bookings", "Rooms"] }, TimeSpan.FromSeconds(30)).ShouldBeFalse();
        durations.WereStopped(null, TimeSpan.FromSeconds(30)).ShouldBeTrue();
        durations.WereStopped(null, TimeSpan.FromSeconds(30), times: 2).ShouldBeFalse();
        durations.WereStopped(null, TimeSpan.FromSeconds(40)).ShouldBeFalse();
    }

    // The other steps took the limit, but the time to stop the tests: no integration test starts, even without a measure.
    [Fact]
    public void Nothing_is_left_to_the_integration_tests_after_steps_that_took_the_whole_limit()
    {
        var clock = new Clock();
        var budget = new EndOfTurnBudget(TimeSpan.FromSeconds(60), new TestDurations(null), new ModuleScope(["Bookings"], ["Bookings"]), clock.GetTimestamp(), clock);
        budget.Left.ShouldBe(TimeSpan.FromSeconds(57));
        budget.Choose(null, ["Bookings", "Rooms"]).ShouldBe((true, null));

        clock.Seconds = 57;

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
            "==> The build, the unit tests and the architecture tests passed. The integration tests of modules Bookings, Invoices, Rooms and those outside every module did not run to their end: "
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
        output.ShouldContain("The integration tests did not run to their end");
    }

    private void IgnoreSettings()
    {
        GitIn(_hook.Root, "rm", "--quiet", "--cached", "hardslice.json");
        _hook.Solution.Write(".gitignore", "bin/\nobj/\nhardslice.json\n");
    }

    private void Settings(string endOfTurn) =>
        _hook.Solution.Write("hardslice.json", $$"""{ "version": 1, "endOfTurn": { {{endOfTurn}} } }""");

    private static IEnumerable<string> IntegrationRuns(FakeRunner runner) =>
        runner.Commands.Where(command => command.StartsWith(IntegrationTests, StringComparison.Ordinal));

    private TestDurations Measure(ModuleScope? scope, int start, params (string Name, int Seconds)[] run)
    {
        var durations = new PassedCheck(new ProcessRunner(_ => null), _hook.State, _hook.Root).Durations;
        durations.Keep(scope, new TestDurations.Run(TimeSpan.FromSeconds(start), run.ToDictionary(module => module.Name, module => TimeSpan.FromSeconds(module.Seconds))));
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

    private static string Query(string modules, bool outside = false) => new ModuleScope([], modules.Split(", "), outside).IntegrationTestsQuery("Demo");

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

        public override DateTimeOffset GetUtcNow() => DateTimeOffset.FromUnixTimeSeconds(Seconds);
    }
}
