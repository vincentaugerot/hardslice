namespace HardSlice.Tool.Tests;

// Records the commands check runs, and answers with the exit code given for the first one that starts with the given text.
internal sealed class FakeRunner : ICommandRunner
{
    private readonly Dictionary<string, int> _exitCodes = [];
    private readonly Dictionary<string, string> _outputs = [];
    private readonly Dictionary<string, Action> _effects = [];

    public List<string> Commands { get; } = [];

    public List<string> WorkingDirectories { get; } = [];

    public FakeRunner Failing(string command, int exitCode, string? output = null)
    {
        _exitCodes[command] = exitCode;
        if (output is not null)
            _outputs[command] = output;
        return this;
    }

    // The commands that start with the given text do what the action does before they exit, as a restore writes the assets files.
    public FakeRunner After(string command, Action effect)
    {
        _effects[command] = effect;
        return this;
    }

    public int Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory) =>
        Record(fileName, arguments, workingDirectory);

    // The output given with the command is in the file, as in a redirected console. Without one, there is no file, as in a terminal.
    public int RunKept(string fileName, IReadOnlyList<string> arguments, string workingDirectory, string file)
    {
        var exitCode = Record(fileName, arguments, workingDirectory);
        var command = Commands[^1];
        if (_outputs.FirstOrDefault(output => command.StartsWith(output.Key, StringComparison.Ordinal)).Value is { } text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }

        return exitCode;
    }

    public bool Succeeds(string fileName, IReadOnlyList<string> arguments, string workingDirectory) =>
        Record(fileName, arguments, workingDirectory) == 0;

    // The timeout of each command run by Capture, in order.
    public List<TimeSpan?> Timeouts { get; } = [];

    // The output given with the command is its standard output.
    public CommandOutput Capture(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TimeSpan? timeout = null)
    {
        Timeouts.Add(timeout);
        var exitCode = Record(fileName, arguments, workingDirectory);
        var command = Commands[^1];
        return new CommandOutput(exitCode, _outputs.FirstOrDefault(output => command.StartsWith(output.Key, StringComparison.Ordinal)).Value ?? "", "");
    }

    private int Record(string fileName, IReadOnlyList<string> arguments, string workingDirectory)
    {
        var command = string.Join(' ', [fileName, .. arguments]);
        Commands.Add(command);
        WorkingDirectories.Add(workingDirectory);
        _effects.FirstOrDefault(effect => command.StartsWith(effect.Key, StringComparison.Ordinal)).Value?.Invoke();
        return _exitCodes.FirstOrDefault(exitCode => command.StartsWith(exitCode.Key, StringComparison.Ordinal)).Value;
    }
}
