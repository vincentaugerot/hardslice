using System.Security.Cryptography;
using System.Text;

namespace HardSlice.Tool;

// What lets check --changed and the pre-commit hook run less: the state of the solution on which the check last passed (PB-147).
// The fingerprint of what it reads, in a git work tree only: the version of the tool, the build files of the folders above the
// solution, the files that git sees at the root, in .config/, scripts/, .hardslice/ and every top-level folder that holds a project
// of the .slnx, each by its path and its content, and the TODO(hardslice): markers, which the check also finds in the files that git
// ignores. Its record, one file per solution, holds the fingerprint on which the full check last
// passed, then each line that the fingerprint hashed, and is removed as soon as the full check fails. Conservative: without git, with
// an unreadable file or any doubt, there is no fingerprint, and the check runs.
// PB-150: those lines tell which files changed since then, from which check --changed picks the integration tests of a targeted check
// (ModuleScope).
// PB-172: the full check writes it whoever runs it, an agent, a human or the pre-commit hook. A targeted check that passed has a record
// of its own, with its own lines: it lets the next check --changed without a change skip it, never the check of a commit.
// PB-182: three states may tell what changed, the one of the last targeted check, the one of the last full check and the commit of the
// main branch that the CI checked (CheckedBranch). check --changed compares with the one that leaves the fewest modules to test. Once
// a full check fails, none does until a full check passes: the failure may lie in a module that a targeted check would leave out.
internal sealed class PassedCheck(ICommandRunner git, string stateDirectory, string currentDirectory)
{
    public const string NothingChanged = "HardSlice: nothing that the check reads changed since it last passed.";

    public const string NothingChangedSinceTargeted = "HardSlice: nothing that the check reads changed since the targeted check last passed.";

    // Version 3 since PB-182, whose record holds the text of Program.cs between the fingerprint and its lines.
    private const string Header = "hardslice-passed-check 3";

    private const string ProgramPrefix = "program ";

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

    // What check --changed runs on the state of the solution: nothing when a check already passed on it, the targeted check when
    // what changed since a state that passed is known to reach some modules only, and the full check otherwise.
    public CheckPlan Plan()
    {
        var now = Read();
        if (now is null || _solution is not { } solution)
            return CheckPlan.Full(now, "git does not tell what changed");
        if (PassedOn(now))
            return CheckPlan.Nothing(now, NothingChanged);
        if (TargetedPassedOn(now))
            return CheckPlan.Nothing(now, $"{NothingChangedSinceTargeted} {WhereTheFullCheckRuns()}");
        if (File.Exists(StateFile("failed")))
            return CheckPlan.Full(now, "the last full check failed");

        CheckPlan? best = null;
        string? reason = null;
        foreach (var (since, changed, program) in References(solution, now))
        {
            // Nothing that the check reads changed since the commit that the CI checked, as in a worktree just created.
            if (changed.Count == 0 && !now.HasMarkers)
                return CheckPlan.Nothing(now, $"HardSlice: nothing that the check reads changed since {since}, which CI checks.");

            var scope = ModuleScope.Of(solution, changed, now.Files, path => ReadSource(solution.Root, path), program, out var outside);
            if (scope is null)
                reason ??= outside is null ? null : $"{outside} may change every module";
            else if (best?.Scope is not { } chosen || scope.Tested.Count < chosen.Tested.Count)
                best = new CheckPlan(now, scope, since, AlreadyPassed: null, WhyFull: null);
        }

        return best ?? CheckPlan.Full(now, reason ?? "no check is known to have passed");
    }

    // The states that passed a check, from the nearest one, each with what it is called, the files that changed since and the text that
    // Program.cs had.
    private IEnumerable<(string Since, IReadOnlyList<string> Changed, string? Program)> References(Solution solution, Snapshot now)
    {
        foreach (var file in new[] { TargetedRecordFile, RecordFile })
        {
            if (ChangedSince(file, now) is { Count: > 0 } changed)
                yield return ("the last check that passed", changed, RecordedProgram(file));
        }

        if (CheckedBranch.Find(git, solution.Root) is { } branch
            && branch.Changed(BuildFilesAbove.Contains) is { } inBranch
            && ScannedFolders(solution) is var (folders, whole))
            yield return (branch.Description, [.. inBranch.Where(path => IsRead(path, folders, whole))], branch.Read(ModuleScope.Program(solution)));
    }

    // After a targeted check that passed: the full check runs before the commit only once a human turned the pre-commit hook on.
    public string WhereTheFullCheckRuns() =>
        _solution is { } solution && PreCommitHook.IsActive(git, solution.Root) ? "The full check runs before the commit." : "The full check runs in CI.";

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

    // Whether a targeted check last passed on this state. A full check that ends, whatever its verdict, forgets it.
    public bool TargetedPassedOn(Snapshot? now) => now is not null && Recorded(TargetedRecordFile) is [var targeted, ..] && targeted == now.Fingerprint;

