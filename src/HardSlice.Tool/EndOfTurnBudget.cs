namespace HardSlice.Tool;

// PB-174: what is left of the limit of the check at the end of a turn (EndOfTurnLimit), and which integration tests hold in it. The
// build, the unit and architecture tests and the search for the markers always run, whatever they take. The integration tests that
// the check planned run when nothing says that they last longer than what is left: otherwise those of the modules changed alone,
// without their readers, then none. What the last runs measured says it (TestDurations), and without a measure they start, to be
// stopped at the limit.
// started is the time stamp of the start of the check, its fingerprint included. changed holds the modules changed, known even when the check planned every integration test, as after a slice and its migration.
internal sealed class EndOfTurnBudget(TimeSpan limit, TestDurations durations, IReadOnlyList<string> changed, long started, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public TimeSpan Limit => limit;

    public TimeSpan Left => limit - _clock.GetElapsedTime(started);

    // The integration tests to start, all of them when Scope is null, or none. planned is the scope of the check, null for the full
    // one, and modules holds those of the solution that have integration tests.
    public (bool Run, ModuleScope? Scope) Choose(ModuleScope? planned, IReadOnlyList<string> modules)
    {
        var left = Left;
        if (left <= TimeSpan.Zero)
            return (false, null);

        var changedAlone = planned?.Changed ?? changed;
        var reduced = changedAlone.Count > 0 && (planned?.Tested ?? modules).Except(changedAlone, StringComparer.Ordinal).Any()
            ? new ModuleScope(changedAlone, changedAlone)
            : null;

        // Tests stopped at the limit only give way to fewer tests: the last ones always start without a measure, so that one slow run,
        // such as the first one, which pulls the image of the database, never leaves them out for good.
        if (!(durations.AtLeast(planned?.Tested) > left) && (reduced is null || !durations.WereStopped(planned?.Tested, left)))
            return (true, planned);

        return reduced is not null && !(durations.AtLeast(reduced.Tested) > left) ? (true, reduced) : (false, null);
    }
}

// The integration tests that the check at the end of a turn left to the full one, in CI or before the commit: those of the modules
// Left, and those outside every module when none of the planned ones ran to their end. Ran holds the modules whose tests passed.
internal sealed record DeferredTests(IReadOnlyList<string> Ran, IReadOnlyList<string> Left, bool Stopped, TimeSpan Limit)
{
    public string Message
    {
        get
        {
            var passed = Ran.Count == 0
                ? "The build, the unit tests and the architecture tests passed."
                : $"The build, the unit tests, the architecture tests and the integration tests of {CheckCommand.Modules(Ran)} passed.";
            var left = Left.Count == 0
                ? "The integration tests"
                : $"The integration tests of {CheckCommand.Modules(Left)}{(Ran.Count == 0 ? " and those outside every module" : "")}";
            var reason = Limit == TimeSpan.Zero
                ? $"{EndOfTurnLimit.Setting} of hardslice.json is 0"
                : $"the check at the end of a turn is limited to {Limit.TotalSeconds:0} s ({EndOfTurnLimit.Setting} of hardslice.json)";
            return $"{passed} {left} {(Stopped ? "were stopped before their end" : "did not run")}: {reason}. Run scripts/check.sh to run them.";
        }
    }
}
