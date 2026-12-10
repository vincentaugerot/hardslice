using System.Security.Cryptography;
using System.Text;

namespace HardSlice.Tool;

// PB-147: the end hook runs the full check only when something that the check reads changed since it last passed on the solution.
// The fingerprint of what it reads, in a git work tree only: the version of the tool, the build files of the folders above the
// solution, the files that git sees at the root, in .config/, scripts/, .hardslice/ and every top-level folder that holds a project
// of the .slnx, each by its path and its content, and the TODO(hardslice): markers, which the check also finds in the files that git
// ignores. Its record, one small file per solution beside the counts of StopRetries, holds the fingerprint on which the check last
// passed, and is removed as soon as it fails. Conservative: without git, with an unreadable file or any doubt, there is no fingerprint,
// and the check runs.
internal sealed class PassedCheck(ICommandRunner git, string stateDirectory, string currentDirectory)
{
    public const string NothingChanged = "HardSlice: nothing that the check reads changed since it last passed.";

    private const string Header = "hardslice-passed-check 1";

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

    // The fingerprint of what the full check reads now, or null when it cannot be told: outside git, git failing, a .slnx that is
    // not valid XML, a project outside the solution, a folder where git lists a file (a submodule) or a file that cannot be read.
    public string? Fingerprint()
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

    // Whether the check last passed on this fingerprint.
    public bool PassedOn(string fingerprint)
    {
        if (RecordFile() is not { } file)
            return false;

        try
        {
            return File.Exists(file) && File.ReadAllText(file).Trim() == fingerprint;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // After a check that passed: records the fingerprint read after it, so that a file that the build writes in the scope does not
    // run the next check again, but only when it is the one read before it. A file changed while the check ran, by the user or
    // another agent, was perhaps not seen by the check: nothing is recorded, and the next end runs it again.
    public void Passed(string? before)
    {
        var after = before is null ? null : Fingerprint();
        if (after is null || after != before)
        {
            Forget();
            return;
        }

        try
        {
            Directory.CreateDirectory(stateDirectory);
            File.WriteAllText(RecordFile()!, after);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Without its record, the next end of the agent runs the check again, as before PB-147.
        }
    }

    // After a check that failed: no state is known to pass any more.
    public void Forget()
    {
        if (RecordFile() is not { } file)
            return;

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

    private string? RecordFile() =>
        _solution is { } solution
            ? Path.Combine(stateDirectory, $"passed-{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(solution.Root)))[..16]}.txt")
            : null;

    private string? Compute(Solution solution)
    {
        var inWorkTree = git.Capture("git", ["rev-parse", "--is-inside-work-tree"], solution.Root, GitTimeout);
        if (inWorkTree.ExitCode != 0 || inWorkTree.Output.Trim() != "true")
            return null;

        if (Scope(solution) is not var (folders, whole))
            return null;

        // Tracked files, a deleted one included, and untracked files that git does not ignore, relative to the root of the solution.
        var listed = git.Capture("git", ["ls-files", "--cached", "--others", "--exclude-standard", "-z"], solution.Root, GitTimeout);
        if (listed.ExitCode != 0)
            return null;

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Add(string line) => hash.AppendData(Encoding.UTF8.GetBytes(line + "\n"));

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
            .Where(path => whole || !path.Contains('/') || folders.Contains(path[..path.IndexOf('/')]))
            .Order(StringComparer.Ordinal);
        foreach (var path in paths)
        {
            var file = Path.Combine(solution.Root, path);
            if (Directory.Exists(file))
                return null;
            Add($"file {path} {(File.Exists(file) ? ContentHash(file) : "deleted")}");
        }

        foreach (var marker in TodoMarkers.Find(solution.Root))
            Add($"marker {marker.Path}:{marker.Line}: {marker.Text}");

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    // The top-level folders that the check reads whole: those of HardSlice and every one that holds a project of the .slnx. Whole
    // when a project lies at the root, whose default globs read every folder. Null when the .slnx is not valid XML or a project lies
    // outside the root of the solution.
    private static (HashSet<string> Folders, bool Whole)? Scope(Solution solution)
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
