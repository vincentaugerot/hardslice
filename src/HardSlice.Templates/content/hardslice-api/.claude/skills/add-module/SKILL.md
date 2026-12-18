---
name: add-module
description: Adds a module to this HardSlice solution with dotnet new hardslice-module, registers it in Program.cs and in the map of AGENTS.md, then runs the check. Use when asked to add a module, a bounded context or a new business area, such as Catalog or Billing, before its aggregates and slices exist. Also use when a module loads a store or builds values when the application starts, such as reference data read from files, from its own store or from that of another module, for a service of its public contract or a module without aggregate, for the codes that its API reads and writes or that another module reads, for a link to the request of one of its slices, for a module whose computation takes the results of others, for a service of its contract that writes in the transaction of the caller, for a task that each module joins with its own part, such as a purge or demonstration data, for the tests of a module that others extend, and for ASP.NET Core Identity in a module.
---

# Add a module

A module is a business area: its domain in `src/MyApp.Domain/<Module>/`, its slices in `src/MyApp/Features/<Module>/`, and its public contract `<Module>Module.cs`, the only types other modules may use. `hardslice-module` creates the contract alone, and the templates of its aggregates and slices create the folders of its domain and of its tests as they fill them: never write them by hand.

Run every command from the root of the solution, the folder of `MyApp.slnx`. If the solution was never built, run `dotnet build` first: the template reads the web project.

## Steps

1. Name the module after the business area, in PascalCase and without the `Module` suffix: `Catalog`, not `CatalogModule`. Check in `AGENTS.md` (Modules and slices) that no module already covers it.
2. Generate it:

   ```text
   dotnet new hardslice-module --project src/MyApp/MyApp.csproj --name <Module>
   ```

   Add `--route <route>` only when its endpoints must answer under a group other than the name in kebab-case, such as `--route meeting-rooms`, never with the prefix of the routes of the solution, such as `/api`: the template puts it before the route, and warns when `--route` repeats it. The contract holds it in its constant `Route`, prefix included, under which the tests that the `add-slice` skill generates call their slices. Add `--require <policy>` when an authorization policy of `src/MyApp/Shared/Http/` covers every endpoint of the module, such as `--require Policies.Admin`, its constant, or the name of the policy, written as a string: the contract chains `.RequireAuthorization(Policy)` on its group, holds the policy in `<Module>Module.Policy.cs`, and the slices that `add-slice` generates in the module send the client of that policy in their tests and test their 401, as [Protected endpoints](../add-slice/references/protected-endpoints.md) says. Add `--environment Development` for a module whose endpoints only the developer calls, such as the preview of a document: the contract maps its group in that environment alone, out of the OpenAPI document, holds it in `<Module>Module.Environment.cs`, and the slices that `add-slice` generates in the module run their integration tests in it, `new AppFactory(database).InEnvironment(<Module>Module.Environment)`, whose settings come before those of `src/MyApp/appsettings.Development.json`. Its services stay registered in every environment. If the template refuses, read its message, fix the argument and run it again: a refusal prints `created successfully` first, then fails with exit code 105 and creates nothing.
3. Copy the three lines it prints into `src/MyApp/Program.cs`, at the places it names: the `using`, `builder.Services.Add<Module>Module();` before `var app = builder.Build();`, and `app.Map<Module>Module();` before `app.Run();`. Change nothing else in that file. Its endpoints come in the OpenAPI document of the API, `GET /openapi/v1.json`, without a line of their own: to group them under the name of the module there, chain `.WithTags("<Module>")` on `MapGroup(Route)` in `Map<Module>Module`.
4. Add the module to the "Modules and slices" map of `AGENTS.md`, its name in backticks followed by `: no slice yet.`, in place of the line `- None yet: ...` for the first module.
5. Once the whole task is done, after the last skill that it needs, run `bash scripts/check.sh --changed` (Windows: `pwsh scripts/check.ps1 --changed`), and fix the code until it exits 0, as [Verify](../../../AGENTS.md#verify) says.

6. Continue with the `add-aggregate` skill for its first aggregate, then `add-slice` for each use case. A module may start without aggregate, with value objects and enumerations of its domain only (`add-aggregate`, [Value objects](../add-aggregate/references/value-objects.md)): the first `hardslice-value-object` creates its domain folder and its test folder, and the group of `Map<Module>Module` stays unused until its first slice.

## Cases

Read the file of a case when the task has it, and only then:

- [The public contract of a module](references/the-public-contract-of-a-module.md)
- [A service of the contract that writes in the transaction of the caller](references/a-service-of-the-contract-that-writes-in-the-transaction-of-the-caller.md)
- [A task that each module joins with its own part](references/a-task-that-each-module-joins-with-its-own-part.md)
- [A pipeline behavior or metadata of a module](references/a-pipeline-behavior-or-metadata-of-a-module.md)
- [Values built when the application starts](references/values-built-when-the-application-starts.md)
- [Integration tests of a module](references/integration-tests-of-a-module.md)
- [Tests of a module that others extend](references/tests-of-a-module-that-others-extend.md)
- [Identity in a module](references/identity-in-a-module.md)

## Never

These are the workarounds of [Forbidden](../../../AGENTS.md#forbidden); if the check cannot pass without one, stop and explain the conflict instead.

- Write `<Module>Module.cs` yourself, create an empty folder of the module ahead of its files, with a `.gitkeep` or otherwise, or rename the generated contract.
- Make a module use a type of another module outside its public contract, such as a slice or a mapping.
- Build a store while the services are registered, or read back from the `IServiceCollection` an instance that another module registered: register it with `AddSingletonBuiltAtStart`.
- Suppress a HardSlice diagnostic, lower its severity or turn the analyzers off.
- Create, edit or delete a protected file: the list of [Forbidden](../../../AGENTS.md#forbidden) names them all.
