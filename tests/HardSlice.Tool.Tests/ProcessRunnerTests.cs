using System.Diagnostics;

namespace HardSlice.Tool.Tests;

// PB-055: what the tool needs from the machine, outside the logic of check.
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

    // A command that cannot start is a failed step, never a crash of the tool.
    [Fact]
    public void A_command_that_cannot_start_fails_with_code_1_and_its_reason()
    {
        var runner = new ProcessRunner(_ => null);

        runner.Run("hardslice-no-such-command", [], Path.GetTempPath()).ShouldBe(CheckCommand.Failure);
        runner.Capture("hardslice-no-such-command", [], Path.GetTempPath()).Error.ShouldStartWith("error: 'hardslice-no-such-command' cannot start: ");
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

    // PB-188: the console shows each line while the command runs, and the file holds the same bytes.
    [Fact]
    public async Task A_kept_command_writes_its_output_to_the_console_as_it_comes_and_to_the_file()
    {
        if (OperatingSystem.IsWindows())
            Assert.Skip("sh is a command of Linux and macOS.");

        var folder = Directory.CreateTempSubdirectory("hardslice-kept-").FullName;
        try
        {
            var (file, go) = (Path.Combine(folder, "TestResults", "kept.log"), Path.Combine(folder, "go"));
            using var console = new FirstWrite();
            var run = Task.Run(() => new ProcessRunner(_ => null).RunKept(
                "sh", ["-c", "printf 'first \\303\\251\\n'; while [ ! -f go ]; do sleep 0.05; done; echo last; exit 3"], folder, file, console),
                TestContext.Current.CancellationToken);

            // The command waits for the file that this test writes once the console has the first line.
            await console.Written.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
            run.IsCompleted.ShouldBeFalse();
            await File.WriteAllTextAsync(go, "", TestContext.Current.CancellationToken);

            (await run).ShouldBe(3);
            console.Text.ShouldBe("first \u00e9\nlast\n");
            (await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken)).ShouldBe(console.Text);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    // PB-188: neither a file that cannot be written nor a console whose reader is gone changes the result of the command.
    [Fact]
    public void A_kept_command_keeps_its_code_when_the_file_or_the_console_cannot_be_written()
    {
        if (OperatingSystem.IsWindows())
            Assert.Skip("sh is a command of Linux and macOS.");

        var folder = Directory.CreateTempSubdirectory("hardslice-kept-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "TestResults"), "a file where the folder should be");
            using var console = new FirstWrite();
            var runner = new ProcessRunner(_ => null);
            runner.RunKept("sh", ["-c", "echo shown; exit 2"], folder, Path.Combine(folder, "TestResults", "kept.log"), console).ShouldBe(2);
            console.Text.ShouldBe("shown\n");

            // More than a pipe holds: a command whose output is no longer read would never end.
            var file = Path.Combine(folder, "kept.log");
            runner.RunKept("sh", ["-c", "head -c 300000 /dev/zero; exit 2"], folder, file, new ClosedConsole()).ShouldBe(2);
            new FileInfo(file).Length.ShouldBe(300000);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private sealed class FirstWrite : MemoryStream
    {
        private readonly TaskCompletionSource _written = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Written => _written.Task;

        public string Text => System.Text.Encoding.UTF8.GetString(ToArray());

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            base.Write(buffer);
            _written.TrySetResult();
        }
    }

    private sealed class ClosedConsole : MemoryStream
    {
        public override void Write(ReadOnlySpan<byte> buffer) => throw new IOException("Broken pipe");
    }

    // A folder of the user: the first account that runs a check never owns the state of the others.
    [Fact]
    public void The_state_of_the_check_lives_in_a_folder_of_the_user()
    {
        Cli.UserStateDirectory("/home/dev/.local/share", "/tmp/", "dev").ShouldBe(Path.Combine("/home/dev/.local/share", "hardslice", "checks"));
        Cli.UserStateDirectory("", "/tmp/", "dev.ops").ShouldBe(Path.Combine("/tmp/", "hardslice-dev_ops", "checks"));
        Cli.StateDirectory.ShouldNotStartWith(Path.Combine(Path.GetTempPath(), "hardslice", "checks"));
    }
}
