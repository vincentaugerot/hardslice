using System.Diagnostics;
using System.Text.RegularExpressions;

namespace HardSlice.Tool;

// The verification of a solution, in one of its modes. Compiler and test output reach the console as is.
internal enum CheckMode
{
    // The full check, for humans, the pre-commit hook and CI: the only mode that leaves no step out.
    // Builds the solution (restoring if needed), runs unit and architecture tests, the other test projects of the .slnx, then integration tests,
    // which need a Docker-compatible container runtime.
    Full,

    // The verification after an edit: the incremental build of the solution, errors only, no test.
    Build,

    // PB-150, for the end hook and, since PB-173, check --changed: the full check, but for the integration tests, reduced to those of
    // the modules of a ModuleScope and to those outside every module. An agent may hand back on it: the full check runs in CI, and
    // before the commit once the pre-commit hook is on.
    Targeted,
}

internal sealed partial class CheckCommand(ICommandRunner runner, TextWriter output, TextWriter error, TestDurations? durations = null)
{
    public const string ContainerRuntimeMissing =
        "error: integration tests need a Docker-compatible container runtime reachable by the 'docker' CLI (Docker Desktop, Docker Engine, Podman, Colima...). "
        + "Start one, check that 'docker info' succeeds, then run the check again.";

    public const string BuildModeReduction =
        "==> check --build: incremental build only, errors only, no test. "
        + "It never decides that the work is done: run 'dotnet hardslice check --changed' or 'scripts/check.sh --changed' before handing back.";

    // The MSBuild property of the build of check --build, which the Directory.Build.targets of the template and a solution read to skip
    // what adds nothing to the verdict of an edit, such as an OpenAPI document written at build time (PB-151).
    public const string BuildModeProperty = "-p:HardSliceCheck=build";

    public const string ErrorsOnlyLogger = "-logger:Microsoft.Build.Logging.ConsoleLogger,Microsoft.Build;ErrorsOnly;NoSummary;Verbosity=minimal";

    // The exit code of any failure: a step that fails, whatever its own code, no solution, another analyzer version, a project that
    // does not receive the analyzers, a test project left out of the .slnx, no container runtime, or a TODO(hardslice): marker left. The output of the failing step stays on
    // screen as it wrote it. 2 is kept for a command line that the tool does not understand (Cli.UsageError), 0 for success.
    public const int Failure = 1;

    // Set when the only failure is the TODO(hardslice): markers left, after every other step passed: their count.
    public int? MarkersLeft { get; private set; }

    // Set when the check stops before the build on what only a maintainer can fix: no solution, whose tool manifest is protected,
    // or a Directory.HardSlice.props, protected too, that is missing, not valid XML or at another version. The end hook relaunches
    // the agent for it once only.
    public bool StoppedOnProtectedFile { get; private set; }

    // PB-174: set when the check passed without every test that it planned, which the level or the limit of the end of a turn left to the
    // full check: such a check never counts as one that passed.
    public DeferredTests? Deferred { get; private set; }

    // PB-176: at the end of a turn only, for the end hook and check --changed, the check runs what 'endOfTurn.level' of hardslice.json
    // says, and budget gives what the limit of the level standard leaves to the integration tests.
    public int Run(string currentDirectory, CheckMode mode, ModuleScope? scope = null, Func<TimeSpan, EndOfTurnBudget>? budget = null)
    {
        if (mode == CheckMode.Targeted && scope is null)
            throw new ArgumentNullException(nameof(scope), "The targeted check runs the integration tests of a scope of modules.");

        var solution = Solution.Find(currentDirectory, error);
        if (solution is null || !AnalyzerVersion.References(solution, ToolVersion.Current, error))
        {
            StoppedOnProtectedFile = true;
            return Failure;
        }

        if (!AnalyzerVersion.Imports(solution, ToolVersion.Current, error))
            return Failure;

        if (mode == CheckMode.Build)
            return RunBuild(solution);

        // Every check says it, the full one too, to which the end hook sends a maintainer: the architecture tests say it only later.
        var (settings, problem) = EndOfTurn.Read(solution.Root);
        if (settings is null)
        {
            error.WriteLine(
                $"error: {SettingsMerge.FileName}: {problem}. Fix: a maintainer, since {SettingsMerge.FileName} is protected, corrects it or restores it from version control. "
                + AnalyzerVersion.Doc(ToolVersion.Current));
            StoppedOnProtectedFile = true;
            return Failure;
        }

        if (budget is not null && settings.Level == EndOfTurnLevel.Light)
            return RunLight(solution, settings);

        var installed = InstalledTemplates.Version(runner, solution.Root);
        var exitCode = RunFull(solution, mode == CheckMode.Targeted ? scope : null, settings, settings.Limit is { } limit ? budget?.Invoke(limit) : null);
        TemplatesWarning(installed);
        return exitCode;
    }

