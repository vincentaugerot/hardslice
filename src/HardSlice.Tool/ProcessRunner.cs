using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace HardSlice.Tool;

internal interface ICommandRunner
{
    // Runs a command in the console of the tool: its output is never captured nor reinterpreted.
    int Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory);

    // Runs a command as Run does and, when the console of the tool is redirected, as by an agent, a pipe or CI, also writes its
    // standard output to the file, byte for byte. In a terminal, where a command draws its progress and its colors only when it writes to
    // the terminal itself, it writes no file. A file that cannot be written never fails the command.
    int RunKept(string fileName, IReadOnlyList<string> arguments, string workingDirectory, string file);

    // Runs a command with its output discarded: true if it exits 0, false if it fails or cannot start.
    bool Succeeds(string fileName, IReadOnlyList<string> arguments, string workingDirectory);

    // Runs a command and returns its exit code with its output and its errors, read in UTF-8, never shown: a command that cannot
    // start exits with CheckCommand.Failure and says why in its errors. With a timeout, a command still running after it is killed
    // with the processes it started, and exits with CheckCommand.Failure, its errors saying so.
    CommandOutput Capture(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TimeSpan? timeout = null);
}

internal sealed record CommandOutput(int ExitCode, string Output, string Error);

internal sealed class ProcessRunner(Func<string, string?> environment) : ICommandRunner
{
    // Set by the dotnet muxer for the processes it starts: the muxer that runs this tool, even when 'dotnet' is not on the PATH.
    public const string HostPathVariable = "DOTNET_HOST_PATH";

    // The program to start for the file name: dotnet is the muxer of DOTNET_HOST_PATH when that names a file.
    public static string Resolve(string fileName, Func<string, string?> environment) =>
        fileName == "dotnet" && environment(HostPathVariable) is { Length: > 0 } host && File.Exists(host) ? host : fileName;

    public int Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory) =>
        Run(StartInfo(fileName, arguments, workingDirectory), fileName, _ => { });

    public int RunKept(string fileName, IReadOnlyList<string> arguments, string workingDirectory, string file) =>
        Console.IsOutputRedirected
            ? RunKept(fileName, arguments, workingDirectory, file, Console.OpenStandardOutput())
            : Run(fileName, arguments, workingDirectory);

    internal int RunKept(string fileName, IReadOnlyList<string> arguments, string workingDirectory, string file, Stream console)
    {
        var startInfo = StartInfo(fileName, arguments, workingDirectory);
        startInfo.RedirectStandardOutput = true;
        return Run(startInfo, fileName, process =>
        {
            var copy = Task.Run(() => Copy(process.StandardOutput.BaseStream, console, file));
            process.WaitForExit();
            // A process that the command started and left running may hold its output open: the step is over without it.
            copy.Wait(OutputGrace);
        });
    }

    private static readonly TimeSpan OutputGrace = TimeSpan.FromSeconds(5);

    // Copies each block as it comes, so that the console shows it while the command runs. A console whose reader is gone, as after
    // 'head', or a full disk stops its own copy alone: the command is always read to its end, and never blocks on a full pipe.
    private static void Copy(Stream source, Stream console, string file)
    {
        using var kept = Create(file);
        var targets = new List<Stream> { console };
        if (kept is not null)
            targets.Add(kept);
        var buffer = new byte[16 * 1024];
        while (source.Read(buffer) is > 0 and var read)
            targets.RemoveAll(target => !TryWrite(target, buffer.AsSpan(0, read)));
    }

    private static bool TryWrite(Stream target, ReadOnlySpan<byte> bytes)
    {
        try
        {
            target.Write(bytes);
            target.Flush();
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static FileStream? Create(string file)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            return new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static int Run(ProcessStartInfo startInfo, string fileName, Action<Process> started)
    {
        try
        {
            using var process = Process.Start(startInfo)!;
            started(process);
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (Win32Exception exception)
        {
            // The command cannot start, for example dotnet absent from the PATH: a failed step, never a crash of the tool.
            Console.Error.WriteLine($"error: '{fileName}' cannot start: {exception.Message}");
            return CheckCommand.Failure;
        }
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
