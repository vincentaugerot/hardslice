using System.Diagnostics;
using System.Text;

namespace HardSlice.Tool.Tests;

// PB-055: what the tool needs from the machine, outside the logic of check and of the hooks.
public sealed class ProcessRunnerTests
{
    // The muxer that runs the tool, even when dotnet is not on the PATH.
    [Fact]
    public void Dotnet_is_the_muxer_of_DOTNET_HOST_PATH_when_it_names_a_file()
    {
        var muxer = typeof(ProcessRunnerTests).Assembly.Location;

        ProcessRunner.Resolve("dotnet", name => name == ProcessRunner.HostPathVariable ? muxer : null).ShouldBe(muxer);
        ProcessRunner.Resolve("dotnet", _ => null).ShouldBe("dotnet");
        ProcessRunner.Resolve("dotnet", _ => "/no/such/dotnet").ShouldBe("dotnet");
        ProcessRunner.Resolve("docker", _ => muxer).ShouldBe("docker");
    }

    // A command that cannot start is a failed step with its reason, never a crash of the tool.
    [Fact]
    public void A_command_that_cannot_start_fails_with_code_1_and_its_reason()
    {
        var output = new StringWriter();

        var exitCode = new ProcessRunner(_ => null).WithOutput(output).Run("hardslice-no-such-command", [], Path.GetTempPath());

        exitCode.ShouldBe(CheckCommand.Failure);
        output.ToString().ShouldStartWith("error: 'hardslice-no-such-command' cannot start: ");
    }

