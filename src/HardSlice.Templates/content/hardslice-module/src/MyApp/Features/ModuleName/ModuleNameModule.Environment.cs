namespace MyApp.Features.ModuleName;

public static partial class ModuleNameModule
{
    // The environment in which alone the module maps its endpoints, such as Development for a preview that only the developer calls.
    // dotnet new hardslice-command and hardslice-query find this file by its name: the integration tests of the slices that they
    // generate in the module run in this environment, new AppFactory(database).InEnvironment(Environment).
    public const string Environment = "ModuleEnvironmentName";
}
