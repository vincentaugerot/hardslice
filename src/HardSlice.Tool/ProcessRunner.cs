using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace HardSlice.Tool;

internal interface ICommandRunner
{
    // Runs a command in the console of the tool: its output is never captured nor reinterpreted.
    int Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory);

    // Runs a command with its output discarded: true if it exits 0, false if it fails or cannot start.
    bool Succeeds(string fileName, IReadOnlyList<string> arguments, string workingDirectory);

    // Runs a command and returns its exit code with its output and its errors, read in UTF-8, never shown: a command that cannot
    // start exits with CheckCommand.Failure and says why in its errors. With a timeout, a command still running after it is killed
    // with the processes it started, and exits with CheckCommand.Failure, its errors saying so.
    CommandOutput Capture(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TimeSpan? timeout = null);

    // Runs a command as Run does, and stops it with the processes it started once it ran for the limit: its exit code, null when it
    // was stopped, and the lines that it wrote until then, which reach the console or the writer as it writes them.
    LimitedOutput RunWithin(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TimeSpan limit);

    // The same runner, except that Run writes the output and the errors of its commands to the writer, line by line, instead of
    // the console: a hook hands them to the agent on its own streams.
    ICommandRunner WithOutput(TextWriter writer);
}

internal sealed record CommandOutput(int ExitCode, string Output, string Error);

internal sealed record LimitedOutput(int? ExitCode, IReadOnlyList<string> Lines);

internal sealed class ProcessRunner(Func<string, string?> environment, TextWriter? writer = null) : ICommandRunner
{
    // Set by the dotnet muxer for the processes it starts: the muxer that runs this tool, even when 'dotnet' is not on the PATH.
    public const string HostPathVariable = "DOTNET_HOST_PATH";

    // The program to start for the file name: dotnet is the muxer of DOTNET_HOST_PATH when that names a file.
    public static string Resolve(string fileName, Func<string, string?> environment) =>
        fileName == "dotnet" && environment(HostPathVariable) is { Length: > 0 } host && File.Exists(host) ? host : fileName;

    public int Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory)
    {
        try
        {
            return writer is null ? RunInConsole(fileName, arguments, workingDirectory) : RunRedirected(fileName, arguments, workingDirectory, Write) ?? CheckCommand.Failure;
        }
        catch (Win32Exception exception)
        {
            return CannotStart(fileName, exception);
        }
    }

    public LimitedOutput RunWithin(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TimeSpan limit)
    {
        var lines = new List<string>();
        try
        {
            var exitCode = RunRedirected(fileName, arguments, workingDirectory, line =>
            {
                lock (lines)
                    lines.Add(line);
                Write(line);
            }, limit);
            lock (lines)
                return new LimitedOutput(exitCode, [.. lines]);
        }
        catch (Win32Exception exception)
        {
            return new LimitedOutput(CannotStart(fileName, exception), []);
        }
    }

    // The command cannot start, for example dotnet absent from the PATH: a failed step, never a crash of the tool.
    private int CannotStart(string fileName, Win32Exception exception)
    {
        var message = $"error: '{fileName}' cannot start: {exception.Message}";
        if (writer is null)
            Console.Error.WriteLine(message);
        else
            Write(message);
        return CheckCommand.Failure;
    }

    private int RunInConsole(string fileName, IReadOnlyList<string> arguments, string workingDirectory)
    {
        using var console = Process.Start(StartInfo(fileName, arguments, workingDirectory))!;
        console.WaitForExit();
        return console.ExitCode;
    }

    // The time given to a command stopped at its limit to leave the last lines that it wrote, within EndOfTurnBudget.StopTime.
    private static readonly TimeSpan StoppedOutputTimeout = TimeSpan.FromSeconds(2);

    // Null when the command was stopped at the limit.
    private int? RunRedirected(string fileName, IReadOnlyList<string> arguments, string workingDirectory, Action<string> write, TimeSpan? limit = null)
    {
        var startInfo = StartInfo(fileName, arguments, workingDirectory);
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;
        // A hook has read its payload from the standard input: no command may wait on it.
        startInfo.RedirectStandardInput = true;
        using var process = Process.Start(startInfo)!;
        process.StandardInput.Close();
        void Received(object _, DataReceivedEventArgs line)
        {
            if (line.Data is not null)
                write(line.Data);
        }

        process.OutputDataReceived += Received;
        process.ErrorDataReceived += Received;
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        if (limit is { } time && !process.WaitForExit(time))
        {
            Stop(process);
            return null;
        }

        process.WaitForExit();
        return process.ExitCode;
    }

    private static void Stop(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception exception) when (exception is AggregateException or Win32Exception or InvalidOperationException)
        {
            // It exited meanwhile, or one of the processes it started cannot be stopped: what it wrote is read all the same.
        }

        try
        {
            // Its last lines are still in the pipe. A process that would survive it and hold the pipe open never holds the tool.
            using var timeout = new CancellationTokenSource(StoppedOutputTimeout);
            process.WaitForExitAsync(timeout.Token).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            process.CancelOutputRead();
            process.CancelErrorRead();
        }
    }

    public ICommandRunner WithOutput(TextWriter output) => new ProcessRunner(environment, output);

    private void Write(string line)
    {
        var target = writer ?? Console.Out;
        lock (target)
            target.WriteLine(line);
    }

    public bool Succeeds(string fileName, IReadOnlyList<string> arguments, string workingDirectory)
    {
        var startInfo = StartInfo(fileName, arguments, workingDirectory);
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;
        try
        {
            using var process = Process.Start(startInfo)!;
            // Both streams are drained so that a verbose command never blocks on a full pipe.
            process.OutputDataReceived += (_, _) => { };
            process.ErrorDataReceived += (_, _) => { };
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            process.WaitForExit();
            return process.ExitCode == 0;
        }
        catch (Win32Exception)
        {
            // The command is not on the PATH.
            return false;
        }
    }

    public CommandOutput Capture(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TimeSpan? timeout = null)
    {
        var startInfo = StartInfo(fileName, arguments, workingDirectory);
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;
        startInfo.RedirectStandardInput = true;
        startInfo.StandardOutputEncoding = Encoding.UTF8;
        startInfo.StandardErrorEncoding = Encoding.UTF8;
        try
        {
            using var process = Process.Start(startInfo)!;
            process.StandardInput.Close();
            // Both streams are read at once so that a verbose command never blocks on a full pipe.
            var standardOutput = process.StandardOutput.ReadToEndAsync();
            var standardError = process.StandardError.ReadToEndAsync();
            if (timeout is { } limit && !process.WaitForExit(limit))
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit();
                return new CommandOutput(CheckCommand.Failure, "", $"error: '{fileName}' did not exit within {limit.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture)} seconds and was stopped.");
            }

            process.WaitForExit();
            return new CommandOutput(process.ExitCode, standardOutput.GetAwaiter().GetResult(), standardError.GetAwaiter().GetResult());
        }
        catch (Win32Exception exception)
        {
            return new CommandOutput(CheckCommand.Failure, "", $"error: '{fileName}' cannot start: {exception.Message}");
        }
    }

    private ProcessStartInfo StartInfo(string fileName, IReadOnlyList<string> arguments, string workingDirectory)
    {
        var startInfo = new ProcessStartInfo(Resolve(fileName, environment)) { WorkingDirectory = workingDirectory, UseShellExecute = false };
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);
        return startInfo;
    }
}
