using System.Text.Json.Nodes;
using static HardSlice.Tool.Tests.HookHarness;

namespace HardSlice.Tool.Tests;

// PB-150: before the agent hands back, a turn that changed only files of modules since the full check last passed runs a targeted
// check: the build, the unit and architecture tests in full, and the integration tests of those modules, of the modules that read
// them and of no module. Anything else runs the full check, which alone is remembered. The solution is the one of
// HookHarness.WithModules: Rooms reads the contract of Bookings, Reports reads Rooms, Invoices reads none of them.
// A reader of a reader is left to the full check: Reports does not run when Bookings changes.
public sealed class TargetedCheckTests : IDisposable
{
    private const string IntegrationTests = "dotnet test --project tests/Demo.IntegrationTests/Demo.IntegrationTests.csproj --no-build";

    private const string NotRun = ", at the level standard of the end of a turn. The integration tests of the other modules did not run. Run scripts/check.sh to run them.";

    private const string Targeted = "HardSlice: targeted check passed for {0}" + NotRun + " The full check runs in CI.";

    private readonly HookHarness _hook = HookHarness.WithModules();

    public void Dispose() => _hook.Dispose();

    // The full check runs first, since no full check passed: then a change of a module runs its tests and those of its readers.
    [Theory]
    [InlineData("src/Demo/Features/Bookings/ConfirmBooking/ConfirmBooking.cs", "Bookings", "Bookings, Rooms")]
    [InlineData("src/Demo.Domain/Bookings/Booking.cs", "Bookings", "Bookings, Rooms")]
    [InlineData("tests/Demo.Tests/Domain/Bookings/BookingTests.cs", "Bookings", "Bookings, Rooms")]
    [InlineData("src/Demo/Features/Rooms/RoomsModule.cs", "Rooms", "Reports, Rooms")]
    [InlineData("tests/Demo.IntegrationTests/Features/Invoices/InvoiceTests.cs", "Invoices", "Invoices")]
    [InlineData("src/Demo/Features/Invoices/CreateInvoice/CreateInvoice.cs", "Invoices", "Invoices")]
    public void A_change_of_a_module_runs_its_integration_tests_and_those_of_the_modules_that_read_it(string file, string changed, string tested)
    {
        var first = new FakeRunner();
        Stop(first).ExitCode.ShouldBe(0);
        first.Commands.ShouldContain(IntegrationTests);

        _hook.Solution.Write(file, $"// changed by the agent in {changed}\n");
        var runner = new FakeRunner();
        var (exitCode, output, error) = Stop(runner);

        exitCode.ShouldBe(0, error);
        var modules = tested.Split(", ");
        runner.Commands.ShouldContain(FullBuild);
        runner.Commands.ShouldContain("dotnet test --project tests/Demo.Tests/Demo.Tests.csproj --no-build");
        runner.Commands.ShouldContain("dotnet test --project tests/Demo.ArchitectureTests/Demo.ArchitectureTests.csproj --no-build");
        runner.Commands.ShouldContain($"{IntegrationTests} --filter-query {Query(modules)} --ignore-exit-code 8");
        runner.Commands.ShouldNotContain(IntegrationTests);
        Message(output).ShouldBe(string.Format(Targeted, (modules.Length == 1 ? "module " : "modules ") + tested));
    }

    [Theory]
    [InlineData("src/Demo/Shared/Http/Problems.cs")]
    [InlineData("src/Demo/Program.cs")]
    [InlineData("src/Demo/Shared/Persistence/Migrations/20261211_AddRooms.cs")]
    [InlineData("src/Demo/Demo.csproj")]
    [InlineData("Directory.Packages.props")]
    [InlineData("hardslice.json")]
    [InlineData("tests/Demo.IntegrationTests/AppFactory.cs")]
    [InlineData("tests/Demo.IntegrationTests/Features/Bookings.cs")]
    [InlineData("src/Demo.Domain/IEntity.cs")]
    [InlineData("scripts/check.sh")]
    public void A_change_outside_the_module_folders_runs_the_full_check(string file)
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write("src/Demo/Features/Rooms/RoomsModule.cs", "// changed by the agent\n");
        if (file == "Directory.Packages.props")
            _hook.Solution.WritePackages(TemporarySolution.ImportOfTheReference + "<!-- changed by the agent -->");
        else
            _hook.Solution.Write(file, "<!-- changed by the agent -->\n");

