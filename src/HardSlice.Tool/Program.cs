using HardSlice.Tool;

return Cli.Run(
    args, Environment.CurrentDirectory, new ProcessRunner(Environment.GetEnvironmentVariable), Console.Out, Console.Error, Console.In,
    Environment.GetEnvironmentVariable, Cli.StateDirectory);
