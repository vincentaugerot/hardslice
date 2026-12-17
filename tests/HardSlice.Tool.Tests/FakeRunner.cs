namespace HardSlice.Tool.Tests;

// Records the commands check runs, and answers with the exit code given for the first one that starts with the given text,
// after printing the output given with it to the writer of WithOutput.
internal sealed class FakeRunner : ICommandRunner
{
    private readonly Dictionary<string, int> _exitCodes = [];
    private readonly Dictionary<string, string> _outputs = [];
    private readonly List<string> _throwing = [];
    private readonly Dictionary<string, Action> _effects = [];
    private readonly List<string> _stopped = [];
    private TextWriter? _writer;

    public List<string> Commands { get; } = [];

    public List<string> WorkingDirectories { get; } = [];

    public FakeRunner Failing(string command, int exitCode, string? output = null)
    {
        _exitCodes[command] = exitCode;
        if (output is not null)
            _outputs[command] = output;
        return this;
    }

    // The commands that start with the given text throw, as a bug of the tool would.
    public FakeRunner Throwing(string command)
    {
        _throwing.Add(command);
        return this;
    }

    // The commands that start with the given text do what the action does before they exit, as a restore writes the assets files.
    public FakeRunner After(string command, Action effect)
    {
        _effects[command] = effect;
        return this;
    }

    // The commands that start with the given text are stopped at their limit, after printing the output.
    public FakeRunner Stopping(string command, string? output = null)
    {
        _stopped.Add(command);
        if (output is not null)
            _outputs[command] = output;
        return this;
    }

    // Commands run while the writer is set print their output to it: the runner of a hook.
    public ICommandRunner WithOutput(TextWriter writer)
    {
        _writer = writer;
        return this;
    }

    public int Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory) =>
        Record(fileName, arguments, workingDirectory);

    public bool Succeeds(string fileName, IReadOnlyList<string> arguments, string workingDirectory) =>
        Record(fileName, arguments, workingDirectory) == 0;

    // The limit of each command run by RunWithin, in order.
    public List<TimeSpan> Limits { get; } = [];

    public LimitedOutput RunWithin(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TimeSpan limit)
    {
        Limits.Add(limit);
        var exitCode = Record(fileName, arguments, workingDirectory);
        var command = Commands[^1];
        var output = _outputs.FirstOrDefault(output => command.StartsWith(output.Key, StringComparison.Ordinal)).Value;
        return new LimitedOutput(_stopped.Any(prefix => command.StartsWith(prefix, StringComparison.Ordinal)) ? null : exitCode, output?.Split('\n') ?? []);
    }

    // The timeout of each command run by Capture, in order.
    public List<TimeSpan?> Timeouts { get; } = [];

    // The output given with the command is its standard output.
    public CommandOutput Capture(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TimeSpan? timeout = null)
    {
        Timeouts.Add(timeout);
        var exitCode = Record(fileName, arguments, workingDirectory, write: false);
        var command = Commands[^1];
        return new CommandOutput(exitCode, _outputs.FirstOrDefault(output => command.StartsWith(output.Key, StringComparison.Ordinal)).Value ?? "", "");
    }

    private int Record(string fileName, IReadOnlyList<string> arguments, string workingDirectory, bool write = true)
    {
        var command = string.Join(' ', [fileName, .. arguments]);
        Commands.Add(command);
        WorkingDirectories.Add(workingDirectory);
        if (_throwing.Any(prefix => command.StartsWith(prefix, StringComparison.Ordinal)))
            throw new InvalidOperationException($"simulated failure of '{command}'");
        _effects.FirstOrDefault(effect => command.StartsWith(effect.Key, StringComparison.Ordinal)).Value?.Invoke();
        var output = _outputs.FirstOrDefault(output => command.StartsWith(output.Key, StringComparison.Ordinal)).Value;
        if (output is not null && write)
            _writer?.WriteLine(output);
        return _exitCodes.FirstOrDefault(exitCode => command.StartsWith(exitCode.Key, StringComparison.Ordinal)).Value;
    }
}
