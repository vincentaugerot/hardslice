namespace HardSlice.Tool;

// PB-182: the commit of the main branch of origin from which the work started, the merge base of HEAD, whose full check is the one of
// the CI. A new clone or worktree, where no check ever passed, compares its files with it instead of paying the full check first.
// When the CI is red on that commit, the targeted check may leave out a test that fails there: the CI says so on both.
internal sealed class CheckedBranch(ICommandRunner git, string root, string name, string commit, string prefix)
{
    private static readonly TimeSpan GitTimeout = TimeSpan.FromSeconds(30);

    // Such as 'origin/main (1a2b3c4)'.
    public string Description => $"{name} ({commit[..Math.Min(7, commit.Length)]})";

    // Null without a remote named origin whose main branch was fetched, or without a common commit, as in a shallow clone.
    public static CheckedBranch? Find(ICommandRunner git, string root)
    {
        string? Line(params string[] arguments) =>
            git.Capture("git", arguments, root, GitTimeout) is { ExitCode: 0 } result && result.Output.Trim() is { Length: > 0 } line ? line : null;

        // The folder of the solution in its repository, empty at its root: git says nothing then.
        if (git.Capture("git", ["rev-parse", "--show-prefix"], root, GitTimeout) is not { ExitCode: 0 } location)
            return null;

        foreach (var name in new[] { Line("symbolic-ref", "--quiet", "--short", "refs/remotes/origin/HEAD"), "origin/main", "origin/master" })
        {
            if (name is not null
                && Line("rev-parse", "--verify", "--quiet", $"refs/remotes/{name}^{{commit}}") is not null
                && Line("merge-base", "HEAD", $"refs/remotes/{name}") is { } commit)
                return new CheckedBranch(git, root, name, commit, location.Output.TrimEnd('\r', '\n'));
        }

        return null;
    }

    // The files of the solution, relative to its root, that differ from the commit, committed or not, the untracked ones included.
    // Null when git fails, or when a build file of a folder above the solution changed: every project reads it.
    public IReadOnlyList<string>? Changed(Func<string, bool> isBuildFileAbove)
    {
        var tracked = git.Capture("git", ["diff", "--name-only", "--no-renames", "--no-ext-diff", "--no-relative", "-z", commit, "--"], root, GitTimeout);
        var untracked = git.Capture("git", ["ls-files", "--others", "--exclude-standard", "-z"], root, GitTimeout);
        if (tracked.ExitCode != 0 || untracked.ExitCode != 0)
            return null;

        var changed = new SortedSet<string>(untracked.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
        foreach (var path in tracked.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            if (path.StartsWith(prefix, StringComparison.Ordinal))
                changed.Add(path[prefix.Length..]);
            else if (prefix.StartsWith(path[..(path.LastIndexOf('/') + 1)], StringComparison.Ordinal) && isBuildFileAbove(path[(path.LastIndexOf('/') + 1)..]))
                return null;
        }

        return [.. changed];
    }

    // The text of a file of the solution at the commit, or null when it did not exist.
    public string? Read(string path) =>
        git.Capture("git", ["show", $"{commit}:{prefix}{path}"], root, GitTimeout) is { ExitCode: 0 } result ? result.Output : null;
}