    // Keeps the result of a check that ran from the state read before it: the full check, or a targeted one, which never changes the
    // record of the full check. A targeted check that fails changes nothing: the modules that it tested changed since the states that
    // the next one compares with.
    public void Keep(Snapshot? before, bool targeted, bool passed)
    {
        // A fingerprint read after the check, so that a file that the build writes in the scope does not run the next check again, but
        // only when it is the one read before it. A file changed while the check ran, by the user or another agent, was perhaps not
        // seen by the check: nothing is kept, and the next check --changed runs it again.
        var after = passed && before is not null ? Read() : null;
        var seen = after is not null && after.Fingerprint == before!.Fingerprint ? after : null;

        if (targeted)
        {
            if (seen is not null)
                WriteRecord(TargetedRecordFile, seen);
            return;
        }

        Delete(TargetedRecordFile);
        if (seen is not null)
            WriteRecord(RecordFile, seen);
        else
            Delete(RecordFile);

        // Outside git, every check is full: there is nothing to keep.
        if (!passed && before is not null)
            Write(StateFile("failed"), []);
        else if (seen is not null)
            Delete(StateFile("failed"));
    }

    private void WriteRecord(string? file, Snapshot state) =>
        Write(file, [state.Fingerprint, ProgramPrefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(Program() ?? "")), .. state.Lines]);

    private string? Program() => _solution is { } solution ? ReadSource(solution.Root, ModuleScope.Program(solution)) : null;

    private static string? RecordedProgram(string? file) =>
        Recorded(file) is [_, var program, ..] && program.StartsWith(ProgramPrefix, StringComparison.Ordinal)
            ? Encoding.UTF8.GetString(Convert.FromBase64String(program[ProgramPrefix.Length..]))
            : null;

    // The files, relative to the root of the solution, that were added, changed or deleted since the check of a record passed, from
    // the lines of both fingerprints. Null when there is none, or when what changed is not a file of the solution, such as
    // the version of the tool or a build file above it: then only a full check can tell. The TODO(hardslice): markers are left
    // out, since every mode of the check looks for them in the whole solution.
    private static IReadOnlyList<string>? ChangedSince(string? file, Snapshot now)
    {
        if (Recorded(file) is not [_, _, .. var lines] || lines.Length == 0)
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
            // Without its record, the next check runs in full.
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

    // The same for the last targeted check that passed.
    private string? TargetedRecordFile => StateFile("targeted");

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

        // Tracked files and untracked files that git does not ignore, relative to the root of the solution.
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
            .Distinct(StringComparer.Ordinal)
            .Where(path => IsRead(path, folders, whole))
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

    // Whether the check reads a file, relative to the root of the solution. A file at its root may be one of the build, of the analyzers
    // or of a test, but for those that nothing of them reads: the documents, such as the map of the slices of AGENTS.md, the files of
    // git and those of the containers (PB-182).
    private static bool IsRead(string path, HashSet<string> folders, bool whole)
    {
        if (whole)
            return true;
        return path.Contains('/')
            ? folders.Contains(path[..path.IndexOf('/')])
            : !(path.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
                || path is ".gitignore" or ".gitattributes" or ".dockerignore" or "Dockerfile" or "LICENSE"
                || (path.EndsWith(".yml", StringComparison.Ordinal) || path.EndsWith(".yaml", StringComparison.Ordinal))
                    && (path.StartsWith("compose", StringComparison.Ordinal) || path.StartsWith("docker-compose", StringComparison.Ordinal)));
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

// What check --changed runs, from the state read before: nothing when AlreadyPassed says why, the targeted check of Scope, picked
// from what changed since Since, or the full check, for the reason WhyFull.
internal sealed record CheckPlan(Snapshot? Snapshot, ModuleScope? Scope, string? Since, string? AlreadyPassed, string? WhyFull)
{
    public static CheckPlan Nothing(Snapshot snapshot, string alreadyPassed) => new(snapshot, Scope: null, Since: null, alreadyPassed, WhyFull: null);

    public static CheckPlan Full(Snapshot? snapshot, string? why) => new(snapshot, Scope: null, Since: null, AlreadyPassed: null, why);
}

// The fingerprint of what the full check reads, and the lines it hashed: its version, each build file above the solution, each file
// of its scope by its path and its content, each marker.
internal sealed record Snapshot(string Fingerprint, IReadOnlyList<string> Lines)
{
    public bool HasMarkers => Lines.Any(line => line.StartsWith("marker ", StringComparison.Ordinal));

    // The files of the scope that exist now, relative to the root of the solution.
    public IEnumerable<string> Files =>
        Lines.Where(line => line.StartsWith("file ", StringComparison.Ordinal)).Select(line => line[5..line.LastIndexOf(' ')]);
}
