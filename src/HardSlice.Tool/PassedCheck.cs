using System.Security.Cryptography;
using System.Text;

namespace HardSlice.Tool;

// PB-147: the end hook runs the full check only when something that the check reads changed since it last passed on the solution.
// The fingerprint of what it reads, in a git work tree only: the version of the tool, the build files of the folders above the
// solution, the files that git sees at the root, in .config/, scripts/, .hardslice/ and every top-level folder that holds a project
// of the .slnx, each by its path and its content, hardslice.json even when git ignores it, and the TODO(hardslice): markers, which the
// check also finds in the files that git ignores. Its record, one file per solution beside the counts of StopRetries, holds the
// fingerprint on which the full check last passed, then each line that the fingerprint hashed, and is removed as soon as the full
// check fails. Conservative: without git, with an unreadable file or any doubt, there is no fingerprint, and the check runs.
// PB-150: those lines tell which files changed since the full check last passed, from which the end hook picks the integration tests
// of a targeted check (ModuleScope). A targeted check never writes the record: only a full check that passed does.
// PB-172: the full check writes it whoever runs it, 'dotnet hardslice check', the pre-commit hook or the end hook, so that the end of
// the agent does not repeat the check that the agent just passed. A targeted check that passed has a record of its own, for its own
// fingerprint and the full check that it completes: it lets the next end without a change skip it, never the check of a commit.
// PB-173: 'dotnet hardslice check --changed' and the end hook take the same decision here (Plan), so that the agent runs during its
// work the check that the end of its turn would run, which is then not repeated.
// PB-174: a check that passed but for the integration tests that the limit of the end of a turn left out is no check that passed. It
// has a record of its own, with what it left out, so that a turn that changes nothing does not run it again and says it again.
// PB-176: so has the check of the level light, which runs no test. A higher level runs what the last check left out, without any other
// change, and settings that can no longer be followed stop the check after one that passed: the fingerprint always reads hardslice.json.
internal sealed class PassedCheck(ICommandRunner git, string stateDirectory, string currentDirectory)
{
    public const string NothingChanged = "HardSlice: nothing that the check reads changed since it last passed.";

    public const string NothingChangedSinceTargeted = "HardSlice: nothing that the check reads changed since the targeted check last passed.";

    public const string NothingChangedSinceDeferred = "HardSlice: nothing that the check reads changed since it last ran.";

    // Version 2 since PB-150, whose record holds the lines of the fingerprint after it.
    private const string Header = "hardslice-passed-check 2";

    private const string FilePrefix = "file ";

    private const string MarkerPrefix = "marker ";

    // The folders of HardSlice at the root of the solution: the tool manifest, the check scripts and the recorded generation.
    private static readonly string[] HardSliceFolders = [".config", "scripts", ".hardslice"];

    // The files that MSBuild, the SDK and NuGet read in a folder above the solution, as they probe them, with each casing of NuGet.
    private static readonly string[] BuildFilesAbove =
    [
        "Directory.Build.props", "Directory.Build.targets", "Directory.Build.rsp", "Directory.Packages.props",
        "Directory.Solution.props", "Directory.Solution.targets", "global.json", "nuget.config", "NuGet.Config", "NuGet.config",
    ];

    private static readonly TimeSpan GitTimeout = TimeSpan.FromSeconds(30);

    private readonly Solution? _solution = Solution.Find(currentDirectory, TextWriter.Null);