    // The full check warns, after its verdict and without changing it, when the item templates that dotnet new serves are not
    // at the version of the tool, as after an upgrade without the dotnet new install of its last line. It says nothing when it
    // cannot read their version, as on a CI runner that never installed them. check --build, run after each edit, never reads it.
    private void TemplatesWarning(string? installed)
    {
        if (installed is not null && !InstalledTemplates.Matches(installed, ToolVersion.Current))
            error.WriteLine(InstalledTemplates.Warning(installed, ToolVersion.Current));
    }

    // The suffixes of the test projects that the full check runs with --no-build, after the build of the .slnx.
    private static readonly string[] TestSuffixes = ["Tests", "ArchitectureTests", "IntegrationTests"];

    private int RunFull(Solution solution, ModuleScope? scope, EndOfTurn settings, EndOfTurnBudget? budget) =>
        BuildWithRules(solution)
            ?? Step(solution, "Running unit tests", "test", "--project", solution.TestProject("Tests"), "--no-build")
            ?? Step(solution, "Running architecture tests", "test", "--project", solution.TestProject("ArchitectureTests"), "--no-build")
            ?? OtherTestProjects(solution)
            ?? IntegrationTests(solution, scope, settings, budget)
            ?? Markers(solution)
            ?? Passed(Deferred is not null
                ? $"==> {Deferred.Message}"
                : scope is null
                    ? "==> Check passed"
                    : $"==> Targeted check passed for {TargetedOutcome(scope, settings)}");

    // The build of the full check, whose rules fail it: every level of the end of a turn runs it.
    private int? BuildWithRules(Solution solution)
    {
        var restore = RestoreState.Read(solution);
        return TestProjectsInSolution(solution)
            ?? Restored(restore, Step(solution, $"Building {solution.File}", "build", solution.File))
            ?? AnalyzersReceived(solution);
    }

    // PB-176: the end of a turn at the level light, the build with its rules then the markers. No test starts, so nothing asks for the
    // container runtime, and the message says it.
    private int RunLight(Solution solution, EndOfTurn settings)
    {
        if ((BuildWithRules(solution) ?? Markers(solution)) is { } failure)
            return failure;

        Deferred = new DeferredTests(settings, [], []);
        return Passed($"==> {Deferred.Message}");
    }

    // What follows 'targeted check passed for': the modules, the level and what did not run, with the command that runs it.
    public static string TargetedOutcome(ModuleScope scope, EndOfTurn settings) =>
        $"{Modules(scope.Tested)}, at the level {settings.LevelName} of the end of a turn. The integration tests of the other modules did not run. Run scripts/check.sh to run them.";

    // PB-174: at the end of a turn, only the integration tests that hold in what is left of its limit (EndOfTurnBudget), stopped when
    // they reach it. A test that failed before fails the check, as any step. The container runtime is needed by the tests that run only.
    private int? IntegrationTests(Solution solution, ModuleScope? planned, EndOfTurn settings, EndOfTurnBudget? budget)
    {
        var scope = planned;
        // Every module that the message may have to name: those of the solution, which a targeted check leaves out too, and those planned.
        IReadOnlyList<string> every = [];
        if (budget is not null)
        {
            var modules = ModuleScope.WithIntegrationTests(solution);
            every = planned is null ? modules : [.. modules.Union(planned.Tested, StringComparer.Ordinal).Order(StringComparer.Ordinal)];
            (var run, scope) = budget.Choose(planned, planned?.Tested ?? modules);
            if (!run)
            {
                Deferred = new DeferredTests(settings, [], every);
                return null;
            }
        }

        if (ContainerRuntime(solution) is { } missing)
            return missing;

        output.WriteLine(scope is null
            ? "==> Running integration tests"
            : $"==> Running the integration tests of {Modules(scope.Tested)}{(scope.OutsideModules ? " and those outside every module" : "")}");
        List<string> arguments = ["test", "--project", solution.TestProject("IntegrationTests"), "--no-build"];
        if (scope is not null)
            arguments.AddRange(["--filter-query", scope.IntegrationTestsQuery(solution.Name), "--ignore-exit-code", NoTestRan]);

        using var report = TestReport.Create(solution, durations);
        arguments.AddRange(report.Arguments);
        var started = Stopwatch.GetTimestamp();
        if (budget is null)
        {
            if (runner.Run("dotnet", arguments, solution.Root) != 0)
                return Failure;
        }
        else
        {
            // Reading the state of Docker may have taken what was left.
            var left = budget.Left > TimeSpan.Zero ? budget.Left : TimeSpan.Zero;
            var result = runner.RunWithin("dotnet", arguments, solution.Root, left);
            if (result.ExitCode is null)
                return StoppedAtTheLimit(scope, every, settings, left, result.Lines);
            if (result.ExitCode != 0)
                return Failure;
        }

        report.Keep(scope, Stopwatch.GetElapsedTime(started));
        if (budget is not null && scope != planned)
            Deferred = new DeferredTests(settings, scope!.Tested, [.. every.Except(scope.Tested, StringComparer.Ordinal)]);
        return null;
    }

