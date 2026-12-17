namespace HardSlice.Tool;

// PB-173: whether git runs .githooks/pre-commit of the solution before a commit in this clone, which a human turns on with
// 'git config core.hooksPath .githooks': a targeted check says where the full check runs, before the commit or only in CI.
internal static class PreCommitHook
{
    private const string Folder = ".githooks";

    private static readonly TimeSpan GitTimeout = TimeSpan.FromSeconds(30);

    // True only when git would run that file: core.hooksPath, from any level of the configuration, designates the .githooks folder
    // of the solution, and the hook is there and executable, since git skips one that is not. Any doubt answers false: CI always
    // runs the full check.
    public static bool IsActive(ICommandRunner git, string root)
    {
        try
        {
            var hook = Path.Combine(root, Folder, "pre-commit");
            if (!File.Exists(hook) || (!OperatingSystem.IsWindows() && (File.GetUnixFileMode(hook) & Executable) == 0))
                return false;

            var configured = git.Capture("git", ["config", "--type=path", "--get", "core.hooksPath"], root, GitTimeout);
            var hooksPath = configured.Output.TrimEnd('\r', '\n');
            if (configured.ExitCode != 0 || hooksPath.Length == 0)
                return false;

            // The folder of the solution in the work tree, empty or ending with a slash: git resolves a relative core.hooksPath from
            // the root of the work tree, not from the solution, which may lie in one of its folders.
            var location = git.Capture("git", ["rev-parse", "--show-toplevel", "--show-prefix"], root, GitTimeout);
            if (location.ExitCode != 0 || location.Output.ReplaceLineEndings("\n").Split('\n') is not [{ Length: > 0 } topLevel, var prefix, ..])
                return false;

            // git gives the root of the work tree with its symbolic links resolved: an absolute core.hooksPath may name either form.
            var hooks = Normalized(Path.Combine(topLevel, hooksPath));
            return hooks == Normalized(Path.Combine(topLevel, prefix, Folder)) || hooks == Normalized(Path.Combine(root, Folder));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }

    private const UnixFileMode Executable = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    private static string Normalized(string path)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        return OperatingSystem.IsWindows() ? full.ToUpperInvariant() : full;
    }
}