        var runner = new FakeRunner();
        var (exitCode, output, _) = Stop(runner);

        exitCode.ShouldBe(0);
        runner.Commands.ShouldContain(IntegrationTests);
        runner.Commands.ShouldNotContain(command => command.Contains("--filter-query", StringComparison.Ordinal));
        Message(output).ShouldBe("HardSlice: the check passed.");
    }

    // PB-172: a targeted check that passed is remembered for its own state alone: the next end without a change skips it, the check of
    // a commit runs whole, and any change runs the targeted check again.
    [Fact]
    public void A_targeted_check_that_passed_is_never_remembered_as_the_full_check()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        var module = "src/Demo/Features/Invoices/InvoicesModule.cs";
        var original = File.ReadAllText(Path.Combine(_hook.Root, module));
        _hook.Solution.Write(module, "// changed by the agent\n");

        Message(Stop(new FakeRunner()).Output).ShouldBe(string.Format(Targeted, "module Invoices"));
        var unchanged = new FakeRunner();
        Message(Stop(unchanged).Output).ShouldBe(
            "HardSlice: nothing that the check reads changed since the targeted check last passed. The full check runs in CI.");
        unchanged.Commands.ShouldBeEmpty();

        _hook.Solution.Write(module, "// changed again by the agent\n");
        var again = new FakeRunner();
        Message(Stop(again).Output).ShouldBe(string.Format(Targeted, "module Invoices"));
        again.Commands.ShouldContain(FullBuild);
        again.Commands.ShouldNotContain(IntegrationTests);

        _hook.Solution.Write(module, original);
        var skipped = new FakeRunner();
        Message(Stop(skipped).Output).ShouldBe(PassedCheck.NothingChanged);
        skipped.Commands.ShouldBeEmpty();
    }

    [Fact]
    public void A_targeted_check_that_passed_never_skips_the_check_of_the_commit()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// changed by the agent\n");
        Message(Stop(new FakeRunner()).Output).ShouldBe(string.Format(Targeted, "module Invoices"));

        var commit = new FakeRunner();
        _hook.Check(commit, "--commit").ExitCode.ShouldBe(0);

        commit.Commands.ShouldContain(IntegrationTests);
    }

    // The full check that the agent ran itself is the reference of the next targeted check.
    [Fact]
    public void A_change_of_a_module_after_a_check_run_by_hand_runs_a_targeted_check()
    {
        _hook.Check(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// changed by the agent\n");

        var runner = new FakeRunner();
        Message(Stop(runner).Output).ShouldBe(string.Format(Targeted, "module Invoices"));

        runner.Commands.ShouldContain(FullBuild);
        runner.Commands.ShouldNotContain(IntegrationTests);
    }

    // The full check may fail on an integration test that the targeted check left out: once it did, the targeted check that passed on
    // the same files no longer lets the agent finish.
    [Fact]
    public void A_full_check_that_fails_forgets_the_targeted_check_that_passed_on_the_same_files()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write("src/Demo/Features/Bookings/BookingsModule.cs", "// changed by the agent\n");
        Message(Stop(new FakeRunner()).Output).ShouldBe(string.Format(Targeted, "modules Bookings, Rooms"));
        const string failure = "failed Demo.IntegrationTests.Features.Reports.GetReportTests.Reads_the_rooms";
        _hook.Check(new FakeRunner().Failing(IntegrationTests, 1, failure)).ExitCode.ShouldBe(1);

        var runner = new FakeRunner().Failing(IntegrationTests, 1, failure);
        var (exitCode, _, error) = Stop(runner);

        exitCode.ShouldBe(2);
        error.ShouldContain(failure);
    }

    // A file that changed while the targeted check ran was perhaps not seen by it: the next end runs it again.
    [Fact]
    public void A_file_changed_during_a_targeted_check_runs_it_again()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// changed by the agent\n");
        var concurrent = new FakeRunner().After(FullBuild, () => _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// changed meanwhile\n"));
        Message(Stop(concurrent).Output).ShouldBe(string.Format(Targeted, "module Invoices"));

        var runner = new FakeRunner();
        Message(Stop(runner).Output).ShouldBe(string.Format(Targeted, "module Invoices"));

        runner.Commands.ShouldContain(FullBuild);
    }

    // A targeted check that fails keeps the record of the full check, which still tells what changed since: once fixed, the next end
    // runs the targeted check again, not the full one.
    [Fact]
    public void A_failed_targeted_check_keeps_the_scope_of_the_next_end()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// broken by the agent\n");
        var failing = new FakeRunner().Failing(IntegrationTests, 1, "failed Demo.IntegrationTests.Features.Invoices.InvoiceTests.Bills");

        var (exitCode, _, error) = Stop(failing);

        exitCode.ShouldBe(2);
        error.ShouldContain("HardSlice: the check fails, so the work is not done.");
        error.ShouldContain("==> Running the integration tests of module Invoices and those outside every module");
        error.ShouldContain("failed Demo.IntegrationTests.Features.Invoices.InvoiceTests.Bills");

        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// fixed by the agent\n");
        var fixedRunner = new FakeRunner();
        Message(Stop(fixedRunner).Output).ShouldBe(string.Format(Targeted, "module Invoices"));
        fixedRunner.Commands.ShouldNotContain(IntegrationTests);
    }

    // Without a full check that passed, nothing tells what the turn changed: the full check runs, and its success is the reference.
    [Fact]
    public void Without_a_full_check_that_passed_the_check_is_full()
    {
        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// changed by the agent\n");
        var failing = new FakeRunner().Failing(IntegrationTests, 1, "failed Demo.IntegrationTests.AppFactoryTests.Starts");
        Stop(failing).ExitCode.ShouldBe(2);
        failing.Commands.ShouldContain(IntegrationTests);

        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// fixed by the agent\n");
        var runner = new FakeRunner();
        Message(Stop(runner).Output).ShouldBe("HardSlice: the check passed.");
        runner.Commands.ShouldContain(IntegrationTests);
    }

    // A global using brings a module to every file of its project: every module reads it.
    [Fact]
    public void A_module_named_by_a_global_using_is_read_by_every_module()
    {
        _hook.Solution.Write("src/Demo/GlobalUsings.cs", "global using Demo.Features.Invoices;\n");
        Git("add", "--all");
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// changed by the agent\n");

        var runner = new FakeRunner();
        var (_, output, _) = Stop(runner);

        runner.Commands.ShouldContain($"{IntegrationTests} --filter-query {Query(["Bookings", "Invoices", "Reports", "Rooms"])} --ignore-exit-code 8");
        Message(output).ShouldBe(string.Format(Targeted, "modules Bookings, Invoices, Reports, Rooms"));
    }

    // The scope reads the names of the modules, never their text: an untracked module folder whose name is no identifier is no module.
    [Fact]
    public void A_folder_whose_name_is_no_identifier_is_no_module()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write("src/Demo/Features/Old Bookings/Notes.cs", "// moved by the agent\n");

        var runner = new FakeRunner();
        Stop(runner).ExitCode.ShouldBe(0);

        runner.Commands.ShouldContain(IntegrationTests);
    }

    // A record of PB-147, the fingerprint alone, tells no file that changed: the check is full.
    [Fact]
    public void A_record_without_its_lines_runs_the_full_check()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        var record = Directory.EnumerateFiles(_hook.State, "passed-*.txt").ShouldHaveSingleItem();
        File.WriteAllText(record, File.ReadAllLines(record)[0]);
        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// changed by the agent\n");

        var runner = new FakeRunner();
        Stop(runner).ExitCode.ShouldBe(0);

        runner.Commands.ShouldContain(IntegrationTests);
    }

    // PB-173: check --changed, which the agent runs itself, is the check of the end hook: the same steps on the same change, after
    // which the end hook repeats nothing, the check of a commit stays full and a second --changed has nothing to run.
    [Theory]
    [InlineData("src/Demo/Features/Bookings/ConfirmBooking/ConfirmBooking.cs", "modules Bookings, Rooms")]
    [InlineData("tests/Demo.IntegrationTests/Features/Invoices/InvoiceTests.cs", "module Invoices")]
    [InlineData("src/Demo/Shared/Http/Problems.cs", null)]
    [InlineData("src/Demo/Demo.csproj", null)]
    public void Changed_runs_the_same_steps_as_the_end_hook_which_does_not_repeat_them(string file, string? modules)
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write(file, "<!-- changed by the agent -->\n");
        var hook = new FakeRunner();
        Stop(hook).ExitCode.ShouldBe(0);
        _hook.Solution.Write(file, "<!-- changed again by the agent -->\n");

        var changed = new FakeRunner();
        var (exitCode, output, error) = _hook.Check(changed, "--changed");

        exitCode.ShouldBe(0, error);
        // After a full check of the hook on Shared/, the second change of the same file runs the full check again.
        changed.Commands.ShouldBe(hook.Commands);
        changed.Commands.Contains(IntegrationTests).ShouldBe(modules is null);
        if (modules is null)
        {
            output.ShouldStartWith(Cli.ChangedRunsFullCheck + Environment.NewLine);
            output.ShouldEndWith("==> Check passed" + Environment.NewLine);
        }
        else
        {
            output.ShouldStartWith($"==> check --changed: targeted check for {modules}{Environment.NewLine}");
            output.ShouldEndWith(
                $"==> Targeted check passed for {modules}{NotRun}{Environment.NewLine}"
                + $"==> The full check runs in CI.{Environment.NewLine}");
        }

        var end = new FakeRunner();
        var message = Message(Stop(end).Output);
        end.Commands.ShouldBeEmpty();
        message.ShouldBe(modules is null ? PassedCheck.NothingChanged : PassedCheck.NothingChangedSinceTargeted + " The full check runs in CI.");
        var again = new FakeRunner();
        _hook.Check(again, "--changed").ShouldBe((0, message + Environment.NewLine, ""));
        again.Commands.ShouldBeEmpty();

        var commit = new FakeRunner();
        _hook.Check(commit, "--commit").ExitCode.ShouldBe(0);
        commit.Commands.Contains(IntegrationTests).ShouldBe(modules is not null);
    }

    // Without a full check that passed, --changed runs it, and its success is the reference of the next one.
    [Fact]
    public void Changed_runs_the_full_check_until_one_passed()
    {
        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// changed by the agent\n");
        var failing = new FakeRunner().Failing(IntegrationTests, 2, "failed Demo.IntegrationTests.AppFactoryTests.Starts");
        _hook.Check(failing, "--changed").ExitCode.ShouldBe(1);

        var full = new FakeRunner();
        _hook.Check(full, "--changed").ExitCode.ShouldBe(0);
        full.Commands.ShouldContain(IntegrationTests);

        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// changed again by the agent\n");
        var targeted = new FakeRunner();
        _hook.Check(targeted, "--changed").ExitCode.ShouldBe(0);
        targeted.Commands.ShouldContain($"{IntegrationTests} --filter-query {Query(["Invoices"])} --ignore-exit-code 8");
    }

    // A targeted check that fails by --changed exits with code 1, is run again by the end hook, and keeps the scope.
    [Fact]
    public void A_failed_changed_is_run_again_at_the_end_with_the_same_scope()
    {
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// broken by the agent\n");
        var failing = new FakeRunner().Failing(IntegrationTests, 2, "failed Demo.IntegrationTests.Features.Invoices.InvoiceTests.Bills");
        var (exitCode, output, _) = _hook.Check(failing, "--changed");
        exitCode.ShouldBe(1);
        output.ShouldNotContain("The full check runs");

        var runner = new FakeRunner();
        Message(Stop(runner).Output).ShouldBe(string.Format(Targeted, "module Invoices"));
        runner.Commands.ShouldContain(FullBuild);
    }

    [Fact]
    public void Outside_git_changed_runs_the_full_check_every_time()
    {
        using var outside = new HookHarness();
        for (var run = 0; run < 2; run++)
        {
            var runner = new FakeRunner();
            var (exitCode, output, _) = outside.Check(runner, "--changed");

            exitCode.ShouldBe(0);
            runner.Commands.ShouldContain(IntegrationTests);
            output.ShouldStartWith(Cli.ChangedRunsFullCheck);
        }
    }

    // PB-173: the message said that the full check runs before the commit in every clone, when nobody had turned the pre-commit hook
    // on in those of Brenier Demo Location and Ottawa vs Gatineau. {root} stands for the root of the solution.
    [Theory]
    [InlineData(null, true, "in CI")]
    [InlineData(".githooks", true, "before the commit")]
    [InlineData("./.githooks/", true, "before the commit")]
    [InlineData("{root}/.githooks", true, "before the commit")]
    [InlineData(".git/hooks", true, "in CI")]
    [InlineData(".husky", true, "in CI")]
    [InlineData("{root}/../.githooks", true, "in CI")]
    [InlineData(".githooks", false, "in CI")]
    public void The_message_says_where_the_full_check_runs(string? hooksPath, bool executable, string where)
    {
        WritePreCommitHook(executable);
        if (hooksPath is not null)
            Git("config", "core.hooksPath", hooksPath.Replace("{root}", _hook.Root, StringComparison.Ordinal));
        // git for Windows runs a hook without the executable bit.
        if (!executable && OperatingSystem.IsWindows())
            where = "before the commit";
        Stop(new FakeRunner()).ExitCode.ShouldBe(0);
        _hook.Solution.Write("src/Demo/Features/Invoices/InvoicesModule.cs", "// changed by the agent\n");

        Message(Stop(new FakeRunner()).Output).ShouldBe($"HardSlice: targeted check passed for module Invoices{NotRun} The full check runs {where}.");
        Message(Stop(new FakeRunner()).Output).ShouldBe($"{PassedCheck.NothingChangedSinceTargeted} The full check runs {where}.");
    }

    [Fact]
    public void Without_the_file_of_the_pre_commit_hook_the_full_check_runs_in_CI()
    {
        Git("config", "core.hooksPath", ".githooks");

        PreCommitHook.IsActive(new ProcessRunner(_ => null), _hook.Root).ShouldBeFalse();
    }

    // git resolves a relative core.hooksPath from the root of the work tree: in a solution kept in a folder of its repository,
    // .githooks designates another folder than the one of the solution.
    [Theory]
    [InlineData(".githooks", false)]
    [InlineData("apps/demo/.githooks", true)]
    public void A_solution_in_a_folder_of_its_repository_reads_the_hooks_path_from_the_root_of_the_work_tree(string hooksPath, bool active)
    {
        var repository = Directory.CreateTempSubdirectory("hardslice-hooks-path-").FullName;
        try
        {
            var root = Path.Combine(repository, "apps", "demo");
            WriteHook(root, executable: true);
            GitIn(repository, "init", "--quiet");
            GitIn(repository, "config", "core.hooksPath", hooksPath);

            PreCommitHook.IsActive(new ProcessRunner(_ => null), root).ShouldBe(active);
        }
        finally
        {
            Directory.Delete(repository, recursive: true);
        }
    }

    private void WritePreCommitHook(bool executable) => WriteHook(_hook.Root, executable);

    private static void WriteHook(string root, bool executable)
    {
        var hook = Path.Combine(root, ".githooks", "pre-commit");
        Directory.CreateDirectory(Path.GetDirectoryName(hook)!);
        File.WriteAllText(hook, "#!/usr/bin/env bash\n");
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(hook, UnixFileMode.UserRead | UnixFileMode.UserWrite | (executable ? UnixFileMode.UserExecute : UnixFileMode.None));
    }

    [Fact]
    public void The_query_runs_the_tested_modules_and_every_namespace_outside_Features()
    {
        new ModuleScope(["Bookings"], ["Bookings", "Rooms"]).IntegrationTestsQuery("Acme.Rooms").ShouldBe(
            "/*/(Acme.Rooms.IntegrationTests.Features.Bookings)|(Acme.Rooms.IntegrationTests.Features.Bookings.*)"
            + "|(Acme.Rooms.IntegrationTests.Features.Rooms)|(Acme.Rooms.IntegrationTests.Features.Rooms.*)"
            + "|(!Acme.Rooms.IntegrationTests.Features.*)/*/*");
    }

    private static string Query(IEnumerable<string> modules) => new ModuleScope([], [.. modules]).IntegrationTestsQuery("Demo");

    private static string Message(string output) => JsonNode.Parse(output)!["systemMessage"]!.GetValue<string>();

    private (int ExitCode, string Output, string Error) Stop(FakeRunner runner) =>
        _hook.Run("claude", "Stop", _hook.Payload("claude/Stop.json"), runner);

    private void Git(params string[] arguments) => GitIn(_hook.Root, arguments);
}