    private int? StoppedAtTheLimit(ModuleScope? scope, IReadOnlyList<string> every, EndOfTurn settings, TimeSpan after, IReadOnlyList<string> lines)
    {
        if (lines.Count(IsFailedTest) is > 0 and var failed)
        {
            error.WriteLine(
                $"error: {failed} integration {(failed == 1 ? "test" : "tests")} failed before the run was stopped at the limit of the end of a turn, "
                + $"{settings.Limit?.TotalSeconds:0} s ({EndOfTurn.LimitSetting} of hardslice.json): the failures are above, and the tests that had not run yet may fail too.");
            return Failure;
        }

        durations?.KeepStopped(scope, after);
        Deferred = new DeferredTests(settings, [], every, Stopped: true);
        return null;
    }

    // The line of a failed test, as dotnet test writes it at once: 'failed <test> (12ms)', its first word in the language of the SDK.
    // It writes no line for a test that passed, and no duration after a test skipped. The line of the whole project, which ends with a
    // duration too, names its assembly. DOTNET_CLI_UI_LANGUAGE is not set to read English: it would change the culture of the tests.
    private static bool IsFailedTest(string line)
    {
        var text = AnsiSequence().Replace(line, "");
        return text.StartsWith("failed ", StringComparison.Ordinal) || (TimedLine().IsMatch(text) && !text.Contains(".dll (", StringComparison.Ordinal));
    }

    [GeneratedRegex(@"\x1B\[[0-9;?]*[A-Za-z]")]
    private static partial Regex AnsiSequence();

    [GeneratedRegex(@"^\S.* \(\d+(?:ms|s|m|h|d)(?: \d+(?:ms|s|m|h))*\)\s*$")]
    private static partial Regex TimedLine();

    // PB-159: every other test project of the .slnx, a project whose name ends with Tests, such as packages/Chassis.Tests, in the
    // order of the .slnx, after the architecture tests and before the integration tests, in full in the targeted check too: the
    // build of the .slnx compiles it, and a project that nothing runs would pass on any code.
    private int? OtherTestProjects(Solution solution)
    {
        var known = TestSuffixes.Select(solution.TestProject).ToArray();
        foreach (var project in RestoreState.Projects(solution) ?? [])
        {
            if (!Path.GetFileNameWithoutExtension(project).EndsWith("Tests", StringComparison.OrdinalIgnoreCase)
                || known.Contains(project, StringComparer.OrdinalIgnoreCase))
                continue;

            if (Step(solution, $"Running the tests of {project}", "test", "--project", project, "--no-build") is { } failure)
                return failure;
        }

        return null;
    }

    // The exit code of Microsoft.Testing.Platform when no test ran, as a filter that matches none: a module without integration test.
    private const string NoTestRan = "8";

    // 'module Bookings' or 'modules Bookings, Rooms'.
    public static string Modules(IReadOnlyList<string> modules) =>
        $"{(modules.Count == 1 ? "module" : "modules")} {string.Join(", ", modules)}";

