#if (RequireIsConstant)
using MyApp.Shared.Http;

#endif
namespace MyApp.Features.ModuleName;

public static partial class ModuleNameModule
{
    // The authorization policy that the group of the module requires of each of its endpoints (docs/rules/HS015.md). dotnet new
    // hardslice-command and hardslice-query find this file by its name: the integration tests of the slices that they generate in the
    // module send the client of this policy, from AppFactory.AuthorizedClients, and test the 401 of a request without it.
    public const string Policy = AuthorizationPolicyArgument;
}
