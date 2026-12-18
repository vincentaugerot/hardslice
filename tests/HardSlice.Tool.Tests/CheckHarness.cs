namespace HardSlice.Tool.Tests;

// Runs dotnet hardslice check in a temporary solution, with a state directory of its own, as an agent, a human or the pre-commit
// hook does, and returns what they would read: the exit code, the standard output and error.
internal sealed class CheckHarness : IDisposable
{
    public const string FullBuild = "dotnet build Demo.slnx";

    public TemporarySolution Solution { get; } = new();

    public string State { get; } = Directory.CreateTempSubdirectory("hardslice-state-").FullName;

    public string Root => Solution.Root;

    public (int ExitCode, string Output, string Error) Check(FakeRunner runner, params string[] arguments)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var exitCode = Cli.Run(["check", .. arguments], Root, runner, output, error, TextReader.Null, _ => null, State);
        return (exitCode, output.ToString(), error.ToString());
    }

    public void Dispose()
    {
        Solution.Dispose();
        Directory.Delete(State, recursive: true);
    }
}