    // dotnet build --no-restore, after a restore only when a project has never been restored or a file its restore reads
    // changed since its last restore (RestoreState).
    // Its console logger is replaced by one that prints the errors alone, each as the compiler wrote it, without the banner
    // and summary that dotnet build adds to its own.
    private int RunBuild(Solution solution)
    {
        output.WriteLine(BuildModeReduction);
        var restore = RestoreState.Read(solution);
        var outdated = restore.Outdated;
        return (outdated is null ? null : Restored(restore, Step(solution, $"Restoring {solution.File}: {outdated}", "restore", solution.File, "-nologo", "-v:q")))
            ?? Step(solution, $"Building {solution.File}", "build", solution.File, "--no-restore", "-nologo", "-tl:off", BuildModeProperty, "-noconsolelogger", ErrorsOnlyLogger)
            ?? AnalyzersReceived(solution)
            ?? Markers(solution)
            ?? Passed("==> Build passed. Tests did not run: check --changed runs them.");
    }

    // The result of a step that restored the solution, dotnet restore or dotnet build without --no-restore: when it passed, every
    // project was restored from the files read before it, and the next check --build skips the restore until one of them changes.
    private static int? Restored(RestoreState restore, int? step)
    {
        if (step is null)
            restore.Record();
        return step;
    }

    // Null when the step passes, otherwise Failure: the code of the command, such as 2 for a failed test under
    // Microsoft.Testing.Platform, never reaches the caller, where 2 means a wrong command line.
    private int? Step(Solution solution, string title, params string[] arguments)
    {
        output.WriteLine($"==> {title}");
        return runner.Run("dotnet", arguments, solution.Root) == 0 ? null : Failure;
    }

    // dotnet test --no-build runs the binaries of the last build of a test project: one left out of the .slnx is no longer
    // built, and its old binaries, with old copies of the assemblies of src/, would pass on code that they never saw.
    private int? TestProjectsInSolution(Solution solution)
    {
        var projects = RestoreState.Projects(solution);
        if (projects is null)
        {
            error.WriteLine($"error: {solution.File} is not valid XML: check cannot tell which projects it builds.");
            return Failure;
        }

        var missing = TestSuffixes.Select(solution.TestProject)
            .Where(project => !projects.Contains(project, StringComparer.OrdinalIgnoreCase))
            .ToArray();
        if (missing.Length == 0)
            return null;

        error.WriteLine(
            $"error: {solution.File} does not build {string.Join(", ", missing)}: its tests would run on the binaries of an older build. "
            + $"Add {(missing.Length == 1 ? "it" : "them")} back to {solution.File}, as the template generated it.");
        return Failure;
    }

    // A project that the restore left without HardSlice.Analyzers builds without any rule, and no HS900 can say so: the restore
    // that the build just ran, or the last one, tells what each project of the .slnx received.
    private int? AnalyzersReceived(Solution solution)
    {
        output.WriteLine($"==> Checking that every project receives {AnalyzerVersion.PackageId}");
        var projects = RestoreState.Projects(solution);
        if (projects is null)
        {
            error.WriteLine($"error: {solution.File} is not valid XML: check cannot tell which projects it builds.");
            return Failure;
        }

        return AnalyzerVersion.Received(solution, projects, ToolVersion.Current, error) ? null : Failure;
    }

    private int? ContainerRuntime(Solution solution)
    {
        output.WriteLine("==> Checking the container runtime");
        if (runner.Succeeds("docker", ["info"], solution.Root))
            return null;

        error.WriteLine(ContainerRuntimeMissing);
        return Failure;
    }

    // A generated element is never done: its TODO(hardslice): markers say what is left, and replacing a failing test
    // with a trivial assertion does not remove them.
    private int? Markers(Solution solution)
    {
        output.WriteLine($"==> Looking for {TodoMarkers.Marker} markers in {string.Join(" and ", TodoMarkers.Folders.Select(folder => folder + "/"))}");
        var markers = TodoMarkers.Find(solution.Root);
        if (markers.Count == 0)
            return null;

        error.WriteLine(
            $"error: {markers.Count} {TodoMarkers.Marker} {(markers.Count == 1 ? "marker is" : "markers are")} left in src/ and tests/: "
            + "each one is work a generated element leaves to do. Replace it with the logic or the real assertion it asks for, "
            + "never with an empty test or one that asserts nothing.");
        foreach (var marker in markers)
            error.WriteLine($"{marker.Path}:{marker.Line}: {marker.Text}");
        MarkersLeft = markers.Count;
        return Failure;
    }

    private int Passed(string message)
    {
        output.WriteLine(message);
        return 0;
    }
}
