using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace HardSlice.Tool;

// PB-174: how long the integration tests of each module took the last time that they passed, in any check, for the end of a turn to
// choose those that hold in its limit (EndOfTurnBudget). One file per solution, beside the records of PassedCheck: the start of a run,
// such as the one of the container of the database, then the share of each module and of the tests outside every module in the rest
// of its wall time, and the tests stopped at the limit with the time that they had. Best effort: a file that cannot be read measures
// nothing, and one that cannot be written keeps the last measure.
internal sealed class TestDurations(string? file)
{
    private const string Header = "hardslice-test-durations 1";

    // The key of the tests outside every module, which no module, an identifier, can take.
    private const string Outside = "-";

    // Every integration test, where a list of modules is kept.
    private const string All = "*";

    // The runs stopped that are kept, the last ones.
    private const int MaxStopped = 20;

    // The same tests last a little more or less from one run to the next: with as much time, give or take, they would be stopped again.
    private const double Tolerance = 1.1;

    // A run of integration tests that passed: the time before its first test and after its last one, then the share of each module,
    // and of the tests outside every module, in the time between them.
    internal sealed record Run(TimeSpan Start, IReadOnlyDictionary<string, TimeSpan> Modules);

    private sealed class State
    {
        public double Start { get; set; }

        public SortedDictionary<string, double> Modules { get; } = new(StringComparer.Ordinal);

        public List<(double Seconds, string Modules)> Stopped { get; } = [];
    }

    // The least that the integration tests of the modules, with those outside every module, are known to last, every one when modules
    // is null. Null without any measure of them. A module never measured adds nothing: its tests start, and are stopped at the limit.
    public TimeSpan? AtLeast(IReadOnlyList<string>? modules)
    {
        var state = Load();
        var known = state.Modules.Where(module => modules is null || module.Key == Outside || modules.Contains(module.Key)).ToArray();
        return known.Length == 0 ? null : TimeSpan.FromSeconds(state.Start + known.Sum(module => module.Value));
    }

    // Whether these tests, or some of them alone, were stopped with about as much time as now and never ran to their end since.
    public bool WereStopped(IReadOnlyList<string>? modules, TimeSpan left) =>
        Load().Stopped.Any(stopped => left.TotalSeconds <= stopped.Seconds * Tolerance
            && (modules is null || (stopped.Modules != All && stopped.Modules.Split(',').All(modules.Contains))));

    // Keeps a run that passed, of the tests of the modules and of those outside every module, or of every one when modules is null.
    public void Keep(IReadOnlyList<string>? modules, Run run)
    {
        var state = modules is null ? new State() : Load();
        state.Start = run.Start.TotalSeconds;
        foreach (var module in modules?.Append(Outside) ?? run.Modules.Keys)
            state.Modules[module] = run.Modules.GetValueOrDefault(module).TotalSeconds;
        state.Stopped.RemoveAll(stopped => stopped.Modules != All && stopped.Modules.Split(',').All(module => modules!.Contains(module)));
        Save(state);
    }

    // Keeps that these tests were stopped after the time that was left to them.
    public void KeepStopped(IReadOnlyList<string>? modules, TimeSpan after)
    {
        var state = Load();
        var names = modules is null ? All : string.Join(',', modules);
        state.Stopped.RemoveAll(stopped => stopped.Modules == names);
        state.Stopped.Add((after.TotalSeconds, names));
        state.Stopped.RemoveRange(0, Math.Max(0, state.Stopped.Count - MaxStopped));
        Save(state);
    }

    // What the report of a run in the TRX format says, for a command that took the given time, or null when it cannot be read. Tests
    // run in parallel: the time between the first and the last one is shared out by the sum of the durations of each module.
    public static Run? Read(string report, string applicationName, TimeSpan command)
    {
        try
        {
            var elements = XDocument.Load(report).Descendants().ToArray();
            var classes = elements.Where(element => element.Name.LocalName == "UnitTest")
                .Select(test => (Id: (string?)test.Attribute("id"), Class: (string?)test.Elements().FirstOrDefault(child => child.Name.LocalName == "TestMethod")?.Attribute("className")))
                .Where(test => test.Id is not null && test.Class is not null)
                .GroupBy(test => test.Id!, StringComparer.Ordinal)
                .ToDictionary(tests => tests.Key, tests => tests.First().Class!, StringComparer.Ordinal);

            var durations = new Dictionary<string, TimeSpan>(StringComparer.Ordinal);
            DateTimeOffset? first = null, last = null;
            foreach (var result in elements.Where(element => element.Name.LocalName == "UnitTestResult"))
            {
                if ((string?)result.Attribute("testId") is not { } id || !classes.TryGetValue(id, out var name)
                    || !TimeSpan.TryParse((string?)result.Attribute("duration"), CultureInfo.InvariantCulture, out var duration)
                    || !DateTimeOffset.TryParse((string?)result.Attribute("startTime"), CultureInfo.InvariantCulture, out var start)
                    || !DateTimeOffset.TryParse((string?)result.Attribute("endTime"), CultureInfo.InvariantCulture, out var end))
                    continue;

                var module = ModuleOf(name, applicationName);
                durations[module] = durations.GetValueOrDefault(module) + duration;
                first = first is null || start < first ? start : first;
                last = last is null || end > last ? end : last;
            }

            var tests = first is null ? TimeSpan.Zero : last!.Value - first.Value;
            tests = tests < command ? tests : command;
            var sum = durations.Values.Sum(duration => duration.TotalSeconds);
            return new Run(command - tests, durations.ToDictionary(module => module.Key, module => sum > 0 ? tests * (module.Value.TotalSeconds / sum) : TimeSpan.Zero));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or XmlException)
        {
            return null;
        }
    }

    // The module of a class of tests, the first folder of its namespace after Features, as ModuleScope.IntegrationTestsQuery selects it.
    private static string ModuleOf(string className, string applicationName)
    {
        var features = $"{applicationName}.IntegrationTests.Features.";
        if (!className.StartsWith(features, StringComparison.Ordinal))
            return Outside;

        var dot = className.IndexOf('.', features.Length);
        return dot < 0 ? Outside : className[features.Length..dot];
    }

    private State Load()
    {
        var state = new State();
        string[] lines;
        try
        {
            lines = file is not null && File.Exists(file) ? File.ReadAllLines(file) : [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return state;
        }

        if (lines is not [Header, ..])
            return state;

        foreach (var line in lines.Skip(1))
        {
            var fields = line.Split(' ');
            if (fields.Length < 2 || !double.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
                continue;

            switch (fields)
            {
                case ["start", _]:
                    state.Start = seconds;
                    break;
                case ["module", _, var module]:
                    state.Modules[module] = seconds;
                    break;
                case ["stopped", _, var modules]:
                    state.Stopped.Add((seconds, modules));
                    break;
            }
        }

        return state;
    }

    private void Save(State state)
    {
        if (file is null)
            return;

        static string Seconds(double seconds) => seconds.ToString("0.###", CultureInfo.InvariantCulture);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllLines(file,
            [
                Header,
                $"start {Seconds(state.Start)}",
                .. state.Modules.Select(module => $"module {Seconds(module.Value)} {module.Key}"),
                .. state.Stopped.Select(stopped => $"stopped {Seconds(stopped.Seconds)} {stopped.Modules}"),
            ]);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Without its measure, the next end of a turn starts the tests and stops them at the limit.
        }
    }
}