    // What the full check reads now, or null when it cannot be told: outside git, git failing, a .slnx that is not valid XML, a
    // project outside the solution, a folder where git lists a file (a submodule) or a file that cannot be read.
    public Snapshot? Read()
    {
        if (_solution is not { } solution)
            return null;

        try
        {
            return Compute(solution);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // What the end hook and check --changed run on the state of the solution: nothing when a check already passed on it, the targeted
    // check when only module folders changed since the full check last passed, and the full check otherwise.
    public CheckPlan Plan()
    {
        var now = Read();
        if (PassedOn(now))
            return new CheckPlan(now, Scope: null, NothingChanged);

        if (TargetedPassedOn(now))
            return new CheckPlan(now, Scope: null, $"{NothingChangedSinceTargeted} {WhereTheFullCheckRuns()}");

        return now is not null && Recorded(DeferredRecordFile) is [var deferred, var settings, var message]
            && deferred == now.Fingerprint && settings == Settings?.ToString()
            ? new CheckPlan(now, Scope: null, $"{NothingChangedSinceDeferred} {message} {WhereTheFullCheckRuns()}")
            : new CheckPlan(now, Scope(now), AlreadyPassed: null);
    }

    // The limit of the end of a turn at the level standard, for the check that Plan gave, from the start of this object on.
    public EndOfTurnBudget Budget(CheckPlan plan, TimeSpan limit)
    {
        var changed = plan.Scope ?? (_solution is { } solution && plan.Snapshot is { } now
            ? ModuleScope.OfModules(solution, ChangedSincePassed(now) ?? Uncommitted(solution), now.Files, path => ReadSource(solution.Root, path))
            : null);
        return new EndOfTurnBudget(limit, Durations, changed, _started);
    }

    // What the end of a turn runs in the solution, or null when hardslice.json holds no setting that can be followed: the check says why.
    public EndOfTurn? Settings => _solution is { } solution ? EndOfTurn.Read(solution.Root).Settings : null;

    // The durations of the integration tests that the last checks measured.
    public TestDurations Durations => new(StateFile("durations"));

    private readonly long _started = TimeProvider.System.GetTimestamp();

    // Without a full check that passed, what the turn changed is told by git alone, since the last commit. It only picks the modules
    // whose tests run, with those of their readers, when every one does not hold in the limit, and the message names the others.
    private string[] Uncommitted(Solution solution)
    {
        var tracked = git.Capture("git", ["diff", "--name-only", "--no-renames", "--relative", "-z", "HEAD"], solution.Root, GitTimeout);
        var untracked = git.Capture("git", ["ls-files", "--others", "--exclude-standard", "-z"], solution.Root, GitTimeout);
        return tracked.ExitCode != 0 || untracked.ExitCode != 0
            ? []
            : (tracked.Output + untracked.Output).Split('\0', StringSplitOptions.RemoveEmptyEntries);
    }

    // After a targeted check that passed: the full check runs before the commit only once a human turned the pre-commit hook on.
    public string WhereTheFullCheckRuns() =>
        _solution is { } solution && PreCommitHook.IsActive(git, solution.Root) ? "The full check runs before the commit." : "The full check runs in CI.";

    // The modules of a targeted check, or null for the full check: outside git, without a full check that passed, or when a file
    // changed since lies outside every module folder.
    private ModuleScope? Scope(Snapshot? now) =>
        _solution is { } solution && now is not null && ChangedSincePassed(now) is { } changed
            ? ModuleScope.Of(solution, changed, now.Files, path => ReadSource(solution.Root, path))
            : null;

    private static string? ReadSource(string root, string path)
    {
        try
        {
            return File.ReadAllText(Path.Combine(root, path));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // Whether the full check last passed on this state. Never when the state is unknown.
    public bool PassedOn(Snapshot? now) => now is not null && Recorded(RecordFile) is [var recorded, ..] && recorded == now.Fingerprint;

    // Whether a targeted check last passed on this state, since the full check that it completes: once a full check fails, or passes
    // on another state, what it left out is no longer known to pass.
    public bool TargetedPassedOn(Snapshot? now) =>
        now is not null && Recorded(TargetedRecordFile) is [var targeted, var full] && targeted == now.Fingerprint
        && Recorded(RecordFile) is [var recorded, ..] && recorded == full;

    // Keeps the result of a check that ran from the state read before it: the full check, or a targeted one, which never changes the
    // record of the full check. deferred says which tests the level or the limit of the end of a turn left out of a check that passed
    // but for them: neither record changes then, so that the next end still knows what changed since the full check last passed.
    public void Keep(Snapshot? before, bool targeted, bool passed, DeferredTests? deferred = null)
    {
        // A fingerprint read after the check, so that a file that the build writes in the scope does not run the next check again, but
        // only when it is the one read before it. A file changed while the check ran, by the user or another agent, was perhaps not
        // seen by the check: nothing is kept, and the next end runs it again.
        var after = passed && before is not null ? Read() : null;
        var seen = after is not null && after.Fingerprint == before!.Fingerprint ? after : null;

        if (passed && deferred is not null)
        {
            if (seen is not null)
                Write(DeferredRecordFile, [seen.Fingerprint, deferred.Settings.ToString(), deferred.Message]);
            else
                Delete(DeferredRecordFile);
            return;
        }

        Delete(DeferredRecordFile);
        if (targeted)
        {
            if (seen is not null && Recorded(RecordFile) is [var full, ..])
                Write(TargetedRecordFile, [seen.Fingerprint, full]);
            else
                Delete(TargetedRecordFile);
            return;
        }

        Delete(TargetedRecordFile);
        if (seen is not null)
            Write(RecordFile, [seen.Fingerprint, .. seen.Lines]);
        else
            Delete(RecordFile);
    }

    // The files, relative to the root of the solution, that were added, changed or deleted since the full check last passed, from
    // the lines of both fingerprints. Null when no full check passed, or when what changed is not a file of the solution, such as
    // the version of the tool or a build file above it: then only a full check can tell. The TODO(hardslice): markers are left
    // out, since every mode of the check looks for them in the whole solution.
    public IReadOnlyList<string>? ChangedSincePassed(Snapshot now)
    {
        if (Recorded(RecordFile) is not [_, .. var lines] || lines.Length == 0)
            return null;

        var before = lines.Where(line => !line.StartsWith(MarkerPrefix, StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);
        var after = now.Lines.Where(line => !line.StartsWith(MarkerPrefix, StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);
        var changed = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var line in before.Except(after).Concat(after.Except(before)))
        {
            if (FilePath(line) is not { } path)
                return null;
            changed.Add(path);
        }

        return [.. changed];
    }

    // 'file <path> <hash>', the path holding spaces perhaps, the hash never.
    private static string? FilePath(string line) =>
        line.StartsWith(FilePrefix, StringComparison.Ordinal) && line.LastIndexOf(' ') is var end && end > FilePrefix.Length
            ? line[FilePrefix.Length..end]
            : null;

    // The lines of a record, the fingerprint on which its check last passed first; null when there is none or it cannot be read.
    private static string[]? Recorded(string? file)
    {
        if (file is null)
            return null;

        try
        {
            return File.Exists(file) ? File.ReadAllText(file).ReplaceLineEndings("\n").TrimEnd('\n').Split('\n') : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private void Write(string? file, IEnumerable<string> lines)
    {
        if (file is null)
            return;

        try
        {
            Directory.CreateDirectory(stateDirectory);
            File.WriteAllText(file, string.Join("\n", lines) + "\n");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Without its record, the next end of the agent runs the check again, as before PB-147.
        }
    }

    private static void Delete(string? file)
    {
        try
        {
            if (File.Exists(file))
                File.Delete(file);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A record that cannot be removed only matches the state on which the check passed.
        }
    }

    // The fingerprint on which the full check last passed, then its lines.
    private string? RecordFile => StateFile("passed");

    // The fingerprint on which a targeted check last passed, then that of the full check from which it picked its tests.
    private string? TargetedRecordFile => StateFile("targeted");

    // The fingerprint on which a check passed but for the tests that the level or the limit of the end of a turn left out, then these
    // settings and its message.
    private string? DeferredRecordFile => StateFile("deferred");

    private string? StateFile(string name) =>
        _solution is { } solution
            ? Path.Combine(stateDirectory, $"{name}-{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(solution.Root)))[..16]}.txt")
            : null;

    private Snapshot? Compute(Solution solution)
    {
        var inWorkTree = git.Capture("git", ["rev-parse", "--is-inside-work-tree"], solution.Root, GitTimeout);
        if (inWorkTree.ExitCode != 0 || inWorkTree.Output.Trim() != "true")
            return null;

        if (ScannedFolders(solution) is not var (folders, whole))
            return null;

        // Tracked files and untracked files that git does not ignore, relative to the root of the solution, and hardslice.json, which
        // the check reads even when git ignores it.
        var listed = git.Capture("git", ["ls-files", "--cached", "--others", "--exclude-standard", "-z"], solution.Root, GitTimeout);
        if (listed.ExitCode != 0)
            return null;

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var lines = new List<string>();
        void Add(string line)
        {
            hash.AppendData(Encoding.UTF8.GetBytes(line + "\n"));
            lines.Add(line);
        }

        Add(Header);
        Add($"tool {ToolVersion.Current}");
        for (var directory = Directory.GetParent(solution.Root); directory is not null; directory = directory.Parent)
        {
            foreach (var name in BuildFilesAbove)
            {
                var file = Path.Combine(directory.FullName, name);
                if (File.Exists(file))
                    Add($"above {file} {ContentHash(file)}");
            }
        }

        var paths = listed.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Append(SettingsMerge.FileName)
            .Distinct(StringComparer.Ordinal)
            .Where(path => whole || !path.Contains('/') || folders.Contains(path[..path.IndexOf('/')]))
            .Order(StringComparer.Ordinal);
        foreach (var path in paths)
        {
            // A path on several lines would break the lines of the record.
            var file = Path.Combine(solution.Root, path);
            if (Directory.Exists(file) || path.Contains('\n') || path.Contains('\r'))
                return null;

            // A tracked file that was deleted has no line, staged or not: its line is gone from the fingerprint, which says it, and the
            // commit that records its deletion does not change what the check reads.
            if (File.Exists(file))
                Add($"{FilePrefix}{path} {ContentHash(file)}");
        }

        foreach (var marker in TodoMarkers.Find(solution.Root))
            Add($"{MarkerPrefix}{marker.Path}:{marker.Line}: {marker.Text}");

        return new Snapshot(Convert.ToHexString(hash.GetHashAndReset()), lines);
    }

    // The top-level folders that the check reads whole: those of HardSlice and every one that holds a project of the .slnx. Whole
    // when a project lies at the root, whose default globs read every folder. Null when the .slnx is not valid XML or a project lies
    // outside the root of the solution.
    private static (HashSet<string> Folders, bool Whole)? ScannedFolders(Solution solution)
    {
        if (RestoreState.Projects(solution) is not { } projects)
            return null;

        var folders = new HashSet<string>(HardSliceFolders, StringComparer.OrdinalIgnoreCase);
        var whole = false;
        foreach (var project in projects)
        {
            var segments = project.Split('/');
            if (Path.IsPathRooted(project) || segments.Contains(".."))
                return null;

            var meaningful = segments.SkipWhile(segment => segment == ".").ToArray();
            if (meaningful.Length <= 1)
                whole = true;
            else
                folders.Add(meaningful[0]);
        }

        return (folders, whole);
    }

    private static string ContentHash(string file)
    {
        using var stream = File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}

// What the end hook and check --changed run, from the state read before: nothing when AlreadyPassed says why, the targeted check of
// Scope, or the full check without one.
internal sealed record CheckPlan(Snapshot? Snapshot, ModuleScope? Scope, string? AlreadyPassed);

// The fingerprint of what the full check reads, and the lines it hashed: its version, each build file above the solution, each file
// of its scope by its path and its content, each marker.
internal sealed record Snapshot(string Fingerprint, IReadOnlyList<string> Lines)
{
    // The files of the scope that exist now, relative to the root of the solution.
    public IEnumerable<string> Files =>
        Lines.Where(line => line.StartsWith("file ", StringComparison.Ordinal)).Select(line => line[5..line.LastIndexOf(' ')]);
}
