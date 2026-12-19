namespace HardSlice.Tool;

// The verification of a solution, in one of its modes. Compiler and test output reach the console as is. A step that fails on a test ends
// with the names and the messages of the tests that failed (FailedTests).
internal enum CheckMode
{
    // The full check, for humans, the pre-commit hook and CI: the only mode that leaves no step out.
    // Builds the solution (restoring if needed), runs unit and architecture tests, the other test projects of the .slnx, then integration tests,
    // which need a Docker-compatible container runtime.
    Full,

    // The verification after an edit: the incremental build of the solution, errors only, no test.
    Build,

    // check --changed (PB-150, PB-173): the full check, but for the integration tests, reduced to those of the modules of a ModuleScope
    // and to those outside every module. An agent may hand back on it: the full check runs in CI, and before the commit once the
    // pre-commit hook is on.
    Targeted,
}

internal sealed class CheckCommand(ICommandRunner runner, TextWriter output, TextWriter error)
{
    public const string ContainerRuntimeMissing =
        "error: integration tests need a Docker-compatible container runtime reachable by the 'docker' CLI (Docker Desktop, Docker Engine, Podman, Colima...). "
        + "Start one, check that 'docker info' succeeds, then run the check again.";

    public const string BuildModeReduction =
        "==> check --build: incremental build only, errors only, no test. "
        + "It never decides that the work is done: run 'dotnet hardslice check --changed' or 'scripts/check.sh --changed' once before the commit.";

    // The MSBuild property of the build of check --build, which the Directory.Build.targets of the template and a solution read to skip
    // what adds nothing to the verdict of an edit, such as an OpenAPI document written at build time (PB-151).
    public const string BuildModeProperty = "-p:HardSliceCheck=build";

    public const string ErrorsOnlyLogger = "-logger:Microsoft.Build.Logging.ConsoleLogger,Microsoft.Build;ErrorsOnly;NoSummary;Verbosity=minimal";

    // The exit code of any failure: a step that fails, whatever its own code, no solution, another analyzer version, a project that
    // does not receive the analyzers, a test project left out of the .slnx, no container runtime, or a TODO(hardslice): marker left. The output of the failing step stays on
    // screen as it wrote it. 2 is kept for a command line that the tool does not understand (Cli.UsageError), 0 for success.
    public const int Failure = 1;

    public int Run(string currentDirectory, CheckMode mode, ModuleScope? scope = null)
    {
        if (mode == CheckMode.Targeted && scope is null)
            throw new ArgumentNullException(nameof(scope), "The targeted check runs the integration tests of a scope of modules.");

        var solution = Solution.Find(currentDirectory, error);
        if (solution is null || !AnalyzerVersion.References(solution, ToolVersion.Current, error))
            return Failure;

        if (!AnalyzerVersion.Imports(solution, ToolVersion.Current, error))
            return Failure;

        if (mode == CheckMode.Build)
            return RunBuild(solution);

        var installed = InstalledTemplates.Version(runner, solution.Root);
        var exitCode = RunFull(solution, mode == CheckMode.Targeted ? scope : null);
        TemplatesWarning(installed);
        return exitCode;
    }

    // The full check warns, after its verdict and without changing it, when the item templates that dotnet new serves are not
    // at the version of the tool, as after an upgrade without the dotnet new install of its last line. It says nothing when it
    // cannot read their version, as on a CI runner that never installed them. check --build never reads it.
    private void TemplatesWarning(string? installed)
    {
        if (installed is not null && !InstalledTemplates.Matches(installed, ToolVersion.Current))
            error.WriteLine(InstalledTemplates.Warning(installed, ToolVersion.Current));
    }

    // The suffixes of the test projects that the full check runs with --no-build, after the build of the .slnx.
    private static readonly string[] TestSuffixes = ["Tests", "ArchitectureTests", "IntegrationTests"];

    private int RunFull(Solution solution, ModuleScope? scope)
    {
        Delete(KeptOutput(solution));
        var restore = RestoreState.Read(solution);
        return TestProjectsInSolution(solution)
            ?? Restored(restore, Step(solution, $"Building {solution.File}", "build", solution.File))
            ?? AnalyzersReceived(solution)
            ?? Tests(solution, "Running unit tests", "--project", solution.TestProject("Tests"), "--no-build")
            ?? Tests(solution, "Running architecture tests", "--project", solution.TestProject("ArchitectureTests"), "--no-build")
            ?? OtherTestProjects(solution)
            ?? ContainerRuntime(solution)
            ?? (scope is null
                ? Tests(solution, "Running integration tests", "--project", solution.TestProject("IntegrationTests"), "--no-build")
                : Tests(solution, $"Running the integration tests {(scope.Tested.Count == 0 ? "" : $"of {Modules(scope.Tested)} and those ")}outside every module",
                    "--project", solution.TestProject("IntegrationTests"), "--no-build",
                    "--filter-query", scope.IntegrationTestsQuery(solution.Name), "--ignore-exit-code", NoTestRan))
            ?? Markers(solution)
            ?? Passed(scope is null
                ? "==> Check passed"
                : $"==> Targeted check passed for {Modules(scope.Tested)}: the integration tests of the {(scope.Tested.Count == 0 ? "" : "other ")}modules did not run.");
    }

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

            if (Tests(solution, $"Running the tests of {project}", "--project", project, "--no-build") is { } failure)
                return failure;
        }

        return null;
    }

    // The exit code of Microsoft.Testing.Platform when no test ran, as a filter that matches none: a module without integration test.
    private const string NoTestRan = "8";

    // 'module Bookings', 'modules Bookings, Rooms', or 'no module' when only tests that always run changed.
    public static string Modules(IReadOnlyList<string> modules) =>
        modules.Count == 0 ? "no module" : $"{(modules.Count == 1 ? "module" : "modules")} {string.Join(", ", modules)}";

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

    // dotnet test, whose failure ends with the tests that failed, when its output was kept: in a terminal, it is not. The output of a
    // step that passed never stays behind, nor that of an earlier check (RunFull). check --build leaves it: whoever fixes a test reads it.
    private int? Tests(Solution solution, string title, params string[] arguments)
    {
        output.WriteLine($"==> {title}");
        var kept = KeptOutput(solution);
        if (runner.RunKept("dotnet", ["test", .. arguments], solution.Root, kept) == 0)
        {
            Delete(kept);
            return null;
        }

        if (File.Exists(kept))
        {
            foreach (var line in FailedTests.Summary(Lines(kept)))
                output.WriteLine(line);
        }

        return Failure;
    }

    private static string KeptOutput(Solution solution) => Path.Combine(solution.Root, FailedTests.KeptOutput);

    private static string[] Lines(string file)
    {
        try
        {
            return File.ReadAllLines(file);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static void Delete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The output of an earlier step stays: it never changes the verdict.
        }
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
        return Failure;
    }

    private int Passed(string message)
    {
        output.WriteLine(message);
        return 0;
    }
}
