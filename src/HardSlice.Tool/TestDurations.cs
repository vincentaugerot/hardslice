using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace HardSlice.Tool;

// PB-174: how long the integration tests of each module took the last time that they passed, in any check, for the end of a turn to
// choose those that hold in its limit (EndOfTurnBudget). One file per solution, beside the records of PassedCheck: the start of a run,
// such as the one of the container of the database, then the share of each module and of the tests outside every module in the rest
// of its wall time, and the tests stopped at the limit with the time that they had, how many times in a row and when. Best effort: a
// file that cannot be read measures nothing, and one that cannot be written keeps the last measure.
internal sealed class TestDurations(string? file, TimeProvider? clock = null)
{
    // Version 2 since PB-176, which tells the tests outside every module among those stopped, how many times and when.
    private const string Header = "hardslice-test-durations 2";

    // The key of the tests outside every module, which no module, an identifier, can take.
    private const string Outside = "-";

    // Every integration test, where a list of modules is kept.
    private const string All = "*";

    // The runs stopped that are kept, the last ones.
    private const int MaxStopped = 20;

    // The same tests last a little more or less from one run to the next: with as much time, give or take, they would be stopped again.
    private const double Tolerance = 1.1;

    // What stopped tests may have been the machine or the network: past this time, they may start again.
    private static readonly TimeSpan StoppedFor = TimeSpan.FromDays(1);

    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    // A run of integration tests that passed: the time before its first test and after its last one, then the share of each module,
    // and of the tests outside every module, in the time between them.
    internal sealed record Run(TimeSpan Start, IReadOnlyDictionary<string, TimeSpan> Modules);

    private sealed class State
    {
        public double Start { get; set; }

        public SortedDictionary<string, double> Modules { get; } = new(StringComparer.Ordinal);

        public List<Stop> Stopped { get; } = [];
    }

    // Tests stopped Times times in a row, the longest one after Seconds, the last one at At, in seconds since the Unix epoch.
    private sealed record Stop(double Seconds, int Times, long At, string Names)
    {
        public bool IsPartOf(IReadOnlyList<string>? names) => names is null || (Names != All && Names.Split(',').All(names.Contains));
    }

    // The names of the tests of a scope, its modules and those outside every module, or null for every integration test.
    private static IReadOnlyList<string>? Names(ModuleScope? scope) =>
        scope is null ? null : scope.OutsideModules ? [.. scope.Tested, Outside] : scope.Tested;

    // The least that the integration tests of the scope are known to last, every one when it is null. Null without any measure of
    // them. A module never measured adds nothing: its tests start, and are stopped at the limit.
    public TimeSpan? AtLeast(ModuleScope? scope)
    {
        var state = Load();
        var names = Names(scope);
        var known = state.Modules.Where(module => names is null || names.Contains(module.Key)).ToArray();
        return known.Length == 0 ? null : TimeSpan.FromSeconds(state.Start + known.Sum(module => module.Value));
    }

    // What the integration tests of the scope should last, every one when it is null: one of the modules that have integration tests, or
    // the tests outside them, counts as the average module when it was never measured. So the measure of a few modules tells that those
    // of a large application do not hold in the limit, without starting them to see. Null without any measure.
    public TimeSpan? Expected(ModuleScope? scope, IReadOnlyList<string> modules)
    {
        var state = Load();
        if (state.Modules.Count == 0)
            return null;

        var names = Names(scope);
        var unknown = modules.Append(Outside).Count(module => (names is null || names.Contains(module)) && !state.Modules.ContainsKey(module));
        var average = state.Modules.Values.Where(seconds => seconds > 0).DefaultIfEmpty().Average();
        return (AtLeast(scope) ?? TimeSpan.FromSeconds(state.Start)) + TimeSpan.FromSeconds(unknown * average);
    }

    // Whether every integration test of the scope was measured.
    public bool Measured(ModuleScope scope) => Names(scope)!.All(Load().Modules.ContainsKey);

    // Whether the tests of the scope, every one when it is null, or some of them alone, were stopped that many times with about as much
    // time as now, less than a day ago, and never ran to their end since.
    public bool WereStopped(ModuleScope? scope, TimeSpan left, int times = 1) =>
        Load().Stopped.Any(stopped => stopped.Times >= times && left.TotalSeconds <= stopped.Seconds * Tolerance && stopped.IsPartOf(Names(scope)));

    // Keeps a run that passed, of the tests of the scope, or of every one when it is null.
    public void Keep(ModuleScope? scope, Run run)
    {
        var state = scope is null ? new State() : Load();
        // Tests stopped before anything was measured may have waited for the download of the image of the database: from now on, what
        // they should last (Expected) says more.
        if (state.Modules.Count == 0)
            state.Stopped.Clear();
        state.Start = run.Start.TotalSeconds;
        var names = Names(scope) ?? [.. run.Modules.Keys.Union([Outside])];
        foreach (var module in names)
            state.Modules[module] = run.Modules.GetValueOrDefault(module).TotalSeconds;
        state.Stopped.RemoveAll(stopped => stopped.IsPartOf(names));
        Save(state);
    }

    // Keeps that the tests of the scope were stopped after the time that was left to them. A try with less time keeps the longest one:
    // forgetting it would start the same tests again each time that the other steps leave a little more.
    public void KeepStopped(ModuleScope? scope, TimeSpan after)
    {
        var state = Load();
        var names = Names(scope) is { } some ? string.Join(',', some) : All;
        // Those stopped before with clearly less time were never given this one.
        var before = state.Stopped.FirstOrDefault(stopped => stopped.Names == names && after.TotalSeconds <= stopped.Seconds * Tolerance);
        state.Stopped.RemoveAll(stopped => stopped.Names == names);
        state.Stopped.Add(new Stop(Math.Max(after.TotalSeconds, before?.Seconds ?? 0), (before?.Times ?? 0) + 1, _clock.GetUtcNow().ToUnixTimeSeconds(), names));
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

        var oldest = (_clock.GetUtcNow() - StoppedFor).ToUnixTimeSeconds();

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
                case ["stopped", _, var times, var at, var names]
                    when int.TryParse(times, CultureInfo.InvariantCulture, out var count) && long.TryParse(at, CultureInfo.InvariantCulture, out var time) && time > oldest:
                    state.Stopped.Add(new Stop(seconds, count, time, names));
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
                .. state.Stopped.Select(stopped => string.Create(CultureInfo.InvariantCulture, $"stopped {Seconds(stopped.Seconds)} {stopped.Times} {stopped.At} {stopped.Names}")),
            ]);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Without its measure, the next end of a turn starts the tests and stops them at the limit.
        }
    }
}
