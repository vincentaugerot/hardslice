using System.Text.Json;

namespace HardSlice.Tool;

// PB-174: the report that xUnit v3 writes of a run of the integration tests, from which the check measures each module
// (TestDurations), in a temporary folder removed after it. No report, and no measure, for another test framework, when nothing keeps the
// measures, or when the project gives its own arguments to its tests: the same option given twice would fail them.
internal sealed class TestReport : IDisposable
{
    private const string FileName = "hardslice-durations.trx";

    private const string OwnArguments = "TestingPlatformCommandLineArguments";

    private readonly Solution _solution;
    private readonly TestDurations? _durations;
    private readonly string? _folder;

    private TestReport(Solution solution, TestDurations? durations, string? folder)
    {
        _solution = solution;
        _durations = durations;
        _folder = folder;
    }

    public IReadOnlyList<string> Arguments =>
        _folder is null ? [] : ["--report-xunit-trx", "--report-xunit-trx-filename", FileName, "--results-directory", _folder];

    public static TestReport Create(Solution solution, TestDurations? durations)
    {
        try
        {
            var folder = durations is not null && UsesXunit(solution) && !HasOwnArguments(solution)
                ? Directory.CreateTempSubdirectory("hardslice-durations-").FullName
                : null;
            return new TestReport(solution, durations, folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new TestReport(solution, durations, folder: null);
        }
    }

    // Keeps what a run that passed measured, for the modules whose tests ran, or every one when modules is null.
    public void Keep(IReadOnlyList<string>? modules, TimeSpan command)
    {
        if (_folder is not null && TestDurations.Read(Path.Combine(_folder, FileName), _solution.Name, command) is { } run)
            _durations!.Keep(modules, run);
    }

    public void Dispose()
    {
        try
        {
            if (_folder is not null)
                Directory.Delete(_folder, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A folder that the operating system cleans up.
        }
    }

    // Whether the last restore brought xUnit v3 to the integration tests.
    private static bool UsesXunit(Solution solution)
    {
        var assets = Path.Combine(solution.Root, Path.GetDirectoryName(solution.TestProject("IntegrationTests"))!, "obj", "project.assets.json");
        if (!File.Exists(assets))
            return false;

        using var document = JsonDocument.Parse(File.ReadAllText(assets));
        return document.RootElement.TryGetProperty("libraries", out var libraries)
            && libraries.EnumerateObject().Any(library => library.Name.StartsWith("xunit.v3.core", StringComparison.OrdinalIgnoreCase));
    }

    private static bool HasOwnArguments(Solution solution) =>
        new[] { solution.TestProject("IntegrationTests"), "Directory.Build.props", "Directory.Build.targets", "tests/Directory.Build.props", "tests/Directory.Build.targets" }
            .Select(path => Path.Combine(solution.Root, path))
            .Any(file => File.Exists(file) && File.ReadAllText(file).Contains(OwnArguments, StringComparison.Ordinal));
}