    // PB-124: the check reads the item templates of dotnet new with a timeout: a command that does not answer within it is stopped,
    // and fails, instead of holding the check.
    [Fact]
    public void A_captured_command_still_running_after_its_timeout_is_stopped_and_fails()
    {
        if (OperatingSystem.IsWindows())
            Assert.Skip("sleep is a command of Linux and macOS.");

        var watch = Stopwatch.StartNew();
        var result = new ProcessRunner(_ => null).Capture("sleep", ["30"], Path.GetTempPath(), TimeSpan.FromMilliseconds(200));

        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(10));
        result.ExitCode.ShouldBe(CheckCommand.Failure);
        result.Error.ShouldBe("error: 'sleep' did not exit within 0.2 seconds and was stopped.");
    }

    [Fact]
    public void A_captured_command_that_exits_within_its_timeout_keeps_its_code_and_output()
    {
        if (OperatingSystem.IsWindows())
            Assert.Skip("sh is a command of Linux and macOS.");

        var result = new ProcessRunner(_ => null).Capture("sh", ["-c", "echo listed; exit 3"], Path.GetTempPath(), TimeSpan.FromSeconds(30));

        result.ExitCode.ShouldBe(3);
        result.Output.ShouldBe("listed\n");
    }

    // PB-174: the integration tests of the end of a turn are stopped at its limit with the processes that they started, what they wrote
    // before is kept, and a process that would survive them never holds the tool.
    [Fact]
    public void A_command_run_within_a_limit_is_stopped_with_the_processes_it_started_and_keeps_its_lines()
    {
        if (OperatingSystem.IsWindows())
            Assert.Skip("sh is a command of Linux and macOS.");

        var output = new StringWriter();
        var watch = Stopwatch.StartNew();
        var result = new ProcessRunner(_ => null).WithOutput(output)
            .RunWithin("sh", ["-c", "sleep 30 & echo $!; echo failed >&2; wait"], Path.GetTempPath(), TimeSpan.FromSeconds(1));

        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(15));
        result.ExitCode.ShouldBeNull();
        result.Lines.Count.ShouldBe(2);
        result.Lines.ShouldContain("failed");
        output.ToString().ShouldContain("failed");
        var child = int.Parse(result.Lines.Single(line => line != "failed"), System.Globalization.CultureInfo.InvariantCulture);
        SpinWait.SpinUntil(() => !IsRunning(child), TimeSpan.FromSeconds(5)).ShouldBeTrue();
    }

    private static bool IsRunning(int process)
    {
        try
        {
            using var found = Process.GetProcessById(process);
            return !found.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    [Fact]
    public void A_command_that_exits_within_its_limit_keeps_its_code_and_every_line()
    {
        if (OperatingSystem.IsWindows())
            Assert.Skip("sh is a command of Linux and macOS.");

        var result = new ProcessRunner(_ => null).WithOutput(new StringWriter())
            .RunWithin("sh", ["-c", "seq 1000; exit 3"], Path.GetTempPath(), TimeSpan.FromSeconds(30));

        result.ExitCode.ShouldBe(3);
        result.Lines.Count.ShouldBe(1000);
    }

    // A folder of the user: the first account that runs a hook never owns the state of the others.
    [Fact]
    public void The_state_of_the_hooks_lives_in_a_folder_of_the_user()
    {
        Cli.UserStateDirectory("/home/dev/.local/share", "/tmp/", "dev").ShouldBe(Path.Combine("/home/dev/.local/share", "hardslice", "hooks"));
        Cli.UserStateDirectory("", "/tmp/", "dev.ops").ShouldBe(Path.Combine("/tmp/", "hardslice-dev_ops", "hooks"));
        Cli.HookStateDirectory.ShouldNotStartWith(Path.Combine(Path.GetTempPath(), "hardslice", "hooks"));
    }

    [Theory]
    [InlineData("booking 3f2b8c1e-4d5a-4b6c-9d7e-8f9a0b1c2d3e not found", "booking 7a1c2e3f-0b9d-4e8a-a6c5-1d2e3f4a5b6c not found")]
    [InlineData("container testcontainers-3f2b8c1e4d5a not ready", "container testcontainers-a9b8c7d6e5f4 not ready")]
    [InlineData("error CS0103 at 0x7ffd3a2b1c40", "error CS0103 at 0x55aa12bc34de")]
    public void The_fingerprint_of_a_failure_leaves_its_identifiers_out(string failure, string sameFailure) =>
        StopRetries.Fingerprint("error: " + failure).ShouldBe(StopRetries.Fingerprint("error: " + sameFailure));

    [Fact]
    public void The_fingerprint_of_a_failure_keeps_its_words() =>
        StopRetries.Fingerprint("error: the name 'deadbeefcafe' is unknown").ShouldNotBe(StopRetries.Fingerprint("error: the name 'facadebeaded' is unknown"));

    // Claude Code and Copilot CLI write the payload in UTF-8. Decoded in the code page of the console, here a Latin-1 locale, the
    // path of a solution under C:\Users\Clément\ or /home/clément/ was no longer found, and its protected files were not refused.
    [Fact]
    public async Task A_hook_reads_its_payload_in_UTF8_whatever_the_encoding_of_the_console()
    {
        if (OperatingSystem.IsWindows())
            Assert.Skip("The locale that sets the encoding of the console is read on Linux and macOS.");

        var cancellationToken = TestContext.Current.CancellationToken;
        var parent = Directory.CreateTempSubdirectory("hardslice-utf8-").FullName;
        try
        {
            var root = Path.Combine(parent, "Clément", "Demo");
            Directory.CreateDirectory(Path.Combine(root, ".config"));
            File.WriteAllText(Path.Combine(root, ".config", "dotnet-tools.json"), "{}");
            File.WriteAllText(Path.Combine(root, "Demo.slnx"), "<Solution />");
            var payload = $$$"""{"session_id":"utf8","cwd":"{{{root}}}","tool_name":"Edit","tool_input":{"file_path":"{{{root}}}/scripts/check.sh"}}""";

            var startInfo = new ProcessStartInfo(Environment.GetEnvironmentVariable(ProcessRunner.HostPathVariable) is { Length: > 0 } host ? host : "dotnet")
            {
                WorkingDirectory = root,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false),
                UseShellExecute = false,
            };
            startInfo.ArgumentList.Add(typeof(Cli).Assembly.Location);
            foreach (var argument in new[] { "hook", "claude", "PreToolUse" })
                startInfo.ArgumentList.Add(argument);
            startInfo.Environment["LANG"] = "en_US.ISO-8859-1";
            startInfo.Environment["LC_ALL"] = "en_US.ISO-8859-1";

            using var process = Process.Start(startInfo)!;
            await process.StandardInput.WriteAsync(payload);
            process.StandardInput.Close();
            var error = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.StandardOutput.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            process.ExitCode.ShouldBe(2, await error);
            (await error).ShouldStartWith("HardSlice: 'scripts/check.sh' is protected (scripts/)");
        }
        finally
        {
            Directory.Delete(parent, recursive: true);
        }
    }
}
