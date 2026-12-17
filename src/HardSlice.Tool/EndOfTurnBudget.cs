namespace HardSlice.Tool;

// PB-174: what is left of the limit of the check at the end of a turn, at the level standard (EndOfTurn), and which integration tests
// hold in it. The other steps always run, whatever they take.
// PB-176: when the integration tests planned do not hold in what is left, those outside every module are left out first, then those
// of the modules that only read the ones changed, then all of them. What the last runs measured says it (TestDurations). Without a
// measure, tests start and are stopped at the limit, then give way to fewer tests instead of taking the same time for nothing at
// each end of a turn.
// changed holds the modules changed and their readers, known even when the check planned every integration test, as after a slice and
// its migration, or null when nothing tells them. started is the time stamp of the start of the check, its fingerprint included.
internal sealed class EndOfTurnBudget(TimeSpan limit, TestDurations durations, ModuleScope? changed, long started, TimeProvider? clock = null)
{
    // Kept out of the time given to the tests, so that stopping them, with the processes that they started, and the steps after them
    // hold in the limit too.
    public static readonly TimeSpan StopTime = TimeSpan.FromSeconds(3);

    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public TimeSpan Limit => limit;

    // The time that integration tests may still take.
    public TimeSpan Left => limit - StopTime - _clock.GetElapsedTime(started);

    // The integration tests to start, all of them when Scope is null, or none. planned is the scope of the check, null for the full
    // one, and modules holds those of the solution that have integration tests.
    public (bool Run, ModuleScope? Scope) Choose(ModuleScope? planned, IReadOnlyList<string> modules)
    {
        var left = Left;
        if (left <= TimeSpan.Zero)
            return (false, null);

        var readers = (planned ?? changed) is { Tested.Count: > 0 } scope ? scope with { OutsideModules = false } : null;
        var changedAlone = readers is { Changed.Count: > 0 } && readers.Tested.Except(readers.Changed, StringComparer.Ordinal).Any()
            ? readers with { Tested = readers.Changed }
            : null;
        var smallest = changedAlone ?? readers ?? planned;

        // One slow run, such as the first one, which downloads the image of the database, never leaves the smallest scope out: it starts
        // once more before it counts as too long.
        bool Stopped(ModuleScope? candidate) => durations.WereStopped(candidate, left, times: candidate == smallest ? 2 : 1);

        if (!(durations.Expected(planned, modules) > left) && !Stopped(planned))
            return (true, planned);

        // Every module without the tests outside them, only once each one was measured: nothing else says that so many tests hold.
        if (planned is null && modules.Count > 0)
        {
            var everyModule = new ModuleScope([], modules, OutsideModules: false);
            if (durations.Measured(everyModule) && !(durations.AtLeast(everyModule) > left) && !Stopped(everyModule))
                return (true, everyModule);
        }

        foreach (var candidate in new[] { readers, changedAlone })
        {
            if (candidate is not null && !(durations.AtLeast(candidate) > left) && !Stopped(candidate))
                return (true, candidate);
        }

        return (false, null);
    }
}

// What the level of the end of a turn left to the full check, in CI or before the commit, in a check whose other steps passed: every
// test at the level light, and at the level standard the integration tests outside every module, with those of the modules Left. Ran
// holds the modules whose integration tests passed, and Stopped says that tests started and were stopped at the limit.
internal sealed record DeferredTests(EndOfTurn Settings, IReadOnlyList<string> Ran, IReadOnlyList<string> Left, bool Stopped = false)
{
    public string Message
    {
        get
        {
            const string command = "Run scripts/check.sh to run them.";
            var level = $"the end of a turn is at the level {Settings.LevelName}";
            if (Settings.Level == EndOfTurnLevel.Light)
                return $"The build with its rules passed, and no {TodoMarkers.Marker} marker is left. The tests did not run: {level} ({EndOfTurn.LevelSetting} of hardslice.json). {command}";

            var passed = Ran.Count == 0
                ? "The build, the unit tests and the architecture tests passed."
                : $"The build, the unit tests, the architecture tests and the integration tests of {CheckCommand.Modules(Ran)} passed.";
            var left = (Ran.Count, Left.Count) switch
            {
                (0, 0) => "The integration tests",
                (_, 0) => "The integration tests outside every module",
                _ => $"The integration tests of {CheckCommand.Modules(Left)} and those outside every module",
            };
            var reason = Settings.Limit == TimeSpan.Zero
                ? $"{level}, with {EndOfTurn.LimitSetting} of hardslice.json at 0"
                : $"{level}, limited to {Settings.Limit?.TotalSeconds:0} s (endOfTurn of hardslice.json)";
            return $"{passed} {left} did not run{(Stopped ? " to their end" : "")}: {reason}. {command}";
        }
    }
}
