using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace HardSlice.Analyzers.Tests;

public sealed class TemplatePackageTests
{
    // Written by the pack of HardSlice.Templates in place of the version of the HardSlice packages.
    private const string VersionToken = "HARDSLICE_VERSION";

    // Directory.Build.props holds the only version: the pack of the template writes it where the template pins the analyzers and the tool.
    [Fact]
    public async Task Packed_template_pins_the_analyzers_and_the_tool_at_the_version_of_the_HardSlice_packages()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var repositoryRoot = FindRepositoryRoot();
        var templateRoot = TemplateRoot(repositoryRoot);
        // A local pack, as scripts/pack-local.sh runs it: <version>.dev.<n> (PB-113).
        var version = PackageVersion(repositoryRoot) + ".dev.1";
        var templateProject = Path.Combine(repositoryRoot, "src", "HardSlice.Templates", "HardSlice.Templates.csproj");
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), $"hardslice-template-package-{Guid.NewGuid():N}");
        var feedDirectory = Path.Combine(temporaryDirectory, "feed");
        // The pack builds in its own folders: it never races the build of the solution for obj/.
        string[] isolation =
        [
            $"-p:BaseOutputPath={Path.Combine(temporaryDirectory, "pack-bin")}{Path.DirectorySeparatorChar}",
            $"-p:BaseIntermediateOutputPath={Path.Combine(temporaryDirectory, "pack-obj")}{Path.DirectorySeparatorChar}",
            "-p:DefaultItemExcludes=obj/**"
        ];

        try
        {
            var restore = await Dotnet.RunAsync(repositoryRoot, null, cancellationToken, ["restore", templateProject, .. isolation]);
            restore.ExitCode.ShouldBe(0, restore.Output);
            var pack = await Dotnet.RunAsync(
                repositoryRoot,
                null,
                cancellationToken,
                ["pack", templateProject, "--configuration", "Release", "--no-restore", "--output", feedDirectory, "-p:HardSliceDevBuild=1", .. isolation]);
            pack.ExitCode.ShouldBe(0, pack.Output);

            using var archive = ZipFile.OpenRead(
                Directory.EnumerateFiles(feedDirectory, $"HardSlice.Templates.{version}.nupkg").ShouldHaveSingleItem());
            var packedReference = TemplateEntry(archive, "Directory.HardSlice.props");
            var packedPackages = TemplateEntry(archive, "Directory.Packages.props");
            var packedManifest = TemplateEntry(archive, ".config/dotnet-tools.json");

            AnalyzerReferenceVersion(packedReference).ShouldBe(version);
            using var manifest = JsonDocument.Parse(packedManifest);
            var tools = manifest.RootElement.GetProperty("tools");
            tools.GetProperty("hardslice.tool").GetProperty("version").GetString().ShouldBe(version);
            tools.GetProperty("dotnet-ef").GetProperty("version").GetString()
                .ShouldBe(PackageVersions(Path.Combine(templateRoot, "Directory.Packages.props"))["Microsoft.EntityFrameworkCore.Design"]);

            // The pack replaces the token and nothing else. PB-060: Directory.Packages.props, which the application owns, ships as is.
            packedReference.TrimEnd().ShouldBe(
                File.ReadAllText(Path.Combine(templateRoot, "Directory.HardSlice.props")).Replace(VersionToken, version).TrimEnd());
            packedPackages.ShouldBe(File.ReadAllText(Path.Combine(templateRoot, "Directory.Packages.props")));
            packedManifest.TrimEnd().ShouldBe(
                File.ReadAllText(Path.Combine(templateRoot, ".config", "dotnet-tools.json")).Replace(VersionToken, version).TrimEnd());
            archive.Entries.Select(entry => entry.FullName).ShouldContain("README.md");
            // PB-059: the page of the package on NuGet.org shows its icon.
            archive.Entries.Select(entry => entry.FullName).ShouldContain("icon.png");
            // PB-055: the generated solution keeps its build output, test results and IDE files out of git.
            TemplateEntry(archive, ".gitignore").ShouldBe(File.ReadAllText(Path.Combine(templateRoot, ".gitignore")));
            // The item templates ship in the same package, beside hardslice-api.
            PackedFiles(archive, "/hardslice-command/").ShouldBe(CommandTemplateFiles.Order(StringComparer.Ordinal));
            PackedFiles(archive, "/hardslice-query/").ShouldBe(QueryTemplateFiles.Order(StringComparer.Ordinal));
            PackedFiles(archive, "/hardslice-module/").ShouldBe(ModuleTemplateFiles.Order(StringComparer.Ordinal));
            PackedFiles(archive, "/hardslice-aggregate/").ShouldBe(AggregateTemplateFiles.Order(StringComparer.Ordinal));
            PackedFiles(archive, "/hardslice-entity/").ShouldBe(EntityTemplateFiles.Order(StringComparer.Ordinal));
            PackedFiles(archive, "/hardslice-value-object/").ShouldBe(ValueObjectTemplateFiles.Order(StringComparer.Ordinal));
            PackedFiles(archive, "/hardslice-event/").ShouldBe(EventTemplateFiles.Order(StringComparer.Ordinal));
            PackedFiles(archive, "/hardslice-condition/").ShouldBe(ConditionTemplateFiles.Order(StringComparer.Ordinal));
            // docs/agents/support.md: .claude/skills/ is the only source, the pack copies it into .agents/skills/ for Codex and Gemini CLI.
            var skillsRoot = Path.Combine(templateRoot, ".claude", "skills");
            var pages = SkillNames.SelectMany(skill => SkillFilesOf(Path.Combine(skillsRoot, skill)))
                .Select(file => Path.GetRelativePath(skillsRoot, file).Replace('\\', '/'))
                .Order(StringComparer.Ordinal)
                .ToArray();
            PackedFiles(archive, "/hardslice-api/.claude/skills/").ShouldBe(pages);
            PackedFiles(archive, "/hardslice-api/.agents/skills/").ShouldBe(pages);
            foreach (var page in pages)
            {
                var source = File.ReadAllText(Path.Combine(skillsRoot, page));
                TemplateEntry(archive, $".claude/skills/{page}").ShouldBe(source);
                TemplateEntry(archive, $".agents/skills/{page}").ShouldBe(source, $"The copy of {page} in .agents/skills/ differs from its source.");
            }
        }
        finally
        {
            if (Directory.Exists(temporaryDirectory))
                Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    // PB-055: git never tracks the build output, the test results the check writes, nor the files of IDEs. PB-118: nor the personal
    // settings of Claude Code.
    [Fact]
    public void Generated_solution_ignores_its_build_output_test_results_and_IDE_files()
    {
        var gitignore = File.ReadAllLines(Path.Combine(TemplateRoot(FindRepositoryRoot()), ".gitignore"))
            .Where(line => line.Length > 0 && !line.StartsWith('#'));

        gitignore.ShouldBe(["bin/", "obj/", "TestResults/", ".vs/", ".idea/", "*.user", ".claude/settings.local.json"], ignoreOrder: true);
        var gettingStarted = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "docs", "getting-started.md"));
        gettingStarted.ShouldContain("\n### Generating into an existing repository\n");
        gettingStarted.ShouldContain("dotnet new hardslice-api --name Rooms --output .");
        gettingStarted.ShouldContain("exits with code 73 and writes nothing");
    }

    // PB-055: a NuGet security alert published after this version on one of its pinned packages stays a warning: with
    // TreatWarningsAsErrors, it would break the restore of every solution the template generates.
    [Fact]
    public void Generated_solution_keeps_NuGet_security_alerts_as_warnings()
    {
        var properties = XDocument.Load(Path.Combine(TemplateRoot(FindRepositoryRoot()), "Directory.Build.props")).Descendants("PropertyGroup").Elements()
            .ToDictionary(element => element.Name.LocalName, element => element.Value);

        properties["TreatWarningsAsErrors"].ShouldBe("true");
        properties["WarningsNotAsErrors"].Split(';').ShouldBe(["$(WarningsNotAsErrors)", "NU1901", "NU1902", "NU1903", "NU1904"]);
    }

    // PB-062: dotnet user-secrets set needs a UserSecretsId, and dotnet user-secrets init writes it with a BOM on the first line of the
    // project. The web project has one, which dotnet new replaces with a new GUID in each generated solution.
    [Fact]
    public void Api_template_gives_each_generated_solution_its_own_UserSecretsId()
    {
        var root = TemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var userSecretsId = XDocument.Load(Path.Combine(root, "src", "MyApp", "MyApp.csproj")).Descendants("UserSecretsId").ShouldHaveSingleItem().Value;

        Guid.TryParseExact(userSecretsId, "D", out _).ShouldBeTrue();
        template.RootElement.GetProperty("guids").EnumerateArray().Select(guid => guid.GetString()).ShouldBe([userSecretsId]);
    }

    // PB-095: a second source writes the files of the application into .hardslice/generation/, as the template generates them, for
    // dotnet hardslice upgrade to merge from. It leaves out the files that the template owns, the list of ProtectedFiles and the rule
    // sheets, and the instruction files of the agents, with the exclusions of the variant: one list of the protected files (PB-053).
    [Fact]
    public void Api_template_records_its_generation_without_the_protected_files_nor_the_instructions_of_the_agents()
    {
        var root = TemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var sources = template.RootElement.GetProperty("sources").EnumerateArray().ToArray();

        sources.Length.ShouldBe(2);
        sources[0].TryGetProperty("target", out _).ShouldBeFalse();
        sources[0].TryGetProperty("exclude", out _).ShouldBeFalse();
        var generation = sources[1];
        generation.GetProperty("target").GetString().ShouldBe("./" + HardSlice.Tool.UpgradeCommand.GenerationFolder);
        generation.TryGetProperty("source", out _).ShouldBeFalse();
        generation.GetProperty("exclude").EnumerateArray().Select(glob => glob.GetString()).ShouldBe(HardSlice.Tool.UpgradeCommand.GenerationExclusions("MyApp"));
        JsonElement.DeepEquals(generation.GetProperty("modifiers"), sources[0].GetProperty("modifiers")).ShouldBeTrue("the generation leaves out the files of the sample as the solution does");
        HardSlice.Tool.UpgradeCommand.GenerationExclusions("MyApp").ShouldContain("**/Directory.Build.props");
        HardSlice.Tool.UpgradeCommand.GenerationExclusions("MyApp").ShouldContain("tests/MyApp.ArchitectureTests/**");
        HardSlice.Tool.UpgradeCommand.GenerationExclusions("MyApp").ShouldContain("docs/rules/**");
        HardSlice.Tool.UpgradeCommand.GenerationExclusions("MyApp").ShouldContain("GEMINI.md");
        HardSlice.Tool.UpgradeCommand.GenerationExclusions("MyApp").ShouldNotContain("AGENTS.md");
    }

    // hardslice-command generates the three files of a command slice, at the paths of HS004 and HS018, and nothing else.
    [Fact]
    public void Command_item_template_generates_a_slice_its_validator_tests_and_its_integration_tests_only()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;

        Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ShouldBe(CommandTemplateFiles.Order(StringComparer.Ordinal));
        config.GetProperty("shortName").GetString().ShouldBe("hardslice-command");
        config.GetProperty("tags").GetProperty("type").GetString().ShouldBe("item");
        config.GetProperty("sourceName").GetString().ShouldBe("CommandName");
        // The application is read from the web project, never written in the template.
        var application = config.GetProperty("symbols").GetProperty("AppName");
        application.GetProperty("type").GetString().ShouldBe("bind");
        application.GetProperty("binding").GetString().ShouldBe("msbuild:RootNamespace");
        application.GetProperty("replaces").GetString().ShouldBe("MyApp");
    }

    // dotnet new gives sourceName one form in paths and another in contents: my-app made src/my-app/ referenced as my_app.
    // hardslice-api derives a single safe namespace from the name instead, for both, and no type is named after the application.
    [Fact]
    public void Api_template_names_folders_projects_and_namespaces_with_one_safe_form_of_the_name()
    {
        var root = FindRepositoryRoot();
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(TemplateRoot(root), ".template.config", "template.json")));
        var config = template.RootElement;

        config.TryGetProperty("sourceName", out _).ShouldBeFalse();
        var application = config.GetProperty("symbols").GetProperty("AppName");
        application.GetProperty("type").GetString().ShouldBe("derived");
        application.GetProperty("valueSource").GetString().ShouldBe("name");
        var form = application.GetProperty("valueTransform").GetString()!;
        config.GetProperty("forms").GetProperty(form).GetProperty("identifier").GetString().ShouldBe("safe_namespace");
        application.GetProperty("replaces").GetString().ShouldBe("MyApp");
        application.GetProperty("fileRename").GetString().ShouldBe("MyApp");

        var typesNamedAfterTheApplication =
            from file in Directory.EnumerateFiles(Path.Combine(root, "src", "HardSlice.Templates", "content"), "*", SearchOption.AllDirectories)
            let relative = Path.GetRelativePath(root, file).Replace('\\', '/')
            where !relative.Split('/').Any(segment => segment is "bin" or "obj" or "TestResults")
            where Regex.IsMatch(relative, "MyApp[A-Za-z0-9_]") || Regex.IsMatch(File.ReadAllText(file), "MyApp[A-Za-z0-9_]")
            select relative;
        typesNamedAfterTheApplication.ShouldBeEmpty();
    }

    // Every refusal fails the generation, after excluding every file, and says that nothing was created.
    [Fact]
    public void Command_item_template_refuses_with_an_error_that_creates_nothing()
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(CommandTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var postActions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        var refusals = postActions.Where(action => action.GetProperty("id").GetString()!.StartsWith("refuse", StringComparison.Ordinal)).ToArray();

        refusals.Length.ShouldBe(38);
        refusals.ShouldAllBe(action => !action.GetProperty("continueOnError").GetBoolean());
        refusals.Select(action => action.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!)
            .ShouldAllBe(text => text.StartsWith("error: ") && text.EndsWith(" Nothing was created."));
        template.RootElement.GetProperty("sources")[0].GetProperty("modifiers")[0].GetProperty("condition").GetString().ShouldBe("(!Accepted)");
        // The lines to add, then, with --require, what its policy asks (PB-081): nothing else is printed.
        postActions.Where(action => !action.GetProperty("id").GetString()!.StartsWith("refuse", StringComparison.Ordinal))
            .Select(action => action.GetProperty("condition").GetString()).ShouldBe(["(Accepted)", "(Accepted && SendsPolicyClient && ModuleHasPolicy)", "(Accepted && RequireIsGiven)"]);
    }

    // PB-064: --parameters none generates an empty command without validator nor validator tests, and refuses --response none, whose
    // 404 answers an unknown aggregate that such a command has no identifier to look for. Without the option, the slice is unchanged.
    [Fact]
    public void Command_item_template_generates_a_command_without_parameters_and_refuses_it_a_response_of_404()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");
        var parameters = symbols.GetProperty("Parameters");
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));

        // A text since PB-105: id, none or a list of fields.
        parameters.GetProperty("datatype").GetString().ShouldBe("text");
        parameters.TryGetProperty("choices", out _).ShouldBeFalse();
        // No default value: --every refuses an explicit --parameters id, which generates the same slice as no option at all.
        parameters.TryGetProperty("defaultValue", out _).ShouldBeFalse();
        symbols.GetProperty("ParametersNamesNone").GetProperty("value").GetString().ShouldBe("(ParametersList == \"none\")");
        symbols.GetProperty("ParametersIsNone").GetProperty("value").GetString().ShouldBe("(ParametersNamesNone || ScheduleIsGiven || (AggregateIsSingleton && !ParametersIsGiven))");
        host.RootElement.GetProperty("symbolInfo").GetProperty("Parameters").GetProperty("longName").GetString().ShouldBe("parameters");
        symbols.GetProperty("ResponseNeedsParameters").GetProperty("value").GetString().ShouldBe("(ParametersIsNone && ResponseIsNone && (!AggregateIsSingleton || EndpointIsNone))");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("!ResponseNeedsParameters");
        config.GetProperty("sources")[0].GetProperty("modifiers").EnumerateArray()
            .Where(modifier => modifier.GetProperty("condition").GetString() == "(ParametersIsNone)")
            .SelectMany(modifier => modifier.GetProperty("exclude").EnumerateArray().Select(pattern => pattern.GetString()))
            .ShouldBe(["tests/MyApp.Tests/**/*"]);
        var refusal = config.GetProperty("postActions").EnumerateArray()
            .Single(action => action.GetProperty("id").GetString() == "refuseResponseWithoutIdentifier");
        refusal.GetProperty("condition").GetString().ShouldBe("(ResponseNeedsParameters)");
        var registrations = config.GetProperty("postActions").EnumerateArray()
            .Single(action => action.GetProperty("id").GetString() == "registerSlice")
            .GetProperty("manualInstructions").EnumerateArray()
            .ToDictionary(instruction => instruction.GetProperty("condition").GetString()!, instruction => instruction.GetProperty("text").GetString()!);
        registrations.Keys.ShouldBe([
            "(!EndpointIsNone && !ParametersIsNone && ResponseIsId)", "(!EndpointIsNone && !ParametersIsNone && ResponseIsBool)",
            "(!EndpointIsNone && !ParametersIsNone && ResponseIsDto && !NotFound)", "(!EndpointIsNone && !ParametersIsNone && DtoOrNotFound)",
            "(!EndpointIsNone && ParametersIsNone && ResponseIsId)", "(!EndpointIsNone && ParametersIsNone && ResponseIsBool)", "(!EndpointIsNone && ParametersIsNone && ResponseIsDto)",
            "(EndpointIsNone && !ParametersIsNone && ResponseIsId)", "(EndpointIsNone && !ParametersIsNone && ResponseIsBool)", "(EndpointIsNone && !ParametersIsNone && ResponseIsDto)",
            "(EndpointIsNone && ParametersIsNone && ResponseIsId && !ScheduleIsGiven)", "(EndpointIsNone && ParametersIsNone && ResponseIsDto && !ScheduleIsGiven)",
            "(EveryIsGiven && !RetryIsGiven && ResponseIsId && !AtStart)", "(EveryIsGiven && !RetryIsGiven && ResponseIsDto && !AtStart)",
            "(EveryIsGiven && RetryIsGiven && ResponseIsId && !AtStart)", "(EveryIsGiven && RetryIsGiven && ResponseIsDto && !AtStart)",
            "(DailyAtIsGiven && !RetryIsGiven && ResponseIsId && !AtStart)", "(DailyAtIsGiven && !RetryIsGiven && ResponseIsDto && !AtStart)",
            "(DailyAtIsGiven && RetryIsGiven && ResponseIsId && !AtStart)", "(DailyAtIsGiven && RetryIsGiven && ResponseIsDto && !AtStart)",
            "(EveryIsGiven && !RetryIsGiven && ResponseIsId && AtStart)", "(EveryIsGiven && !RetryIsGiven && ResponseIsDto && AtStart)",
            "(EveryIsGiven && RetryIsGiven && ResponseIsId && AtStart)", "(EveryIsGiven && RetryIsGiven && ResponseIsDto && AtStart)",
            "(DailyAtIsGiven && !RetryIsGiven && ResponseIsId && AtStart)", "(DailyAtIsGiven && !RetryIsGiven && ResponseIsDto && AtStart)",
            "(DailyAtIsGiven && RetryIsGiven && ResponseIsId && AtStart)", "(DailyAtIsGiven && RetryIsGiven && ResponseIsDto && AtStart)",
            "(AtStartOnly && !RetryIsGiven && ResponseIsId)", "(AtStartOnly && !RetryIsGiven && ResponseIsDto)",
            "(AtStartOnly && RetryIsGiven && ResponseIsId)", "(AtStartOnly && RetryIsGiven && ResponseIsDto)"]);
        registrations.Where(registration => registration.Key.Contains("&& ParametersIsNone", StringComparison.Ordinal)
                || registration.Key.StartsWith("(EveryIsGiven", StringComparison.Ordinal) || registration.Key.StartsWith("(DailyAtIsGiven", StringComparison.Ordinal))
            .ShouldAllBe(registration => !registration.Value.Contains("Validator") && !registration.Value.Contains("FluentValidation"));

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"));
        slice.ShouldContain("public sealed record CommandNameCommand : ICommand<Guid>;");
        slice.ShouldContain("public sealed record CommandNameCommand : ICommand<ResponseTypeName>;");
        slice.ShouldContain("async (IMediator mediator, CancellationToken cancellationToken) =>\n            TypedResults.Ok(await mediator.Send(new CommandNameCommand(), cancellationToken))");
        slice.ShouldContain("#if (!ParametersIsNone)\n\n// Checks the shape of the input only");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        tests.ShouldContain("PostAsync(Route, content: null, TestContext.Current.CancellationToken)");
    }

    // PB-106: --not-found makes the DTO of --response nullable, answered with 404 by the endpoint, and tests the 404 on a database of
    // its own when the fields of a list name the aggregate. It is refused with exit 105 without a DTO, for a system command, which has
    // no endpoint, and for a command without parameters, which names no aggregate. Without the option, the slice is unchanged.
    [Fact]
    public void Command_item_template_answers_a_null_dto_with_404_with_not_found()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");
        var notFound = symbols.GetProperty("NotFound");

        notFound.GetProperty("datatype").GetString().ShouldBe("bool");
        notFound.GetProperty("defaultValue").GetString().ShouldBe("false");
        notFound.TryGetProperty("replaces", out _).ShouldBeFalse();
        host.RootElement.GetProperty("symbolInfo").GetProperty("NotFound").GetProperty("longName").GetString().ShouldBe("not-found");
        foreach (var (symbol, value) in new[]
        {
            ("NotFoundWithoutDto", "(NotFound && !ResponseIsDto)"),
            ("NotFoundWithoutEndpoint", "(NotFound && ResponseIsDto && EndpointIsNone)"),
            ("NotFoundWithoutIdentifier", "(NotFound && ResponseIsDto && !EndpointIsNone && ParametersIsNone)"),
            ("DtoOrNotFound", "(NotFound && ResponseIsDto)"),
        })
            symbols.GetProperty(symbol).GetProperty("value").GetString().ShouldBe(value);
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!
            .ShouldContain("!NotFoundWithoutDto && !NotFoundWithoutEndpoint && !NotFoundWithoutIdentifier");
        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        foreach (var (id, condition, text) in new[]
        {
            ("refuseNotFoundWithoutDto", "(NotFoundWithoutDto)", "error: --not-found answers 404 to a null DTO, which needs the PascalCase name of that DTO in --response"),
            ("refuseNotFoundWithoutEndpoint", "(NotFoundWithoutEndpoint)", "error: --not-found answers 404 from the endpoint of the command, which a system command"),
            ("refuseNotFoundWithoutIdentifier", "(NotFoundWithoutIdentifier)", "error: --not-found answers 404 to an aggregate that does not exist, which a command with --parameters none"),
        })
        {
            var refusal = postActions.Single(action => action.GetProperty("id").GetString() == id);
            refusal.GetProperty("condition").GetString().ShouldBe(condition);
            refusal.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!.ShouldStartWith(text);
        }
        var registrations = postActions.Single(action => action.GetProperty("id").GetString() == "registerSlice")
            .GetProperty("manualInstructions").EnumerateArray()
            .ToDictionary(instruction => instruction.GetProperty("condition").GetString()!, instruction => instruction.GetProperty("text").GetString()!);
        registrations["(!EndpointIsNone && !ParametersIsNone && DtoOrNotFound)"]
            .ShouldContain("            .AddScoped<IRequestHandler<CommandNameCommand, ResponseTypeName?>, CommandNameHandler>()\n");
        registrations["(!EndpointIsNone && !ParametersIsNone && ResponseIsDto && !NotFound)"]
            .ShouldContain("            .AddScoped<IRequestHandler<CommandNameCommand, ResponseTypeName>, CommandNameHandler>()\n");

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"));
        Regex.Matches(slice, @"#elif \(DtoOrNotFound\)\n// Returns null when the aggregate (it changes )?does not exist, answered with 404\.").Count.ShouldBe(3);
        Regex.Matches(slice, @": ICommand<ResponseTypeName\?>;").Count.ShouldBe(3);
        slice.ShouldContain("internal sealed class CommandNameHandler : IRequestHandler<CommandNameCommand, ResponseTypeName?>\n{\n    public Task<ResponseTypeName?> Handle(");
        Regex.Matches(slice, @"async Task<Results<Ok<ResponseTypeName>, NotFound>> \(").Count.ShouldBe(6);
        Regex.Matches(slice, @"is \{ \} response \? TypedResults\.Ok\(response\) : TypedResults\.NotFound\(\)\)").Count.ShouldBe(6);
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        tests.ShouldContain("#if (DtoOrNotFound)\n");
        tests.ShouldContain("    public async Task Returns_404_when_its_aggregate_does_not_exist()\n    {\n#if (FieldsIsList)\n"
            + "        await using var isolated = await database.CreateIsolatedAsync();\n        await using var app = new AppFactory(isolated);\n");
        tests.ShouldContain("            HttpStatusCode.NotFound,\n            \"CommandNameHandler answers 500 until its NotImplementedException is replaced by the use case.\");");
    }

    // PB-067: --endpoint none generates a system command, which implements ISystemCommand<TResponse>, without endpoint: its integration
    // tests send it through IMediator, and --route or --method, which choose an endpoint, are refused. Without the option, the slice is unchanged.
    [Fact]
    public void Command_item_template_generates_a_system_command_without_endpoint_and_refuses_the_options_of_an_endpoint()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");
        var endpoint = symbols.GetProperty("Endpoint");
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));

        endpoint.GetProperty("datatype").GetString().ShouldBe("choice");
        endpoint.GetProperty("choices").EnumerateArray().Select(choice => choice.GetProperty("choice").GetString()).ShouldBe(["http", "none"]);
        endpoint.TryGetProperty("defaultValue", out _).ShouldBeFalse();
        symbols.GetProperty("EndpointIsNone").GetProperty("value").GetString().ShouldBe("(Endpoint == \"none\" || ScheduleIsGiven)");
        host.RootElement.GetProperty("symbolInfo").GetProperty("Endpoint").GetProperty("longName").GetString().ShouldBe("endpoint");
        symbols.GetProperty("EndpointOptionsWithoutEndpoint").GetProperty("value").GetString().ShouldBe("(EndpointIsNone && (RouteIsGiven || MethodIsGiven))");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("!EndpointOptionsWithoutEndpoint");
        var contract = symbols.GetProperty("CommandContract");
        contract.GetProperty("replaces").GetString().ShouldBe("ICommand");
        contract.GetProperty("parameters").GetProperty("cases").EnumerateArray().Select(@case => @case.GetProperty("value").GetString()).ShouldBe(["ISystemCommand", "ICommand"]);
        foreach (var (given, value, matches) in new[] { ("RouteIsGiven", "", false), ("RouteIsGiven", "/", true), ("MethodIsGiven", "", false), ("MethodIsGiven", "POST", true) })
            Matches(symbols, given, value).ShouldBe(matches);
        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseEndpointOptionsWithoutEndpoint")
            .GetProperty("condition").GetString().ShouldBe("(EndpointOptionsWithoutEndpoint)");
        var registrations = postActions.Single(action => action.GetProperty("id").GetString() == "registerSlice")
            .GetProperty("manualInstructions").EnumerateArray()
            .ToDictionary(instruction => instruction.GetProperty("condition").GetString()!, instruction => instruction.GetProperty("text").GetString()!);
        registrations.Where(registration => registration.Key.StartsWith("(EndpointIsNone", StringComparison.Ordinal)).ShouldAllBe(registration =>
            !registration.Value.Contains("Endpoint.Map(group)") && registration.Value.Contains("HS004 fails the build until a type of the module sends it."));
        registrations.Where(registration => registration.Key.StartsWith("(!EndpointIsNone", StringComparison.Ordinal))
            .ShouldAllBe(registration => registration.Value.Contains("        CommandNameEndpoint.Map(group);\n"));

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"));
        slice.ShouldContain("}\n#if (!EndpointIsNone)\n\ninternal static class CommandNameEndpoint\n");
        slice.ShouldContain("#if ((ResponseIsBool || DtoOrNotFound) && !EndpointIsNone)\nusing Microsoft.AspNetCore.Http.HttpResults;");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        tests.ShouldContain("await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new CommandNameCommand(), TestContext.Current.CancellationToken);");
        tests.ShouldContain("await Should.ThrowAsync<ValidationException>(");
    }

    // PB-068: --every generates a system command without parameter that AddRecurringCommand sends at regular intervals, with an
    // integration test that runs three cycles on a FakeTimeProvider. It refuses an invalid interval, and --parameters id or
    // --endpoint http, which it contradicts.
    [Theory]
    [InlineData("00:00:30", true)]
    [InlineData("01:00:00", true)]
    [InlineData("23:59:59", true)]
    [InlineData("1.00:00:00", true)]
    [InlineData("48.23:59:59", true)]
    [InlineData("", true)]
    [InlineData("00:00:00", false)]
    [InlineData("0.00:00:00", false)]
    [InlineData("49.00:00:00", false)]
    [InlineData("24:00:00", false)]
    [InlineData("00:60:00", false)]
    [InlineData("0:0:30", false)]
    [InlineData("00:00:30.5", false)]
    [InlineData("30s", false)]
    [InlineData("-00:00:30", false)]
    public void Command_item_template_accepts_an_interval_that_a_timer_can_wait(string interval, bool accepted)
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(CommandTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));

        Matches(template.RootElement.GetProperty("symbols"), "EveryIsValid", interval).ShouldBe(accepted);
    }

    [Fact]
    public void Command_item_template_generates_a_recurring_command_and_refuses_the_options_it_contradicts()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));

        symbols.GetProperty("Every").GetProperty("datatype").GetString().ShouldBe("text");
        host.RootElement.GetProperty("symbolInfo").GetProperty("Every").GetProperty("longName").GetString().ShouldBe("every");
        // The interval, in the comment of the slice and in the printed lines.
        symbols.GetProperty("EveryOrUnbound").GetProperty("replaces").GetString().ShouldBe("RecurringInterval");
        symbols.GetProperty("EveryOrUnbound").GetProperty("fileRename").GetString().ShouldBe("RecurringInterval");
        File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs")).ShouldContain("sends a new one every RecurringInterval");
        symbols.GetProperty("EveryContradictsOptions").GetProperty("value").GetString()
            .ShouldBe("(EveryIsGiven && (ParametersNamesId || ParametersIsList || Endpoint == \"http\"))");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("!EveryContradictsOptions && EveryIsValid");
        symbols.GetProperty("CommandContract").GetProperty("parameters").GetProperty("cases")[0].GetProperty("condition").GetString()
            .ShouldBe("(Endpoint == \"none\" || ScheduleIsGiven)");
        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseInvalidInterval").GetProperty("condition").GetString().ShouldBe("(!EveryIsValid)");
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseEveryWithOptions").GetProperty("condition").GetString().ShouldBe("(EveryContradictsOptions)");
        var registrations = postActions.Single(action => action.GetProperty("id").GetString() == "registerSlice")
            .GetProperty("manualInstructions").EnumerateArray()
            .Where(instruction => instruction.GetProperty("condition").GetString()!.StartsWith("(EveryIsGiven && !RetryIsGiven", StringComparison.Ordinal)
                && instruction.GetProperty("condition").GetString()!.EndsWith(" && !AtStart)", StringComparison.Ordinal))
            .Select(instruction => instruction.GetProperty("text").GetString()!)
            .ToArray();
        registrations.Length.ShouldBe(2);
        registrations[0].ShouldContain("            .AddRecurringCommand<CommandNameCommand, Guid>(\"ModuleName:CommandName\", TimeSpan.Parse(\"RecurringInterval\", CultureInfo.InvariantCulture))\n");
        registrations[1].ShouldContain("            .AddRecurringCommand<CommandNameCommand, ResponseTypeName>(\"ModuleName:CommandName\", TimeSpan.Parse(\"RecurringInterval\", CultureInfo.InvariantCulture))\n");
        registrations.ShouldAllBe(text => text.Contains("using System.Globalization;\n") && !text.Contains("Endpoint.Map(group)") && !text.Contains("Validator"));

        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        tests.ShouldContain("var cycles = new RecurringCommandCycles<CommandNameCommand, Guid>(app);");
        tests.ShouldContain("for (var cycle = 1; cycle <= 3; cycle++)");
    }

    // PB-082: --daily-at takes a time of day on 24 hours, --time-zone an IANA id or UTC, never a Windows name, and --retry a delay that
    // a timer can wait and a count from 1 to 99.
    [Theory]
    [InlineData("DailyAtIsValid", "04:30", true)]
    [InlineData("DailyAtIsValid", "00:00", true)]
    [InlineData("DailyAtIsValid", "23:59", true)]
    [InlineData("DailyAtIsValid", "", true)]
    [InlineData("DailyAtIsValid", "4:30", false)]
    [InlineData("DailyAtIsValid", "24:00", false)]
    [InlineData("DailyAtIsValid", "04:60", false)]
    [InlineData("DailyAtIsValid", "04:30:00", false)]
    [InlineData("TimeZoneIsValid", "America/Toronto", true)]
    [InlineData("TimeZoneIsValid", "America/Argentina/Buenos_Aires", true)]
    [InlineData("TimeZoneIsValid", "Etc/GMT+5", true)]
    [InlineData("TimeZoneIsValid", "UTC", true)]
    [InlineData("TimeZoneIsValid", "", true)]
    [InlineData("TimeZoneIsValid", "Eastern Standard Time", false)]
    [InlineData("TimeZoneIsValid", "Toronto", false)]
    [InlineData("TimeZoneIsValid", "america/toronto", false)]
    [InlineData("TimeZoneIsValid", "America/Toronto\"", false)]
    [InlineData("RetryIsValid", "01:00:00x3", true)]
    [InlineData("RetryIsValid", "00:00:05x99", true)]
    [InlineData("RetryIsValid", "1.00:00:00x1", true)]
    [InlineData("RetryIsValid", "", true)]
    [InlineData("RetryIsValid", "01:00:00", false)]
    [InlineData("RetryIsValid", "01:00:00x0", false)]
    [InlineData("RetryIsValid", "01:00:00x100", false)]
    [InlineData("RetryIsValid", "00:00:00x3", false)]
    [InlineData("RetryIsValid", "49.00:00:00x3", false)]
    [InlineData("RetryIsValid", "01:00:00:3", false)]
    public void Command_item_template_accepts_a_daily_time_a_time_zone_and_retries_it_can_write(string symbol, string value, bool accepted)
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(CommandTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));

        Matches(template.RootElement.GetProperty("symbols"), symbol, value).ShouldBe(accepted);
    }

    // PB-082: --daily-at, --time-zone and --retry generate a system command without parameter that AddRecurringCommand sends every day
    // at a local time, again after a failed cycle, with integration tests of two days of cycles and of the retries. They refuse the
    // options they contradict. The hour and the minute of --daily-at are written as the arguments of new TimeOnly.
    [Fact]
    public void Command_item_template_generates_a_daily_command_with_retries_and_refuses_the_options_it_contradicts()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));

        foreach (var (symbol, option) in new[] { ("DailyAt", "daily-at"), ("TimeZone", "time-zone"), ("Retry", "retry") })
        {
            symbols.GetProperty(symbol).GetProperty("datatype").GetString().ShouldBe("text");
            host.RootElement.GetProperty("symbolInfo").GetProperty(symbol).GetProperty("longName").GetString().ShouldBe(option);
        }
        foreach (var (symbol, value, written) in new[]
        {
            ("DailyAtHour", "04:30", "4"), ("DailyAtMinute", "04:30", "30"), ("DailyAtHour", "00:05", "0"), ("DailyAtMinute", "00:05", "5"),
            ("DailyAtHour", "23:00", "23"), ("DailyAtMinute", "23:00", "0"), ("RetryDelay", "01:00:00x3", "01:00:00"), ("RetryCount", "1.00:00:00x12", "12"),
        })
        {
            var step = symbols.GetProperty(symbol).GetProperty("parameters").GetProperty("steps").EnumerateArray().ShouldHaveSingleItem();
            Regex.Replace(value, step.GetProperty("regex").GetString()!, step.GetProperty("replacement").GetString()!).ShouldBe(written);
        }
        symbols.GetProperty("TimeZoneOrDefault").GetProperty("replaces").GetString().ShouldBe("RecurringTimeZone");
        symbols.GetProperty("DefaultTimeZone").GetProperty("parameters").GetProperty("value").GetString().ShouldBe("UTC");
        symbols.GetProperty("ScheduleIsGiven").GetProperty("value").GetString().ShouldBe("(EveryIsGiven || DailyAtIsGiven || AtStart)");
        symbols.GetProperty("DailyAtContradictsOptions").GetProperty("value").GetString()
            .ShouldBe("(DailyAtIsGiven && (ParametersNamesId || ParametersIsList || Endpoint == \"http\"))");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain(
            "DailyAtIsValid && TimeZoneIsValid && RetryIsValid && !EveryWithDailyAt && !DailyAtContradictsOptions && !TimeZoneWithoutDailyAt && !RetryWithoutSchedule");
        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        foreach (var (refusal, condition) in new[]
        {
            ("refuseInvalidDailyTime", "(!DailyAtIsValid)"), ("refuseInvalidTimeZone", "(!TimeZoneIsValid)"), ("refuseInvalidRetry", "(!RetryIsValid)"),
            ("refuseEveryWithDailyTime", "(EveryWithDailyAt)"), ("refuseDailyTimeWithOptions", "(DailyAtContradictsOptions)"),
            ("refuseTimeZoneWithoutDailyTime", "(TimeZoneWithoutDailyAt)"), ("refuseRetryWithoutSchedule", "(RetryWithoutSchedule)"),
        })
            postActions.Single(action => action.GetProperty("id").GetString() == refusal).GetProperty("condition").GetString().ShouldBe(condition);
        var registrations = postActions.Single(action => action.GetProperty("id").GetString() == "registerSlice")
            .GetProperty("manualInstructions").EnumerateArray()
            .ToDictionary(instruction => instruction.GetProperty("condition").GetString()!, instruction => instruction.GetProperty("text").GetString()!);
        registrations["(DailyAtIsGiven && !RetryIsGiven && ResponseIsId && !AtStart)"].ShouldContain(
            "            .AddRecurringCommand<CommandNameCommand, Guid>(\"ModuleName:CommandName\", RecurringSchedule.DailyAt(new TimeOnly(RecurringHour, RecurringMinute), \"RecurringTimeZone\"))\n");
        registrations["(DailyAtIsGiven && !RetryIsGiven && ResponseIsId && !AtStart)"].ShouldNotContain("using System.Globalization;");
        registrations["(DailyAtIsGiven && RetryIsGiven && ResponseIsDto && !AtStart)"].ShouldContain(
            "            .AddRecurringCommand<CommandNameCommand, ResponseTypeName>(\"ModuleName:CommandName\", RecurringSchedule.DailyAt(new TimeOnly(RecurringHour, RecurringMinute), \"RecurringTimeZone\")"
            + ".WithRetries(TimeSpan.Parse(\"RecurringDelayOfRetries\", CultureInfo.InvariantCulture), RecurringCountOfRetries))\n");
        registrations["(EveryIsGiven && RetryIsGiven && ResponseIsId && !AtStart)"].ShouldContain(
            "            .AddRecurringCommand<CommandNameCommand, Guid>(\"ModuleName:CommandName\", RecurringSchedule.Every(TimeSpan.Parse(\"RecurringInterval\", CultureInfo.InvariantCulture))"
            + ".WithRetries(TimeSpan.Parse(\"RecurringDelayOfRetries\", CultureInfo.InvariantCulture), RecurringCountOfRetries))\n");
        registrations.Where(registration => registration.Key.Contains("RetryIsGiven && ", StringComparison.Ordinal) && !registration.Key.Contains("!RetryIsGiven", StringComparison.Ordinal))
            .ShouldAllBe(registration => registration.Value.Contains("using System.Globalization;\n"));

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"));
        slice.ShouldContain("sends a new one every day at RecurringDailyAt in\n// RecurringTimeZone");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        tests.ShouldContain("    public async Task Runs_a_cycle_every_day_at_its_local_time()");
        tests.ShouldContain("TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(due, zone).DateTime).ShouldBe(new TimeOnly(RecurringHour, RecurringMinute));");
        tests.ShouldContain("    public async Task Sends_a_failed_cycle_again_at_each_retry_then_waits_for_its_next_instant()");
        tests.ShouldContain("cycles.FailNext(1 + RecurringCountOfRetries);");
    }

    // PB-082: AddRecurringCommand sends any command without parameter on an interval or a daily schedule, with retries, and
    // RecurringCommandCycles waits for the instant that the service waits for, fails cycles and configures its instance.
    [Fact]
    public void Recurring_commands_follow_a_daily_schedule_with_retries_and_their_cycles_configure_their_instance()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var service = File.ReadAllText(Path.Combine(template, "src", "MyApp", "Shared", "Messaging", "RecurringCommand.cs"));
        var cycles = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "RecurringCommandCycles.cs"));

        service.ShouldContain("public static IServiceCollection AddRecurringCommand<TCommand, TResponse>(this IServiceCollection services, string section, RecurringSchedule schedule, string? label = null)\n        where TCommand : ICommand<TResponse>, new()");
        service.ShouldNotContain("where TCommand : ISystemCommand<TResponse>");
        service.ShouldContain("public static RecurringSchedule DailyAt(TimeOnly time, string timeZone)");
        service.ShouldContain("public RecurringSchedule WithRetries(TimeSpan delay, int retries)");
        service.ShouldContain("Task.Delay(due - now, timeProvider, stoppingToken)");
        cycles.ShouldContain("public RecurringCommandCycles(AppFactory app, Action<IWebHostBuilder>? configure = null, DateTimeOffset? start = null)");
        cycles.ShouldContain("public async Task<DateTimeOffset> NextDueAsync()");
        cycles.ShouldContain("public void FailNext(int cycles)");
        cycles.ShouldContain("where TCommand : ICommand<TResponse>, new()");
    }

    // PB-082: the agent kit says how to send a command every day or again after a failed cycle, and that a command with its endpoint
    // is scheduled by the same line.
    [Fact]
    public void Agent_guidance_says_how_to_schedule_a_command_every_day_with_retries()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var agents = File.ReadAllText(Path.Combine(template, "AGENTS.md"));
        var addSlice = SkillText(Path.Combine(template, ".claude", "skills", "add-slice"));

        agents.ShouldContain("`--every <interval>` or `--daily-at <hh:mm> --time-zone <id>` for one sent at regular intervals or every day (`--retry <delay>x<count>` after a failed cycle)");
        agents.ShouldContain("The same line schedules a command without parameter that keeps its endpoint.");
        addSlice.ShouldContain("--name <Slice> --daily-at 04:30 --time-zone America/Toronto --retry 01:00:00x3");
        addSlice.ShouldContain("its endpoint and its schedule both send it, and its endpoint stays (HS004)");
        addSlice.ShouldContain("`FailNext(count)` fails the next cycles before the pipeline");
        addSlice.ShouldContain("Its second argument configures the instance that runs the cycles");
    }

    // PB-083: a recurring command checks the conditions that its module registers before each send, in a scope of their own, and
    // may also be sent at start. RecurringCommandCycles throws a held cycle, ProgramTests names a condition its module forgot, and
    // AppFactory logs each hosted service it removes.
    [Fact]
    public void Recurring_commands_check_their_conditions_before_each_send_and_AppFactory_logs_the_hosted_services_it_removes()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var service = File.ReadAllText(Path.Combine(template, "src", "MyApp", "Shared", "Messaging", "RecurringCommand.cs"));
        var cycles = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "RecurringCommandCycles.cs"));
        var appFactory = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "AppFactory.cs"));
        var programTests = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "ProgramTests.cs"));

        service.ShouldContain("public interface IRecurringCommandCondition<TCommand>\n{\n");
        service.ShouldContain("    Task<string?> CheckAsync(RecurringCycle cycle, CancellationToken cancellationToken);");
        service.ShouldContain("public sealed record RecurringCycle(DateTimeOffset Due, bool AtStart, int Retry);");
        service.ShouldContain("public RecurringSchedule AlsoAtStart() => this with { SendsAtStart = true };");
        service.ShouldContain("scope.ServiceProvider.GetServices<IRecurringCommandCondition<TCommand>>()");
        service.ShouldContain("logger.LogInformation(\"{Command} is not sent: {Reason}\", command, reason);");
        cycles.ShouldContain("public void Held(string reason) => _outcomes.Writer.TryWrite(() => throw new HeldCycleException(reason));");
        cycles.ShouldContain("public sealed class HeldCycleException(string reason) : Exception(reason);");
        appFactory.ShouldContain("\"AppFactory removed the hosted service {HostedService} of the application: a test that needs it calls KeepHostedService<{KeptService}>() on its AppFactory\"");
        programTests.ShouldContain("typeof(IDomainEventHandler<>), typeof(IRecurringCommandCondition<>)];");
    }

    // PB-109: the handler of a recurring command reads the cycle that sent it from RecurringCycleContext, which the service fills in
    // the scope of each send, and add-slice and AGENTS.md name it.
    [Fact]
    public void The_handler_of_a_recurring_command_reads_the_cycle_that_sent_it()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var service = File.ReadAllText(Path.Combine(template, "src", "MyApp", "Shared", "Messaging", "RecurringCommand.cs"));
        var tests = File.ReadAllText(Path.Combine(template, "tests", "MyApp.Tests", "Shared", "Messaging", "RecurringCommandTests.cs"));
        var agents = File.ReadAllText(Path.Combine(template, "AGENTS.md"));
        var addSlice = SkillText(Path.Combine(template, ".claude", "skills", "add-slice"));

        service.ShouldContain("public sealed class RecurringCycleContext\n{\n    public RecurringCycle? Current { get; internal set; }\n}");
        service.ShouldContain("services.TryAddScoped<RecurringCycleContext>();");
        service.ShouldContain("scope.ServiceProvider.GetRequiredService<RecurringCycleContext>().Current = cycle;");
        tests.ShouldContain("public async Task Tells_the_handler_the_cycle_that_sent_its_command()");
        tests.ShouldContain("public async Task Tells_no_cycle_to_the_handler_of_a_command_sent_through_IMediator()");
        agents.ShouldContain("Its handler reads the instant of its cycle from `RecurringCycleContext.Current`, `null` when the command comes another way.");
        addSlice.ShouldContain("injects `RecurringCycleContext` and reads `Current.Due`, the instant of the cycle, rather than `TimeProvider`");
    }

    // PB-083: the agent kit says how a job decides whether to run, and how a setting is checked at start.
    [Fact]
    public void Agent_guidance_says_how_a_job_decides_whether_to_run()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var agents = File.ReadAllText(Path.Combine(template, "AGENTS.md"));
        var addSlice = SkillText(Path.Combine(template, ".claude", "skills", "add-slice"));

        agents.ShouldContain("A job decides whether to run through an `IRecurringCommandCondition<TCommand>` in the folder of its slice, checked before each send, which reads options or `AppDbContext` and never writes (HS006)");
        agents.ShouldContain("The setting a job needs is checked there, never by a hosted service that only logs it nor `ValidateOnStart`.");
        agents.ShouldContain("and the logs name each one removed.");
        addSlice.ShouldContain("registered after its handler with `.AddScoped<IRecurringCommandCondition<TCommand>, <Slice>Condition>()`");
        addSlice.ShouldContain("the cycle sends nothing and is not retried, the reason is logged once until it changes");
        addSlice.ShouldContain("`AlsoAtStart()` on the `RecurringSchedule`, which `--at-start` chains, or the key `<Module>:<Slice>:AtStart`");
        addSlice.ShouldContain("its condition holds it back when `cycle.AtStart` and a version covers the day, and lets the nightly cycles go");
        addSlice.ShouldContain("A cycle that a condition holds back throws `HeldCycleException`, whose message is the reason");
    }

    // PB-084: HS006 examines the hosted services and the conditions of a slice, and the agent kit and the sheet say so.
    [Fact]
    public void Agent_guidance_says_that_HS006_covers_the_hosted_services_and_conditions_of_a_slice()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var agents = File.ReadAllText(Path.Combine(template, "AGENTS.md"));
        var addSlice = SkillText(Path.Combine(template, ".claude", "skills", "add-slice"));
        var sheet = File.ReadAllText(Path.Combine(template, "docs", "rules", "HS006.md"));

        agents.ShouldContain("Any other hosted service lives in the folder of the slice it triggers, sends each command through `IMediator` in a scope of its own, never writes nor tracks (HS006)");
        addSlice.ShouldContain("HS006 reports a write or a tracked read in a condition");
        addSlice.ShouldContain("never writes itself and reads, if it must, with `AsNoTracking()` on a query that loads an entity");
        sheet.ShouldStartWith("# HS006: a query handler, a hosted service or a condition of a slice reads without tracking and never writes");
        sheet.ShouldContain("- **A hosted service**: a class that implements `IHostedService`, directly or through `BackgroundService`");
        sheet.ShouldContain("- **A condition of a recurring command**: a class that implements `IRecurringCommandCondition<TCommand>`");
        sheet.ShouldContain("The hosted services of `Shared`, such as `RecurringCommandService<TCommand, TResponse>`, and those declared in the namespace of a module outside its slices, are not.");
    }

    // PB-090: HS006 asks AsNoTracking() only of a query that loads an entity. AGENTS.md, add-slice and the comment of
    // IRecurringCommandCondition say so for a query handler, a condition and a hosted service, as HS006.md does: AnyAsync, CountAsync
    // and a projection to values need none. The pack copies add-slice into .agents/skills/ as is, which the test of the pack checks.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_says_that_a_read_that_loads_no_entity_needs_no_AsNoTracking(bool noSample)
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(template, "AGENTS.md")), noSample);
        var addSlice = SkillText(Path.Combine(template, ".claude", "skills", "add-slice"));
        var service = File.ReadAllText(Path.Combine(template, "src", "MyApp", "Shared", "Messaging", "RecurringCommand.cs"));
        var sheet = File.ReadAllText(Path.Combine(template, "docs", "rules", "HS006.md"));
        const string noEntity = "such as `AnyAsync`, `CountAsync` or a projection to values";

        MarkdownLines(agents).ShouldBeLessThan(150);
        agents.SkipWhile(line => line != "## Golden rules").Single(line => line.StartsWith("5. A command handler", StringComparison.Ordinal)).ShouldContain(
            "A query handler never writes, never calls `Find` nor `AsTracking`, starts each query that loads an entity with `AsNoTracking()`, "
            + $"and projects to a DTO of values: a read that loads no entity, {noEntity}, needs no `AsNoTracking()` (HS006).");
        var background = agents.Single(line => line.StartsWith("   - **Background work**", StringComparison.Ordinal));
        background.ShouldContain($"which reads options or `AppDbContext` and never writes (HS006): `AsNoTracking()` on a query that loads an entity, none on a read that loads none, {noEntity}.");
        background.ShouldNotContain("`AppDbContext` with `AsNoTracking()`");

        addSlice.ShouldContain($"A query that loads an entity starts with `AsNoTracking()`, and a read that loads none, {noEntity}, needs none: HS006 reports a write or a tracked read in a condition.");
        addSlice.ShouldContain($"with `AsNoTracking()` on a query that loads an entity, which a read that loads none, {noEntity}, does not need (HS006)");
        addSlice.ShouldContain($"HS006 requires it on each query that loads an entity, while a read that loads none, {noEntity}, needs none.");
        addSlice.ShouldNotContain("`AppDbContext` with `AsNoTracking()`");

        service.ShouldContain("// database through AppDbContext, and never writes: what the cycle does is the work of the command. A query that loads an entity\n"
            + "// starts with AsNoTracking(), and a read that loads none, such as AnyAsync, CountAsync or a projection to values, needs none (HS006).");
        sheet.ShouldContain("A query whose result holds no entity is compliant without `AsNoTracking()`");
        sheet.ShouldContain("A hosted service or a condition projects to the values it needs, or asks `AnyAsync` or `CountAsync`.");
    }

    // PB-098: a slice reads the aggregates of another module through AppDbContext, joined to its own in one SQL query, without
    // tracking, and never writes them. HS012.md shows the join and keeps the abstraction of the public contract for a service or an
    // isolated piece of data, add-slice and AGENTS.md point to it. No diagnostic changes. The pack copies add-slice into
    // .agents/skills/ as is, which the test of the pack checks.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_says_that_a_slice_reads_the_aggregates_of_another_module_and_never_writes_them(bool noSample)
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(template, "AGENTS.md")), noSample);
        var addSlice = SkillText(Path.Combine(template, ".claude", "skills", "add-slice"));
        var sheet = File.ReadAllText(Path.Combine(template, "docs", "rules", "HS012.md"));

        MarkdownLines(agents).ShouldBeLessThan(150);
        agents.SkipWhile(line => line != "## Golden rules").Single(line => line.StartsWith("3. A module uses", StringComparison.Ordinal)).ShouldBe(
            "3. A module uses another module only through its public contract: the types directly in `MyApp.Features.<Module>` (HS012). "
            + "A slice may still read the aggregates of another module with `AsNoTracking()`, joined to its own, but never writes them (`docs/rules/HS012.md`).");

        addSlice.ShouldContain("A query that reads two modules joins the aggregates of the other module the same way, through `AppDbContext` and in one SQL query, "
            + "on keys of the same type, and never writes them: their changes go through their own module, as `docs/rules/HS012.md` shows in \"Reading the aggregates of another module\"");

        sheet.ShouldContain("This includes the aggregates of another module, which a slice reads but never writes: see [Reading the aggregates of another module](#reading-the-aggregates-of-another-module).");
        var paragraph = sheet[sheet.IndexOf("\n## Reading the aggregates of another module\n", StringComparison.Ordinal)..sheet.IndexOf("\n## Diagnostic\n", StringComparison.Ordinal)];
        paragraph.ShouldContain("A slice may read the aggregates of another module through `AppDbContext`, in a query that joins them to its own aggregates in SQL");
        paragraph.ShouldContain("`AsNoTracking()` on each query that loads an entity, and a projection with `Select` to a DTO of values, never the aggregate of the other module itself.");
        paragraph.ShouldContain("join booking in db.Set<Booking>().AsNoTracking() on invoice.BookingId equals booking.Id");
        paragraph.ShouldContain("from invoice in db.Set<Invoice>().AsNoTracking()");
        paragraph.ShouldContain("select new UnpaidInvoiceDto(");
        paragraph.ShouldContain("Join on keys of the same type");
        paragraph.ShouldContain("A slice never writes the aggregates of another module: it never adds, removes nor changes one, through `Add`, `Remove`, `ExecuteUpdate`, `ExecuteDelete` or a method of the aggregate, and never tracks one.");
        paragraph.ShouldContain("a change goes through that module: one of its own commands, or a reaction of that module to a domain event of the module that needs the change");

        sheet.ShouldContain("3. **A module needs a service of another module, or an isolated piece of its data**");
        sheet.ShouldContain("A query that joins the aggregates of the other module to its own reads them directly instead, as [Reading the aggregates of another module](#reading-the-aggregates-of-another-module) shows");
        sheet.ShouldContain("HS012: 'RoomsModule' in module 'Rooms' uses 'BookingDto' from slice 'Bookings/GetBooking' of module 'Bookings'. A module uses another module only through its public contract.");
    }

    // PB-094: hardslice-condition generates the condition of a command that AddRecurringCommand sends, in the folder of its slice, and
    // its integration tests at the same path (HS004, HS018), and nothing else. It reads the slices from Directory.Build.targets.
    [Fact]
    public void Condition_item_template_generates_the_condition_of_a_command_and_its_integration_tests_only()
    {
        var root = ConditionTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");

        Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ShouldBe(ConditionTemplateFiles.Order(StringComparer.Ordinal));
        config.GetProperty("shortName").GetString().ShouldBe("hardslice-condition");
        config.GetProperty("tags").GetProperty("type").GetString().ShouldBe("item");
        symbols.GetProperty("AppName").GetProperty("binding").GetString().ShouldBe("msbuild:RootNamespace");
        symbols.GetProperty("ModuleFiles").GetProperty("binding").GetString().ShouldBe("msbuild:HardSliceModuleFiles");
        symbols.GetProperty("SliceFiles").GetProperty("binding").GetString().ShouldBe("msbuild:HardSliceSliceFiles");
        foreach (var (symbol, option, token) in new[] { ("Module", "module", "ModuleName"), ("Command", "command", "CommandName") })
        {
            symbols.GetProperty(symbol).GetProperty("isRequired").GetBoolean().ShouldBeTrue();
            symbols.GetProperty(symbol).GetProperty("replaces").GetString().ShouldBe(token);
            host.RootElement.GetProperty("symbolInfo").GetProperty(symbol).GetProperty("longName").GetString().ShouldBe(option);
        }
        symbols.GetProperty("Response").TryGetProperty("defaultValue", out _).ShouldBeFalse();
        host.RootElement.GetProperty("symbolInfo").GetProperty("Response").GetProperty("longName").GetString().ShouldBe("response");
        var steps = symbols.GetProperty("ResponseType").GetProperty("parameters").GetProperty("steps").EnumerateArray().ToArray();
        foreach (var (response, written) in new[] { ("id", "Guid"), ("none", "bool"), ("ImportedScheduleDto", "ImportedScheduleDto") })
            steps.Aggregate(response, (value, step) => Regex.Replace(value, step.GetProperty("regex").GetString()!, step.GetProperty("replacement").GetString()!)).ShouldBe(written);
        symbols.GetProperty("ResponseType").GetProperty("replaces").GetString().ShouldBe("ResponseTypeName");
        config.GetProperty("sources")[0].GetProperty("modifiers")[0].GetProperty("condition").GetString().ShouldBe("(!Accepted)");
        File.ReadAllText(Path.Combine(TemplateRoot(FindRepositoryRoot()), "Directory.Build.targets"))
            .ShouldContain("<HardSliceSliceFiles>$([System.String]::Join(';', $([System.IO.Directory]::GetFiles('$(MSBuildProjectDirectory)/Features', '*.cs', 'System.IO.SearchOption.AllDirectories'))))</HardSliceSliceFiles>");
    }

    // PB-094: the condition is internal sealed, implements IRecurringCommandCondition<TCommand> and holds a marker in place of its
    // rule. Its tests hold a cycle back with its reason and let one go, through RecurringCommandCycles, with a marker in place of
    // the state of each.
    [Fact]
    public void Condition_item_template_decides_on_each_cycle_and_tests_a_held_cycle_and_a_sent_one()
    {
        var root = ConditionTemplateRoot(FindRepositoryRoot());
        var condition = File.ReadAllLines(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandNameCondition.cs"));
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameConditionTests.cs"));

        condition.ShouldContain("namespace MyApp.Features.ModuleName.CommandName;");
        condition.ShouldContain("internal sealed class CommandNameCondition : IRecurringCommandCondition<CommandNameCommand>");
        condition.ShouldContain("    public Task<string?> CheckAsync(RecurringCycle cycle, CancellationToken cancellationToken) =>");
        condition.Count(line => Regex.IsMatch(line, @"^(public|internal) ")).ShouldBe(1);
        string.Join('\n', condition).ShouldContain("\"TODO(hardslice): implement CommandNameCondition: receive what it reads by its constructor");
        string.Join('\n', condition).ShouldContain("Never write.");
        tests.ShouldContain("namespace MyApp.IntegrationTests.Features.ModuleName.CommandName;");
        tests.ShouldContain("    public async Task Holds_a_cycle_back_with_its_reason()");
        tests.ShouldContain("    public async Task Lets_a_cycle_go_and_sends_the_command()");
        Regex.Count(tests, Regex.Escape("        var cycles = new RecurringCommandCycles<CommandNameCommand, ResponseTypeName>(app);")).ShouldBe(3);
        Regex.Count(tests, Regex.Escape("        // TODO(hardslice): set up the state in which CommandNameCondition ")).ShouldBe(3);
        tests.ShouldContain("var held = await Should.ThrowAsync<HeldCycleException>(cycles.RunNextAsync());");
        tests.ShouldContain("held.Message.ShouldBe(\"TODO(hardslice): ");
        tests.ShouldContain("(await cycles.NextDueAsync()).ShouldBeGreaterThan(cycles.Clock.GetUtcNow(), ");
    }

    // PB-158, Brenier 63 and 69: the tests of a condition named RecurringCommandCycles<TCommand, Guid> by default, which a command that
    // returns its DTO did not compile with. Without --response, they let the compiler read what the command returns from its
    // declaration, through RecurringCommandCycles.Of. --response still names it. --never-holds-back leaves out the test of a cycle
    // held back, for a condition that only delays a cycle.
    [Fact]
    public void Condition_item_template_reads_the_response_of_the_command_and_leaves_out_the_held_cycle_of_a_condition_that_never_holds_back()
    {
        var root = ConditionTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameConditionTests.cs"));
        var condition = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandNameCondition.cs"));
        var cycles = File.ReadAllText(Path.Combine(TemplateRoot(FindRepositoryRoot()), "tests", "MyApp.IntegrationTests", "RecurringCommandCycles.cs"));

        symbols.GetProperty("ResponseGiven").GetProperty("parameters").GetProperty("source").GetString().ShouldBe("ResponseOrEmpty");
        symbols.GetProperty("ResponseIsAccepted").GetProperty("value").GetString().ShouldBe("(!ResponseGiven || ResponseIsId || ResponseIsNone || ResponseIsPascalCase)");
        symbols.GetProperty("NeverHoldsBack").GetProperty("datatype").GetString().ShouldBe("bool");
        host.RootElement.GetProperty("symbolInfo").GetProperty("NeverHoldsBack").GetProperty("longName").GetString().ShouldBe("never-holds-back");
        Regex.Count(tests, Regex.Escape("#if (ResponseGiven)\n        var cycles = new RecurringCommandCycles<CommandNameCommand, ResponseTypeName>(app);\n#else\n"
            + "        var cycles = RecurringCommandCycles.Of(app, (CommandNameCommand command) => command);\n#endif\n")).ShouldBe(3);
        tests.ShouldContain("#if (!NeverHoldsBack)\n    [Fact]\n    public async Task Holds_a_cycle_back_with_its_reason()");
        tests[tests.IndexOf("#else\n    // CommandNameCondition never holds", StringComparison.Ordinal)..].ShouldNotContain("Holds_a_cycle_back");
        condition.ShouldContain("#if (NeverHoldsBack)\n    // Always null: the command is sent at each cycle, once the condition returns.");
        cycles.ShouldContain("public static class RecurringCommandCycles\n{\n    public static RecurringCommandCycles<TCommand, TResponse> Of<TCommand, TResponse>(\n"
            + "        AppFactory app,\n        Func<TCommand, ICommand<TResponse>> command,\n");
    }

    // PB-094: every refusal fails the generation, after excluding every file, and says that nothing was created. The last action prints
    // the registration of the condition after the handler of the command.
    [Fact]
    public void Condition_item_template_refuses_with_an_error_that_creates_nothing()
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(ConditionTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var postActions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        var refusals = postActions.Where(action => action.GetProperty("id").GetString()!.StartsWith("refuse", StringComparison.Ordinal)).ToArray();

        refusals.Select(action => action.GetProperty("id").GetString()).ShouldBe([
            "refuseUnknownApplication", "refuseInvalidModule", "refuseMissingModule", "refuseInvalidCommand", "refuseCommandSuffix",
            "refuseUnknownSlices", "refuseMissingSlice", "refuseMissingCommand", "refuseExistingCondition", "refuseInvalidResponse"]);
        refusals.ShouldAllBe(action => !action.GetProperty("continueOnError").GetBoolean());
        refusals.Select(action => action.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!)
            .ShouldAllBe(text => text.StartsWith("error: ") && text.EndsWith(" Nothing was created."));
        template.RootElement.GetProperty("symbols").GetProperty("Accepted").GetProperty("value").GetString().ShouldBe("(SliceIsAccepted && ResponseIsAccepted)");
        template.RootElement.GetProperty("symbols").GetProperty("SliceIsAccepted").GetProperty("value").GetString()
            .ShouldBe("(ModuleIsAccepted && CommandIsAccepted && SliceFilesAreKnown && SliceExists && CommandExists && !ConditionExists)");
        var registration = postActions.Last();
        registration.GetProperty("condition").GetString().ShouldBe("(Accepted)");
        registration.GetProperty("continueOnError").GetBoolean().ShouldBeTrue();
        registration.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!.ShouldContain(
            "register the condition by its contract, after the handler of CommandNameCommand:\n            .AddScoped<IRecurringCommandCondition<CommandNameCommand>, CommandNameCondition>()\n");
    }

    // PB-094: the slice exists when its folder holds a source file, its command when it holds <Command>.cs or <Command>Command.cs, and
    // its condition when it holds <Command>Condition.cs, in the files that HardSliceSliceFiles lists, separated by ';'.
    [Theory]
    [InlineData("Schedule|ImportSchedule|/app/src/App/Features/Schedule/ScheduleModule.cs;/app/src/App/Features/Schedule/ImportSchedule/ImportSchedule.cs", true, true, false)]
    [InlineData("Schedule|ImportSchedule|/app/src/App/Features/Schedule/ImportSchedule/GtfsFeed.cs;/app/src/App/Features/Schedule/ImportSchedule/ImportScheduleCommand.cs", true, true, false)]
    [InlineData("Schedule|ImportSchedule|C:\\app\\src\\App\\Features\\Schedule\\ImportSchedule\\ImportSchedule.cs;C:\\app\\src\\App\\Features\\Schedule\\ImportSchedule\\ImportScheduleCondition.cs", true, true, true)]
    [InlineData("Schedule|ImportSchedule|/app/src/App/Features/Schedule/ImportSchedule/GtfsFeed.cs", true, false, false)]
    [InlineData("Schedule|ImportSchedule|/app/src/App/Features/Schedule/ImportScheduleNotes/ImportSchedule.cs", false, false, false)]
    [InlineData("Schedule|ImportSchedule|/app/src/App/Features/Realtime/ImportSchedule/ImportSchedule.cs", false, false, false)]
    [InlineData("Schedule|ImportSchedule|/app/src/App/Features/Schedule/ImportSchedule/Nested/ImportSchedule.cs", false, false, false)]
    [InlineData("Schedule|ImportSchedule|", false, false, false)]
    public void Condition_item_template_finds_the_slice_its_command_and_its_condition_in_the_files_of_the_slices(
        string probe, bool sliceExists, bool commandExists, bool conditionExists)
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(ConditionTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");

        Matches(symbols, "SliceExists", probe).ShouldBe(sliceExists);
        Matches(symbols, "CommandExists", probe).ShouldBe(commandExists);
        Matches(symbols, "ConditionExists", probe).ShouldBe(conditionExists);
    }

    // PB-094: --at-start, with --every or --daily-at, chains AlsoAtStart() to the schedule that the template prints and generates the
    // test of the cycle at start, at TestInstants.Start. PB-161: alone, it sends the command at start only, and refuses parameters or
    // an endpoint, as --every does.
    [Fact]
    public void Command_item_template_sends_a_recurring_command_at_start_too_and_at_start_only_without_a_schedule()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");

        symbols.GetProperty("AtStart").GetProperty("datatype").GetString().ShouldBe("bool");
        host.RootElement.GetProperty("symbolInfo").GetProperty("AtStart").GetProperty("longName").GetString().ShouldBe("at-start");
        symbols.GetProperty("ScheduleIsGiven").GetProperty("value").GetString().ShouldBe("(EveryIsGiven || DailyAtIsGiven || AtStart)");
        symbols.GetProperty("AtStartOnly").GetProperty("value").GetString().ShouldBe("(AtStart && !EveryIsGiven && !DailyAtIsGiven)");
        symbols.GetProperty("AtStartContradictsOptions").GetProperty("value").GetString()
            .ShouldBe("(AtStartOnly && (ParametersNamesId || ParametersIsList || Endpoint == \"http\"))");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain(" && !AtStartContradictsOptions");
        symbols.TryGetProperty("AtStartWithoutSchedule", out _).ShouldBeFalse();
        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseAtStartWithOptions")
            .GetProperty("condition").GetString().ShouldBe("(AtStartContradictsOptions)");
        var registrations = postActions.Single(action => action.GetProperty("id").GetString() == "registerSlice")
            .GetProperty("manualInstructions").EnumerateArray()
            .ToDictionary(instruction => instruction.GetProperty("condition").GetString()!, instruction => instruction.GetProperty("text").GetString()!);
        registrations.Keys.Where(condition => condition.StartsWith("(EveryIsGiven", StringComparison.Ordinal) || condition.StartsWith("(DailyAtIsGiven", StringComparison.Ordinal))
            .ShouldAllBe(condition => condition.EndsWith(" && AtStart)", StringComparison.Ordinal) || condition.EndsWith(" && !AtStart)", StringComparison.Ordinal));
        var atStart = registrations.Where(registration => registration.Key.EndsWith(" && AtStart)", StringComparison.Ordinal)).ToArray();
        atStart.Length.ShouldBe(8);
        atStart.ShouldAllBe(registration => registration.Value.Contains(".AlsoAtStart()") && registration.Value.Contains("ModuleName:CommandName:AtStart of the configuration"));
        registrations.Where(registration => registration.Key.EndsWith(" && !AtStart)", StringComparison.Ordinal)).Count().ShouldBe(8);
        registrations.Where(registration => !registration.Key.EndsWith(" && AtStart)", StringComparison.Ordinal)).ShouldAllBe(registration => !registration.Value.Contains("AlsoAtStart"));
        registrations["(EveryIsGiven && !RetryIsGiven && ResponseIsId && AtStart)"].ShouldContain(
            "            .AddRecurringCommand<CommandNameCommand, Guid>(\"ModuleName:CommandName\", RecurringSchedule.Every(TimeSpan.Parse(\"RecurringInterval\", CultureInfo.InvariantCulture)).AlsoAtStart())\n");
        registrations["(DailyAtIsGiven && RetryIsGiven && ResponseIsDto && AtStart)"].ShouldContain(
            "            .AddRecurringCommand<CommandNameCommand, ResponseTypeName>(\"ModuleName:CommandName\", RecurringSchedule.DailyAt(new TimeOnly(RecurringHour, RecurringMinute), \"RecurringTimeZone\")"
            + ".AlsoAtStart().WithRetries(TimeSpan.Parse(\"RecurringDelayOfRetries\", CultureInfo.InvariantCulture), RecurringCountOfRetries))\n");

        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        tests.ShouldContain("    public async Task Runs_a_cycle_at_start_before_the_first_instant_of_its_schedule()");
        tests.ShouldContain("        var cycles = new RecurringCommandCycles<CommandNameCommand, Guid>(app, start: TestInstants.Start);");
        tests.ShouldContain("        (await cycles.NextDueAsync()).ShouldBe(TestInstants.Start);");
        Regex.Count(tests, Regex.Escape("#if (AtStart)\n\n        // The cycle at start comes first, at TestInstants.Start")).ShouldBe(2);

        var atStartOnly = registrations.Where(registration => registration.Key.StartsWith("(AtStartOnly", StringComparison.Ordinal)).ToArray();
        atStartOnly.Length.ShouldBe(4);
        atStartOnly.ShouldAllBe(registration => registration.Value.Contains("\", RecurringSchedule.AtStart()") && !registration.Value.Contains("AlsoAtStart"));
        registrations["(AtStartOnly && RetryIsGiven && ResponseIsDto)"].ShouldContain(
            "            .AddRecurringCommand<CommandNameCommand, ResponseTypeName>(\"ModuleName:CommandName\", RecurringSchedule.AtStart()"
            + ".WithRetries(TimeSpan.Parse(\"RecurringDelayOfRetries\", CultureInfo.InvariantCulture), RecurringCountOfRetries))\n");
        tests.ShouldContain("    public async Task Creates_at_start_what_is_missing_then_never_writes_it_again()");
        tests.ShouldContain("        var second = new RecurringCommandCycles<CommandNameCommand, Guid>(app, start: TestInstants.Start.AddDays(1));");
        tests.ShouldContain("#if (AtStartOnly)\n        (await Should.ThrowAsync<InvalidOperationException>(() => cycles.NextDueAsync())).Message.ShouldContain(\"has no next cycle\"");
    }

    // PB-161 (Brenier 14, 42, 44 and 68): AddRecurringCommand gives each cycle end to the journals of the application, a label and
    // the next cycle of each task to IRecurringTaskStatus, a schedule at start only, and a cycle at start after the one of another
    // command. RecurringCommandCycles tells that a schedule at start only has no next cycle.
    [Fact]
    public void Recurring_commands_journal_each_cycle_tell_their_status_and_order_their_cycles_at_start()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var service = File.ReadAllText(Path.Combine(template, "src", "MyApp", "Shared", "Messaging", "RecurringCommand.cs"));
        var cycles = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "RecurringCommandCycles.cs"));
        var tests = File.ReadAllText(Path.Combine(template, "tests", "MyApp.Tests", "Shared", "Messaging", "RecurringCommandTests.cs"));

        service.ShouldContain("public interface IRecurringCycleJournal\n{\n    Task RecordAsync(RecurringCycleEnd end, CancellationToken cancellationToken);\n}");
        service.ShouldContain("public sealed record RecurringCycleEnd(string Command, RecurringCycle Cycle, DateTimeOffset StartedAt, DateTimeOffset EndedAt, string? HeldBecause, Exception? Failure)");
        service.ShouldContain("public sealed record RecurringTask(string Command, string Label, RecurringSchedule Schedule, RecurringCycle? Next, bool Running);");
        service.ShouldContain("public interface IRecurringTaskStatus\n{\n    IReadOnlyList<RecurringTask> Tasks { get; }\n}");
        service.ShouldContain("public static RecurringSchedule AtStart() => new() { SendsAtStart = true };");
        service.ShouldContain("public RecurringSchedule After<TCommand>() => this with { RunsAfter = typeof(TCommand) };");
        service.ShouldContain("await JournalAsync(new RecurringCycleEnd(command, cycle, startedAt, timeProvider.GetUtcNow(), reason, failure), stoppingToken);");
        cycles.ShouldContain("public void Ended() => _waits.Writer.TryComplete();");
        tests.ShouldContain("public async Task Tells_its_journals_how_each_cycle_ended_held_failed_or_succeeded()");
        tests.ShouldContain("public async Task Tells_each_task_its_label_its_schedule_and_the_cycle_its_service_waits_for()");
        tests.ShouldContain("public async Task Sends_a_schedule_at_start_once_with_its_retries_then_never_again()");
        tests.ShouldContain("public async Task Starts_its_cycle_at_start_once_the_one_of_the_command_it_follows_has_ended()");
    }

    // PB-094: RecurringCommandCycles starts the application of its cycles at start, TestInstants.Start by default, so that a test of
    // the cycle at start never moves Clock before the first use of Services. The agent kit names hardslice-condition and --at-start.
    [Fact]
    public void Recurring_command_cycles_start_at_a_chosen_instant_and_the_agent_kit_generates_conditions_and_cycles_at_start()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var cycles = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "RecurringCommandCycles.cs"));
        var agents = File.ReadAllText(Path.Combine(template, "AGENTS.md"));
        var addSlice = SkillText(Path.Combine(template, ".claude", "skills", "add-slice"));

        cycles.ShouldContain("public RecurringCommandCycles(AppFactory app, Action<IWebHostBuilder>? configure = null, DateTimeOffset? start = null)");
        cycles.ShouldContain("        Clock = new FakeTimeProvider(start ?? TestInstants.Start);");
        cycles.ShouldContain("Clock is\n    // set to it before the host starts, so a test never moves Clock with SetUtcNow before the first use of Services.");
        agents.ShouldContain("`dotnet new hardslice-condition --project src/MyApp/MyApp.csproj --module <Module> --command <Slice>` generates it with its tests, for a new or an existing command.");
        agents.ShouldContain("which `--every`, `--daily-at`, `--retry` and `--at-start` (`AlsoAtStart()`, also sent once at start, or alone `RecurringSchedule.AtStart()`, at start only");
        addSlice.ShouldContain("dotnet new hardslice-condition --project src/MyApp/MyApp.csproj --module <Module> --command <Slice>\n");
        addSlice.ShouldContain("With either, `--at-start` also sends the command once when the application starts, before the first instant of its schedule");
        addSlice.ShouldContain("An existing command without parameter gets its schedule the same way. No template writes that line: test its cycles with `RecurringCommandCycles`");
        addSlice.ShouldContain("`TestInstants.Start` unless the third argument of `RecurringCommandCycles`, `start`, gives another instant");
    }

    // PB-087: hardslice-aggregate maps a concurrency token on xmin, AppDbContext saves the root of a changed child so that the
    // token of the root covers it, and the agent kit tells a creation under a unique key, a concurrent change and a merge apart.
    [Fact]
    public void Aggregates_get_a_concurrency_token_and_the_agent_kit_tells_the_three_concurrent_cases_apart()
    {
        var repositoryRoot = FindRepositoryRoot();
        var template = TemplateRoot(repositoryRoot);
        var mapping = File.ReadAllText(Path.Combine(AggregateTemplateRoot(repositoryRoot), "src", "MyApp", "Features", "ModuleName", "AggregateNameConfiguration.cs"));
        var aggregate = File.ReadAllText(Path.Combine(AggregateTemplateRoot(repositoryRoot), "src", "MyApp.Domain", "ModuleName", "AggregateName.cs"));
        var context = File.ReadAllText(Path.Combine(template, "src", "MyApp", "Shared", "Persistence", "AppDbContext.cs"));
        var agents = File.ReadAllText(Path.Combine(template, "AGENTS.md"));
        var addSlice = SkillText(Path.Combine(template, ".claude", "skills", "add-slice"));
        var addAggregate = SkillText(Path.Combine(template, ".claude", "skills", "add-aggregate"));

        mapping.ShouldContain("        builder.Property<uint>(\"RowVersion\").IsRowVersion();\n");
        mapping.ShouldContain("TransactionBehavior answers it with 409");
        aggregate.ShouldNotContain("RowVersion");
        context.ShouldContain("SaveRootsOfChangedChildren();\n        return base.SaveChanges(acceptAllChangesOnSuccess);");
        context.ShouldContain("SaveRootsOfChangedChildren();\n        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);");
        context.ShouldContain("foreignKey.PrincipalToDependent is not null");
        context.ShouldContain("root.State = EntityState.Modified;");
        context.ShouldContain("but its mapping has no column besides its key and its concurrency token");

        agents.ShouldContain("Concurrent commands fall in three cases, as `add-slice` details: one that creates an aggregate under a unique key relies on its unique index, whose violation the pipeline answers with 409; one that changes a stored aggregate, its root or only a child, relies on the concurrency token `RowVersion` on `xmin` that `hardslice-aggregate` maps, and a change saved by another request since the load is answered with 409 too, for the caller or the next cycle to retry; a merge that must never fail takes a transaction lock.");
        addSlice.ShouldNotContain("the index and the 409 cover the others");
        addSlice.ShouldContain("keep it for a merge that must never fail, as the next item says.");
        addSlice.ShouldContain("three cases, each with its own protection. A creation under a unique key relies on the unique index and its 409");
        addSlice.ShouldContain("A change of a stored aggregate relies on its concurrency token, the shadow property `RowVersion` on `xmin` that `dotnet new hardslice-aggregate` maps");
        addSlice.ShouldContain("A merge that must never fail, such as a collection that enriches what a concurrent run stored and would lose an observation on a 409, takes the transaction lock");
        addSlice.ShouldContain("[Concurrent changes](../add-aggregate/SKILL.md#concurrent-changes)");
        addAggregate.ShouldContain("## Concurrent changes\n");
        addAggregate.ShouldContain("Keep the line `builder.Property<uint>(\"RowVersion\").IsRowVersion();`");
        addAggregate.ShouldContain("Its column `xmin` is the concurrency token, which Npgsql never creates");
        addAggregate.ShouldContain("`TransactionBehavior` turns the `DbUpdateConcurrencyException` into a `ConflictException`, answered with 409");
        addAggregate.ShouldContain("The token of the root covers its children held in its collection.");
        addAggregate.ShouldContain("The token never covers a creation");
        addAggregate.ShouldContain("- Remove the concurrency token `RowVersion` from a mapping");
    }

    // PB-093: hardslice-aggregate generates the test of the model that holds its concurrency token, which passes as generated, the
    // sample has the same test for Booking, and add-aggregate says how an aggregate mapped before its token gets the token, its
    // migration and that test. The pack copies add-aggregate into .agents/skills/ as is, which the test of the pack checks.
    [Fact]
    public void Aggregates_get_the_test_of_their_concurrency_token_and_the_agent_kit_says_how_a_mapped_aggregate_gets_it()
    {
        var repositoryRoot = FindRepositoryRoot();
        var template = TemplateRoot(repositoryRoot);
        var generated = File.ReadAllText(Path.Combine(AggregateTemplateRoot(repositoryRoot), "tests", "MyApp.IntegrationTests", "Features", "ModuleName",
            "AggregateNameConfigurationTests.cs"));
        var sample = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "Features", "Bookings", "BookingConfigurationTests.cs"));
        var addAggregate = SkillText(Path.Combine(template, ".claude", "skills", "add-aggregate"));
        string[] assertions =
        [
            "        version.IsShadowProperty().ShouldBeTrue(\n",
            "        version.ClrType.ShouldBe(typeof(uint));\n",
            "        version.IsConcurrencyToken.ShouldBeTrue();\n",
            "        version.ValueGenerated.ShouldBe(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate);\n",
            "        version.GetColumnName().ShouldBe(\"xmin\");\n",
        ];

        generated.ShouldContain("namespace MyApp.IntegrationTests.Features.ModuleName;");
        generated.ShouldContain("public sealed class AggregateNameConfigurationTests(PostgresDatabase database)");
        generated.ShouldContain("    public async Task Maps_the_RowVersion_of_AggregateName_on_xmin_as_its_concurrency_token()");
        generated.ShouldContain("db.Model.FindEntityType(typeof(AggregateName))?.FindProperty(\"RowVersion\");");
        generated.ShouldNotContain("TODO(hardslice):");
        sample.ShouldContain("    public async Task Maps_the_RowVersion_of_Booking_on_xmin_as_its_concurrency_token()");
        sample.ShouldContain("db.Model.FindEntityType(typeof(Booking))?.FindProperty(\"RowVersion\");");
        foreach (var assertion in assertions)
        {
            generated.ShouldContain(assertion);
            sample.ShouldContain(assertion);
            // The method of the skill sits in an item of a list, without its class: two spaces of the item instead of four.
            addAggregate.ShouldContain("\n" + assertion[2..]);
        }

        addAggregate.ShouldContain("and the integration test of its concurrency token in `tests/MyApp.IntegrationTests/Features/<Module>/<Aggregate>ConfigurationTests.cs`");
        addAggregate.ShouldContain("and `<Aggregate>ConfigurationTests` fails without it.");
        addAggregate.ShouldContain("- An aggregate mapped before its token, by hand or by an earlier template, gets the line `builder.Property<uint>(\"RowVersion\").IsRowVersion();` in its mapping, then a migration of its own");
        addAggregate.ShouldContain("write above it the comment `// xmin is a system column of every PostgreSQL table: Npgsql generates no SQL for it, and this migration only records the concurrency token of <Aggregate>Configuration in the model.`, and add no SQL.");
        addAggregate.ShouldContain("Then add the test that the template generates for a new aggregate");
        addAggregate.ShouldContain("  public async Task Maps_the_RowVersion_of_<Aggregate>_on_xmin_as_its_concurrency_token()");
        addAggregate.ShouldContain("The integration test of the 409 comes with the first command that changes the aggregate, as `add-slice` says");
    }

    // PB-158, Brenier 16 and 53: EF Core maps a property without setter only once the mapping names it, and a migration without its
    // column passed every test. The generated test of the mapping fails on a public property that the model does not hold, unless the
    // test lists it in NotStored. The token takes a name that a domain does not use, RowVersion, whose shadow property tells a
    // property of the same name in the aggregate.
    [Fact]
    public void Aggregates_get_a_test_that_every_public_property_is_mapped_and_a_token_named_RowVersion()
    {
        var repositoryRoot = FindRepositoryRoot();
        var template = TemplateRoot(repositoryRoot);
        var generated = File.ReadAllText(Path.Combine(AggregateTemplateRoot(repositoryRoot), "tests", "MyApp.IntegrationTests", "Features", "ModuleName",
            "AggregateNameConfigurationTests.cs"));
        var sample = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "Features", "Bookings", "BookingConfigurationTests.cs"));
        var addAggregate = SkillText(Path.Combine(template, ".claude", "skills", "add-aggregate"));

        foreach (var (tests, name) in new[] { (generated, "AggregateName"), (sample, "Booking") })
        {
            tests.ShouldContain($"    private static readonly string[] NotStored = [nameof({name}.DomainEvents)];\n");
            tests.ShouldContain($"    public async Task Maps_every_public_property_of_{name}()\n");
            tests.ShouldContain($"        var unmapped = typeof({name}).GetProperties(BindingFlags.Public | BindingFlags.Instance)\n");
            tests.ShouldContain("            .Where(name => !mapped.Contains(name) && !NotStored.Contains(name));\n");
            tests.ShouldContain($"            \"{name} declares a property RowVersion, which takes the place of the concurrency token: rename it after its business meaning, such as Revision.\");\n");
            tests.ShouldNotContain("\"Version\"");
        }

        addAggregate.ShouldContain("`RowVersion` is the name of the token: a business version of the aggregate takes another name, such as `Revision`.");
        addAggregate.ShouldContain("and `<Aggregate>ConfigurationTests` fails on a property it does not map. A property that the table does not store, such as a value computed from the others, is ignored with `builder.Ignore` and listed in `NotStored` of that test.");
    }

    // PB-099: a name that a template replaces (an aggregate, an entity, an identifier, a module, a slice, an event, the application)
    // takes a phrase that never depends on its first letter. "an AggregateName" generated "an CollectionCycle" in Ghostline, and
    // "a" would fail the same way on a name that starts with a vowel. The article may sit at the end of a line of a comment.
    [Fact]
    public void Template_content_puts_no_article_a_or_an_before_a_name_that_the_template_replaces()
    {
        var content = Path.Combine(FindRepositoryRoot(), "src", "HardSlice.Templates", "content");
        var found = new List<string>();

        foreach (var templateRoot in Directory.EnumerateDirectories(content).Order(StringComparer.Ordinal))
        {
            var pattern = ArticleBeforeReplacedName(Path.Combine(templateRoot, ".template.config", "template.json"));
            foreach (var file in TextFilesOfTemplate(templateRoot))
            {
                var text = File.ReadAllText(file);
                foreach (Match match in pattern.Matches(text))
                {
                    var line = text[..match.Index].Count(character => character == '\n') + 1;
                    found.Add($"{Path.GetRelativePath(content, file).Replace('\\', '/')}:{line}: {Regex.Replace(match.Value, "\\s+", " ")}");
                }
            }
        }

        found.ShouldBeEmpty(
            "Write a phrase that does not depend on the first letter of the name, such as \"the aggregate AggregateName\" or "
            + "\"an identifier AggregateNameId\":\n" + string.Join('\n', found));
    }

    // "a" or "an", then the spaces, line breaks and comment markers that may follow it, then a name that template.json replaces, its
    // derived names (AggregateNameId, ResultDtoName...) included.
    private static Regex ArticleBeforeReplacedName(string templateJson)
    {
        using var template = JsonDocument.Parse(File.ReadAllText(templateJson));
        var names = new List<string>();
        if (template.RootElement.TryGetProperty("sourceName", out var sourceName))
            names.Add(sourceName.GetString()!);
        if (template.RootElement.TryGetProperty("symbols", out var symbols))
        {
            foreach (var symbol in symbols.EnumerateObject())
            {
                foreach (var property in new[] { "replaces", "fileRename" })
                {
                    if (symbol.Value.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String)
                        names.Add(value.GetString()!);
                }
            }
        }

        var identifiers = names.Where(name => Regex.IsMatch(name, "^[A-Za-z][A-Za-z0-9-]*$")).Distinct()
            .OrderByDescending(name => name.Length).Select(Regex.Escape).ToList();
        identifiers.ShouldNotBeEmpty($"{templateJson} replaces no name.");

        return new Regex($"\\b[Aa]n?(?:\\s|//+|\\*|#)+[`'\"]?(?:{string.Join('|', identifiers)})", RegexOptions.CultureInvariant);
    }

    // The files that the template generates: everything but its configuration, the build output and the binary files.
    private static IEnumerable<string> TextFilesOfTemplate(string templateRoot) =>
        Directory.EnumerateFiles(templateRoot, "*", SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(templateRoot, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Any(segment => segment is ".template.config" or "bin" or "obj"))
            .Where(file => !File.ReadAllBytes(file).Contains((byte)0))
            .Order(StringComparer.Ordinal);

    // PB-081: --require <policy> protects the endpoint of a command or a query: it chains .RequireAuthorization("<policy>"), the tests
    // send the client of the policy that AppFactory holds, except a test of the 401 that sends none. Without the option, the tests keep
    // app.CreateClient(), and a command refuses it with --endpoint none or --every, which have no endpoint.
    [Theory]
    [InlineData("hardslice-command", 7, 2)]
    [InlineData("hardslice-query", 11, 6)]
    public void Slice_item_templates_protect_their_endpoint_with_the_policy_of_require(string templateName, int endpoints, int unauthorizedTests)
    {
        var repository = FindRepositoryRoot();
        var root = templateName == "hardslice-command" ? CommandTemplateRoot(repository) : QueryTemplateRoot(repository);
        var name = templateName == "hardslice-command" ? "CommandName" : "QueryName";
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");

        symbols.GetProperty("Require").GetProperty("datatype").GetString().ShouldBe("text");
        symbols.GetProperty("Require").TryGetProperty("defaultValue", out _).ShouldBeFalse();
        host.RootElement.GetProperty("symbolInfo").GetProperty("Require").GetProperty("longName").GetString().ShouldBe("require");
        symbols.GetProperty("RequireOrUnbound").GetProperty("replaces").GetString().ShouldBe("AuthorizationPolicyName");
        symbols.GetProperty("RequireOrUnbound").GetProperty("fileRename").GetString().ShouldBe("AuthorizationPolicyName");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("RequireIsValid");
        foreach (var (given, value, matches) in new[] { ("RequireIsGiven", "", false), ("RequireIsGiven", "AdminKey", true) })
            Matches(symbols, given, value).ShouldBe(matches);

        // The client of the tests: the policy's own with --require, awaited (PB-153), the anonymous one without, at the same call sites.
        var client = symbols.GetProperty("TestClient");
        client.GetProperty("replaces").GetString().ShouldBe("app.CreateClient().");
        client.GetProperty("parameters").GetProperty("source").GetString().ShouldBe("ClientPolicy");
        Client(symbols, "AdminKey", "").ShouldBe("(await app.CreateAuthorizedClientAsync(\"AdminKey\")).");
        Client(symbols, "", "").ShouldBe("app.CreateClient().");

        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseInvalidPolicy").GetProperty("condition").GetString().ShouldBe("(!RequireIsValid)");
        var instruction = postActions.Single(action => action.GetProperty("id").GetString() == "requirePolicy");
        instruction.GetProperty("condition").GetString().ShouldBe("(Accepted && RequireIsGiven)");
        instruction.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!.ShouldContain(
            "Its integration tests send their requests through await app.CreateAuthorizedClientAsync(AuthorizationPolicyArgument), which fails until AuthorizedClients, in tests/MyApp.IntegrationTests/AppFactory.cs, holds the client of that policy");
        // The query prints what --can asks after it (PB-157).
        Array.IndexOf(postActions, instruction).ShouldBe(postActions.Length - (templateName == "hardslice-query" ? 2 : 1));

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", name, $"{name}.cs"));
        Regex.Matches(slice, "\n            \\.RequireAuthorization\\(AuthorizationPolicyArgument\\);\n").Count.ShouldBe(endpoints);
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", name, $"{name}Tests.cs"));
        Regex.Matches(tests, "public async Task Rejects_a_request_without_authentication_before_its_handler\\(\\)").Count.ShouldBe(unauthorizedTests);
        Regex.Matches(tests, "var anonymous = app\\.CreateClient\\(\\);").Count.ShouldBe(unauthorizedTests);
        tests.ShouldContain("response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);");
        // The client of --require comes from TestClient alone: only the test of --can asks for the client of its own policy (PB-157).
        Regex.Matches(tests, @"CreateAuthorizedClientAsync\((?!CanPolicyArgument\))").Count.ShouldBe(0);

        if (templateName != "hardslice-command")
            return;
        symbols.GetProperty("RequireWithoutEndpoint").GetProperty("value").GetString().ShouldBe("(RequireIsGiven && EndpointIsNone)");
        symbols.GetProperty("EndpointIsNone").GetProperty("value").GetString().ShouldBe("(Endpoint == \"none\" || ScheduleIsGiven)");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("!RequireWithoutEndpoint");
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseRequireWithoutEndpoint").GetProperty("condition").GetString()
            .ShouldBe("(RequireWithoutEndpoint)");
    }

    // PB-153: hardslice-module --require holds the policy of the group in <Module>Module.Policy.cs, which the slice templates find
    // in HardSliceSliceFiles: without --require of their own, the tests of a slice of that module send the client of the constant of
    // the module, and test its 401. The policy of --require comes first, and a module without that file keeps app.CreateClient().
    [Theory]
    [InlineData("hardslice-command", 2)]
    [InlineData("hardslice-query", 6)]
    public void Slice_item_templates_send_the_client_of_the_policy_of_the_group_of_their_module(string templateName, int unauthorizedTests)
    {
        var repository = FindRepositoryRoot();
        var root = templateName == "hardslice-command" ? CommandTemplateRoot(repository) : QueryTemplateRoot(repository);
        var name = templateName == "hardslice-command" ? "CommandName" : "QueryName";
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");
        const string Rooms = "/s/src/App/Features/Rooms/RoomsModule.cs;/s/src/App/Features/Rooms/Book/Book.cs";
        const string Policy = ";/s/src/App/Features/Rooms/RoomsModule.Policy.cs";

        symbols.GetProperty("SliceFiles").GetProperty("binding").GetString().ShouldBe("msbuild:HardSliceSliceFiles");
        Client(symbols, "", Rooms + Policy).ShouldBe("(await app.CreateAuthorizedClientAsync(RoomsModule.Policy)).");
        Client(symbols, "", @"C:\s\src\App\Features\Rooms\RoomsModule.Policy.cs;C:\s\src\App\Features\Rooms\RoomsModule.cs")
            .ShouldBe("(await app.CreateAuthorizedClientAsync(RoomsModule.Policy)).");
        Client(symbols, "AdminKey", Rooms + Policy).ShouldBe("(await app.CreateAuthorizedClientAsync(\"AdminKey\")).");
        Client(symbols, "", Rooms).ShouldBe("app.CreateClient().");
        Client(symbols, "", Rooms + ";/s/src/App/Features/Bookings/BookingsModule.Policy.cs").ShouldBe("app.CreateClient().");
        Client(symbols, "", Rooms + ";/s/src/App/Features/Rooms/Book/RoomsModule.Policy.cs").ShouldBe("app.CreateClient().");
        Client(symbols, "", "").ShouldBe("app.CreateClient().");
        var inputs = new Dictionary<string, string> { ["Module"] = "Rooms", ["SliceFiles"] = Rooms + Policy };
        Evaluated(symbols, "ModuleHasPolicy", inputs).ShouldBe("true");
        symbols.GetProperty("SendsPolicyClient").GetProperty("value").GetString()!.ShouldContain("(RequireIsGiven || ModuleHasPolicy)");

        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        var instruction = postActions.Single(action => action.GetProperty("id").GetString() == "modulePolicy");
        instruction.GetProperty("condition").GetString().ShouldBe("(Accepted && SendsPolicyClient && ModuleHasPolicy)");
        instruction.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!.ShouldContain(
            "The integration tests of the slice send their requests through await app.CreateAuthorizedClientAsync(ModuleNameModule.Policy), which fails until AuthorizedClients");

        // The test of the 401 of either policy, and the marker of the test of a 403, which the template cannot know.
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", name, $"{name}Tests.cs"));
        Regex.Matches(tests, "#if \\(SendsPolicyClient\\)\n\n#if \\(RequireIsGiven\\)\n").Count.ShouldBe(unauthorizedTests);
        tests.ShouldNotContain("#if (RequireIsGiven)\n\n");
        Regex.Matches(tests, "\n    // The policy of the group of the module, ModuleNameModule.Policy, refuses a request without authentication").Count.ShouldBe(unauthorizedTests);
        Regex.Matches(tests, "\n    // TODO\\(hardslice\\): when the policy admits some authenticated clients and refuses others, such as members by their role, "
            + "test the 403 of a client that it refuses; otherwise remove this marker\\.\n#endif\n").Count.ShouldBe(unauthorizedTests);
    }

    // PB-153: --require takes a constant of the application, PascalCase names joined by dots, written as is with the using of Shared/Http,
    // or a name, written as a string, in the endpoint, the tests and the contract of a module.
    [Theory]
    [InlineData("Policies.Admin", "Policies.Admin", true)]
    [InlineData("MyApp.Shared.Http.Policies.Admin", "MyApp.Shared.Http.Policies.Admin", true)]
    [InlineData("Admin.Key", "Admin.Key", true)]
    [InlineData("Admin_Key2", "\"Admin_Key2\"", false)]
    [InlineData("AdminKey", "\"AdminKey\"", false)]
    [InlineData("admin.key", "\"admin.key\"", false)]
    [InlineData("Policies.admin", "\"Policies.admin\"", false)]
    [InlineData("scope:write", "\"scope:write\"", false)]
    [InlineData("Admin-Key.Read", "\"Admin-Key.Read\"", false)]
    [InlineData("", "", false)]
    public void Item_templates_write_a_policy_given_by_its_constant_as_is(string policy, string argument, bool constant)
    {
        var repository = FindRepositoryRoot();
        foreach (var root in new[] { CommandTemplateRoot(repository), QueryTemplateRoot(repository), ModuleTemplateRoot(repository) })
        {
            using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
            var symbols = template.RootElement.GetProperty("symbols");

            Evaluated(symbols, "RequireArgument", new Dictionary<string, string> { ["Require"] = policy }).ShouldBe(argument);
            Matches(symbols, "RequireIsConstant", policy).ShouldBe(constant);
            Matches(symbols, "RequireIsValid", policy).ShouldBeTrue();
            symbols.GetProperty("RequireArgument").GetProperty("replaces").GetString().ShouldBe("AuthorizationPolicyArgument");
        }

        // The query reads the constant of --can too, and its tests of --result file the header names of Shared/Http (PB-157).
        foreach (var (file, condition) in new[]
        {
            (Path.Combine(CommandTemplateRoot(repository), "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"), "RequireIsConstant"),
            (Path.Combine(CommandTemplateRoot(repository), "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"), "RequireIsConstant"),
            (Path.Combine(QueryTemplateRoot(repository), "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"), "RequireIsConstant || CanIsConstant"),
            (Path.Combine(QueryTemplateRoot(repository), "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "QueryName", "QueryNameTests.cs"),
                "RequireIsConstant || CanIsConstant || ResultIsFile"),
            (Path.Combine(ModuleTemplateRoot(repository), "src", "MyApp", "Features", "ModuleName", "ModuleNameModule.Policy.cs"), "RequireIsConstant"),
        })
            File.ReadAllText(file).ShouldContain($"#if ({condition})\nusing MyApp.Shared.Http;\n");
    }

    // PB-153: hardslice-module --require <policy> chains the policy on the group of the module, and holds it in the constant Policy
    // of <Module>Module.Policy.cs, the file that the slice templates find. Without --require, the contract is the one of before, alone.
    [Fact]
    public void Module_item_template_requires_the_policy_of_require_on_its_group()
    {
        var repository = FindRepositoryRoot();
        var root = ModuleTemplateRoot(repository);
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");

        symbols.GetProperty("Require").GetProperty("datatype").GetString().ShouldBe("text");
        symbols.GetProperty("Require").TryGetProperty("defaultValue", out _).ShouldBeFalse();
        host.RootElement.GetProperty("symbolInfo").GetProperty("Require").GetProperty("longName").GetString().ShouldBe("require");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("RequireIsValid");
        foreach (var (name, valid) in new[] { ("Admin", true), ("Policies.Admin", true), ("", true), ("probe admin", false), ("admin\"key", false) })
            Matches(symbols, "RequireIsValid", name).ShouldBe(valid);
        var policyFile = config.GetProperty("sources")[0].GetProperty("modifiers").EnumerateArray()
            .Single(modifier => modifier.GetProperty("condition").GetString() == "(!RequireIsGiven)");
        policyFile.GetProperty("exclude").EnumerateArray().Select(path => path.GetString()).ShouldBe(["src/MyApp/Features/ModuleName/ModuleNameModule.Policy.cs"]);

        var contract = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "ModuleNameModule.cs"));
        contract.ShouldContain("#if (IsPartial)\npublic static partial class ModuleNameModule\n#else\npublic static class ModuleNameModule\n#endif\n");
        symbols.GetProperty("IsPartial").GetProperty("value").GetString().ShouldBe("(RequireIsGiven || EnvironmentIsGiven)");
        contract.ShouldContain("        var group = endpoints.MapGroup(Route).RequireAuthorization(Policy);\n");
        contract.ShouldContain("#else\n    // Each slice maps its endpoint on the group of the module: <Slice>Endpoint.Map(group).\n"
            + "    public static IEndpointRouteBuilder MapModuleNameModule(this IEndpointRouteBuilder endpoints)\n    {\n"
            + "        var group = endpoints.MapGroup(Route);\n        return endpoints;\n    }\n#endif\n}\n");
        var policy = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "ModuleNameModule.Policy.cs"));
        policy.ShouldContain("public static partial class ModuleNameModule\n");
        policy.ShouldContain("    public const string Policy = AuthorizationPolicyArgument;\n");

        // The file that the slice templates find is the one that the module template creates.
        using var command = JsonDocument.Parse(File.ReadAllText(Path.Combine(CommandTemplateRoot(repository), ".template.config", "template.json")));
        Evaluated(command.RootElement.GetProperty("symbols"), "ModulePolicy",
            new Dictionary<string, string> { ["Module"] = "ModuleName", ["SliceFiles"] = "/s/src/MyApp/Features/ModuleName/ModuleNameModule.Policy.cs" })
            .ShouldBe("ModuleNameModule.Policy");

        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseInvalidPolicy").GetProperty("condition").GetString().ShouldBe("(!RequireIsValid)");
        var instruction = postActions.Single(action => action.GetProperty("id").GetString() == "requirePolicy");
        instruction.GetProperty("condition").GetString().ShouldBe("(Accepted && RequireIsGiven)");
        instruction.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!.ShouldContain(
            "The integration tests of the slices that dotnet new hardslice-command and hardslice-query generate in the module send their requests through await app.CreateAuthorizedClientAsync(ModuleNameModule.Policy)");
    }

    // PB-162: hardslice-module --environment <name> maps the group of the module in that environment alone, out of the OpenAPI
    // document, and holds the name in the constant Environment of <Module>Module.Environment.cs, the file that the slice templates
    // find: their integration tests then run in that environment with AppFactory.InEnvironment. Brenier 55.
    [Fact]
    public void Module_item_template_maps_its_group_in_the_environment_of_environment_alone_where_its_slices_are_tested()
    {
        var repository = FindRepositoryRoot();
        var root = ModuleTemplateRoot(repository);
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");

        symbols.GetProperty("Environment").GetProperty("datatype").GetString().ShouldBe("text");
        host.RootElement.GetProperty("symbolInfo").GetProperty("Environment").GetProperty("longName").GetString().ShouldBe("environment");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("EnvironmentIsValid");
        foreach (var (name, valid) in new[] { ("Development", true), ("Staging2", true), ("", true), ("dev env", false), ("2Dev", false), ("Dev\"x", false) })
            Matches(symbols, "EnvironmentIsValid", name).ShouldBe(valid);
        symbols.GetProperty("EnvironmentOrUnbound").GetProperty("replaces").GetString().ShouldBe("ModuleEnvironmentName");
        config.GetProperty("sources")[0].GetProperty("modifiers").EnumerateArray()
            .Single(modifier => modifier.GetProperty("condition").GetString() == "(!EnvironmentIsGiven)")
            .GetProperty("exclude").EnumerateArray().Select(path => path.GetString()).ShouldBe(["src/MyApp/Features/ModuleName/ModuleNameModule.Environment.cs"]);

        var contract = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "ModuleNameModule.cs"));
        contract.ShouldContain("        if (!endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().IsEnvironment(Environment))\n            return endpoints;\n");
        contract.ShouldContain("        var group = endpoints.MapGroup(Route).RequireAuthorization(Policy).ExcludeFromDescription();\n");
        contract.ShouldContain("        var group = endpoints.MapGroup(Route).ExcludeFromDescription();\n");
        var environment = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "ModuleNameModule.Environment.cs"));
        environment.ShouldContain("public static partial class ModuleNameModule\n");
        environment.ShouldContain("    public const string Environment = \"ModuleEnvironmentName\";\n");
        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseInvalidEnvironment").GetProperty("condition").GetString().ShouldBe("(!EnvironmentIsValid)");
        postActions.Single(action => action.GetProperty("id").GetString() == "mapInEnvironment").GetProperty("manualInstructions")[0].GetProperty("text").GetString()!
            .ShouldContain("new AppFactory(database).InEnvironment(ModuleNameModule.Environment)");

        // The slice templates replace each AppFactory of their tests with one in the environment of the module, by its full name.
        foreach (var slice in new[] { CommandTemplateRoot(repository), QueryTemplateRoot(repository) })
        {
            using var sliceTemplate = JsonDocument.Parse(File.ReadAllText(Path.Combine(slice, ".template.config", "template.json")));
            var sliceSymbols = sliceTemplate.RootElement.GetProperty("symbols");
            foreach (var (symbol, database) in new[] { ("AppFactoryOnDatabase", "database"), ("AppFactoryOnIsolated", "isolated") })
            {
                sliceSymbols.GetProperty(symbol).GetProperty("replaces").GetString().ShouldBe($"new AppFactory({database})");
                Evaluated(sliceSymbols, symbol, new Dictionary<string, string>
                {
                    ["AppName"] = "Acme.Rooms", ["Module"] = "Previews",
                    ["SliceFiles"] = "/s/src/Acme.Rooms/Features/Other/OtherModule.cs;/s/src/Acme.Rooms/Features/Previews/PreviewsModule.Environment.cs",
                }).ShouldBe($"new AppFactory({database}).InEnvironment(Acme.Rooms.Features.Previews.PreviewsModule.Environment)");
                Evaluated(sliceSymbols, symbol, new Dictionary<string, string>
                {
                    ["AppName"] = "Acme.Rooms", ["Module"] = "Previews",
                    ["SliceFiles"] = "/s/src/Acme.Rooms/Features/Other/OtherModule.Environment.cs;/s/src/Acme.Rooms/Features/Previews/PreviewsModule.cs",
                }).ShouldBe($"new AppFactory({database})");
            }
        }
    }

    // PB-153: an application that filled AuthorizedClients with entries of the synchronous dictionary keeps them through dotnet
    // hardslice upgrade, which merges AppFactory.cs: their lines meet the changed lines of the declaration in a conflict, which the
    // upgrade lists. An AppFactory without entry takes the new declaration without conflict.
    [Fact]
    public async Task Upgrade_signals_the_synchronous_entries_of_AuthorizedClients_by_a_conflict()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        const string Synchronous = "    internal static readonly Dictionary<string, Action<HttpClient>> AuthorizedClients = new(StringComparer.OrdinalIgnoreCase)\n    {\n    };";
        const string Asynchronous = "    internal static readonly Dictionary<string, Func<WebApplicationFactory<Program>, Task<HttpClient>>> AuthorizedClients =\n"
            + "        new(StringComparer.OrdinalIgnoreCase)\n        {\n        };";
        const string Entry = "        [AdminKey.Policy] = client => client.DefaultRequestHeaders.Add(AdminKey.Header, AdminApiKey),";
        var template = File.ReadAllText(Path.Combine(TemplateRoot(FindRepositoryRoot()), "tests", "MyApp.IntegrationTests", "AppFactory.cs"));
        template.ShouldContain(Asynchronous);
        var @base = template.Replace(Asynchronous, Synchronous);
        var folder = Directory.CreateTempSubdirectory("hardslice-authorized-clients-");
        try
        {
            async Task<(int ExitCode, string Merged)> MergeAsync(string solution)
            {
                await File.WriteAllTextAsync(Path.Combine(folder.FullName, "solution.cs"), solution, cancellationToken);
                await File.WriteAllTextAsync(Path.Combine(folder.FullName, "base.cs"), @base, cancellationToken);
                await File.WriteAllTextAsync(Path.Combine(folder.FullName, "template.cs"), template, cancellationToken);
                var start = new System.Diagnostics.ProcessStartInfo("git") { WorkingDirectory = folder.FullName, RedirectStandardOutput = true, RedirectStandardError = true };
                foreach (var argument in new[] { "merge-file", "-p", "--diff3", "solution.cs", "base.cs", "template.cs" })
                    start.ArgumentList.Add(argument);
                using var process = System.Diagnostics.Process.Start(start)!;
                var merged = await process.StandardOutput.ReadToEndAsync(cancellationToken);
                await process.WaitForExitAsync(cancellationToken);
                return (process.ExitCode, merged);
            }

            var (exitCode, merged) = await MergeAsync(@base.Replace(Synchronous, Synchronous.Replace("    {\n", "    {\n" + Entry + "\n")));
            exitCode.ShouldBe(1);
            merged.ShouldContain("<<<<<<< solution.cs\n" + Synchronous.Split('\n')[0]);
            merged.ShouldContain(Entry);

            (exitCode, merged) = await MergeAsync(@base);
            exitCode.ShouldBe(0);
            merged.ShouldBe(template);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    // The client that the tests of a slice of the module Rooms send, from the symbols of its template, for <require> given to --require
    // and the files <sliceFiles> that HardSliceSliceFiles lists.
    private static string Client(JsonElement symbols, string require, string sliceFiles) =>
        Evaluated(symbols, "TestClient", new Dictionary<string, string> { ["Require"] = require, ["Module"] = "Rooms", ["SliceFiles"] = sliceFiles });

    // PB-081: the policy is written in a string of the endpoint and in the printed lines: a name the code could not hold is refused.
    [Theory]
    [InlineData("AdminKey", true)]
    [InlineData("admin-key", true)]
    [InlineData("Admin.Key", true)]
    [InlineData("scope:write", true)]
    [InlineData("Admin_Key2", true)]
    [InlineData("", true)]
    [InlineData("admin key", false)]
    [InlineData("admin\"key", false)]
    [InlineData("admin\\key", false)]
    [InlineData("2fa", false)]
    [InlineData("-admin", false)]
    [InlineData("{admin}", false)]
    public void Slice_item_templates_accept_a_policy_name_that_a_string_of_the_endpoint_can_hold(string policy, bool accepted)
    {
        var repository = FindRepositoryRoot();
        foreach (var root in new[] { CommandTemplateRoot(repository), QueryTemplateRoot(repository) })
        {
            using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));

            Matches(template.RootElement.GetProperty("symbols"), "RequireIsValid", policy).ShouldBe(accepted);
        }
    }

    // PB-081: AppFactory, which the application owns, holds the client of each authorization policy, filled once, and names where to
    // add a missing one. PB-153: the client of an entry is created asynchronously, so that it can open a session, and AuthorizedBy
    // keeps the shape of an entry that only changes a client, such as by a header.
    [Fact]
    public void AppFactory_holds_the_client_of_each_authorization_policy()
    {
        var appFactory = File.ReadAllText(Path.Combine(TemplateRoot(FindRepositoryRoot()), "tests", "MyApp.IntegrationTests", "AppFactory.cs"));

        appFactory.ShouldContain("internal static readonly Dictionary<string, Func<WebApplicationFactory<Program>, Task<HttpClient>>> AuthorizedClients =\n"
            + "        new(StringComparer.OrdinalIgnoreCase)\n        {\n        };");
        appFactory.ShouldContain("internal static Func<WebApplicationFactory<Program>, Task<HttpClient>> AuthorizedBy(Action<HttpClient> authorize) =>");
        appFactory.ShouldContain("[AdminKey.Policy] = AuthorizedBy(client => client.DefaultRequestHeaders.Add(AdminKey.Header, AdminApiKey))");
        appFactory.ShouldContain("One that opens a\n    // session, as in [Policies.Admin] = async app => { ... }");
        // An extension of WebApplicationFactory<Program>: an instance derived with WithWebHostBuilder, as Ghostline's tests use, has it too.
        appFactory.ShouldContain("public static Task<HttpClient> CreateAuthorizedClientAsync(this WebApplicationFactory<Program> app, string policy)");
        appFactory.ShouldNotContain("CreateAuthorizedClient(");
        appFactory.ShouldContain("$\"AppFactory has no client for the authorization policy '{policy}'. Add one to AuthorizedClients, in AppFactory.cs of the \"");
        appFactory.ShouldNotContain("#if");
    }

    // PB-108: AppFactory holds the first command of a type after its handler and before its commit, from a behavior registered
    // inside TransactionBehavior, and add-slice names it for the test of the 409 of a token conflict, with the second command that
    // must change the aggregate. The foundation tests the helper in both variants.
    [Fact]
    public void AppFactory_holds_a_command_before_its_commit_for_the_test_of_its_409()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var appFactory = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "AppFactory.cs"));
        var addSlice = SkillText(Path.Combine(template, ".claude", "skills", "add-slice"));
        var tests = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "HoldBeforeCommitTests.cs"));

        appFactory.ShouldContain("public CommitHold HoldBeforeCommit<TCommand>() where TCommand : notnull");
        appFactory.ShouldContain("public async Task WaitUntilHeldAsync(CancellationToken cancellationToken = default)");
        appFactory.ShouldContain("public void Release() => _released.TrySetResult();");
        // Inside the transaction, registered after the behaviors of the application at that stage, so the innermost one (PB-162).
        appFactory.ShouldContain("services.AddPipelineBehavior(typeof(HoldBeforeCommitBehavior<,>), PipelineStage.InTransaction);");
        appFactory.ShouldContain("_instance.CommitHolds.ReleaseAll();");
        appFactory.ShouldNotContain("#if");
        addSlice.ShouldContain("`using var hold = app.HoldBeforeCommit<<Slice>Command>();` on its `AppFactory`");
        addSlice.ShouldContain("An aggregate that a command leaves unchanged writes nothing and meets no token: the second command must change it");
        tests.ShouldNotContain("#if");
        tests.ShouldContain("public async Task Commits_a_second_change_of_the_same_row_and_answers_a_conflict_to_the_held_one_released_after_it()");
        tests.ShouldContain("public async Task Never_holds_a_command_of_another_type()");
    }

    // PB-168 (Brenier 73): the wait of a transaction lock takes the number of connections to wait for, 1 by default and after the
    // token, so that the calls written before compile, and its timeout says the number expected, the last one seen and the most seen.
    [Fact]
    public void AppFactory_waits_for_as_many_connections_on_a_lock_as_the_test_asks()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var appFactory = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "AppFactory.cs"));
        var tests = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "HoldBeforeCommitTests.cs"));

        appFactory.ShouldContain("long key, CancellationToken cancellationToken = default, int waiting = 1) =>");
        appFactory.ShouldContain("int lockClass, CancellationToken cancellationToken = default, int waiting = 1) =>");
        appFactory.ShouldContain("ArgumentOutOfRangeException.ThrowIfNegativeOrZero(waiting);");
        appFactory.ShouldContain("expected at least {waiting} connection(s) waiting for {lockTaken}");
        appFactory.ShouldContain("last saw {seen} and at most {most}.");
        tests.ShouldContain("public async Task Waits_until_as_many_connections_as_asked_wait_for_the_advisory_lock()");
        tests.ShouldContain("public async Task Refuses_to_wait_for_no_connection(int waiting)");
    }

    // PB-149: a factory on the shared database that changes nothing of the application borrows a host that PostgresDatabase lends,
    // one factory at a time, and gives it back when it is disposed. A factory that changes its host, on an isolated database or
    // used after an instance derived from it, starts its own. The holds and the outbox messages are those of the instance that
    // the host serves, or of the client that sends the request. No host watches its configuration files. AppFactory and add-module
    // say that what production makes slow for its security is set lower under test, never in the code of the application.
    [Fact]
    public void AppFactory_lends_a_host_to_the_factories_that_change_nothing_of_it_and_lowers_under_test_what_production_makes_slow()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var integrationTests = Path.Combine(template, "tests", "MyApp.IntegrationTests");
        var appFactory = File.ReadAllText(Path.Combine(integrationTests, "AppFactory.cs"));
        var database = File.ReadAllText(Path.Combine(integrationTests, "PostgresDatabase.cs"));
        var tests = File.ReadAllText(Path.Combine(integrationTests, "AppFactoryTests.cs"));
        var addModule = SkillText(Path.Combine(template, ".claude", "skills", "add-module"));

        appFactory.ShouldContain("public AppFactory(PostgresDatabase database)\n        : this(database, database.Hosts)");
        appFactory.ShouldContain("if (_hosts is null || _borrowedHost is not null || Factories.Count > 0 || _keptHostedServices.Count > 0 || _keptRateLimits\n"
            + "            || _environment != TestEnvironment)\n"
            + "            return StartHost(builder);");
        appFactory.ShouldContain("_hosts!.GiveBack(_borrowedHost);");
        // A lent host lives for the whole run: its configuration files would each hold an inotify instance of the user.
        appFactory.ShouldContain("static AppFactory() => Environment.SetEnvironmentVariable(\"DOTNET_hostBuilder__reloadConfigOnChange\", \"false\");");
        appFactory.ShouldContain("client.DefaultRequestHeaders.Add(InstanceHeader, _instance.Id.ToString());");
        appFactory.ShouldContain("if (served.Instance?.CommitHolds.Take(typeof(TCommand)) is { } hold)");
        appFactory.ShouldContain("var ids = app.Services.GetRequiredService<ServedInstance>().Instance?.OutboxMessages.Ids ?? [];");
        appFactory.ShouldContain("// What the application makes slow on purpose in production, for its security, such as the hash of a password or the derivation of a\n"
            + "// key, is set lower in the environment IntegrationTests");
        appFactory.ShouldNotContain("#if");
        database.ShouldContain("internal AppFactoryHosts Hosts { get; } = new();");
        database.ShouldContain("await Hosts.DisposeAsync();\n        await _container.DisposeAsync();");
        tests.ShouldNotContain("#if");
        tests.ShouldContain("public async Task Lends_a_host_to_one_factory_at_a_time_and_lends_it_again_once_the_factory_is_disposed()");
        tests.ShouldContain("public async Task Starts_a_host_of_its_own_for_a_factory_that_changes_it_and_for_each_instance_derived_from_a_factory()");
        tests.ShouldContain("public async Task Publishes_and_holds_only_what_its_own_factory_wrote_or_asked_on_hosts_lent_in_turn()");
        tests.ShouldContain("public async Task Watches_no_configuration_file_of_its_hosts()");
        // AppFactoryTests and the tests of the outbox create the table of the probes at the same time, one creation at a time.
        tests.ShouldContain("await OutboxProbeTable.CreateAsync(database.ConnectionString, Token);");
        File.ReadAllText(Path.Combine(integrationTests, "Shared", "Messaging", "OutboxProbes.cs")).ShouldContain("await Creating.WaitAsync(cancellationToken);");
        addModule.ShouldContain("\n## Integration tests of a module\n");
        addModule.ShouldContain("`services.Configure<PasswordHasherOptions>(options => options.IterationCount = 1)`");
        addModule.ShouldContain("never in the code of the application nor in its settings, which production reads");
    }

    // PB-081: add-slice says how to protect an endpoint, where the scheme and the policy go, and how its tests authenticate.
    [Fact]
    public void Add_slice_says_how_to_protect_an_endpoint()
    {
        var addSlice = SkillText(Path.Combine(TemplateRoot(FindRepositoryRoot()), ".claude", "skills", "add-slice"));

        addSlice.ShouldContain("its endpoint protected by an authorization policy when only some callers may call it");
        addSlice.ShouldContain("see [Protected endpoints](#protected-endpoints)");
        var start = addSlice.IndexOf("\n## Protected endpoints\n", StringComparison.Ordinal);
        start.ShouldBeGreaterThan(0);
        var section = addSlice[start..addSlice.IndexOf("\n## Never\n", start, StringComparison.Ordinal)];
        section.ShouldContain("they live in `src/MyApp/Shared/Http/`, registered from `Program.cs` (HS017)");
        section.ShouldContain("on the group of the module, in `<Module>Module.cs`, when it covers every endpoint of the module, and on the endpoint, in its slice");
        section.ShouldContain("dotnet new hardslice-command --project src/MyApp/MyApp.csproj --module <Module> --name <Slice> --route <route> --require <policy>");
        section.ShouldContain("`--require` is refused with `--endpoint none`, `--every` and `--daily-at`");
        section.ShouldContain("an entry of `AuthorizedClients` named after the policy");
        // PB-092, then PB-153: the constant of the application, which --require now writes as is, so that a renamed policy keeps one
        // name. The pack copies add-slice into .agents/skills/ as is, which the test of the pack checks.
        section.ShouldContain("the constant of the policy, such as `--require AdminKey.Policy` for a constant of `Shared/Http`, or its full name, written as is");
        section.ShouldContain("Prefer the constant, so that the policy keeps one name");
        // PB-153: the asynchronous client of a session, the policy of the group of a module, and the marker of the test of a 403.
        section.ShouldContain("`[AdminKey.Policy] = AuthorizedBy(client => client.DefaultRequestHeaders.Add(AdminKey.Header, AdminApiKey))`");
        section.ShouldContain("A session: `[Policies.Admin] = async app => { ... }`");
        section.ShouldContain("A policy on the group comes from `dotnet new hardslice-module --require <policy>`");
        section.ShouldContain("test the 403 of a client that it refuses");
        section.ShouldNotContain("CreateAuthorizedClient(");
        section.ShouldContain("`docs/rules/HS015.md`");
        addSlice.ShouldNotContain("add-authorization");
    }

    // PB-056: a DTO named Guid, or after a type of the slice, would hide that type and break the build of the slice (CS0118, CS0102).
    [Theory]
    [InlineData("Rename", "Guid", false)]
    [InlineData("Rename", "Rename", false)]
    [InlineData("Rename", "RenameCommand", false)]
    [InlineData("Rename", "RenameHandler", false)]
    [InlineData("Rename", "RenameValidator", false)]
    [InlineData("Rename", "RenameEndpoint", false)]
    [InlineData("Rename", "RenameResult", true)]
    [InlineData("Rename", "ProductName", true)]
    public void Command_item_template_refuses_a_response_that_hides_a_type_of_the_slice(string name, string response, bool accepted)
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(CommandTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");

        var hidden = Matches(symbols, "ResponseIsReserved", response) || Matches(symbols, "ResponseIsSliceType", $"{name}|{response}");

        hidden.ShouldBe(!accepted);
        symbols.GetProperty("ResponseIsAccepted").GetProperty("value").GetString()!.ShouldContain("!ResponseIsReserved && !ResponseIsSliceType");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("ResponseIsAccepted");
    }

    // PB-065: --route takes the words and the route parameters of ASP.NET Core, relative to the group of the module, and / for the group
    // itself; the slice templates refuse the rest, as hardslice-module does for its group.
    [Theory]
    [InlineData("versions", true)]
    [InlineData("schedule/versions", true)]
    [InlineData("meeting-rooms", true)]
    [InlineData("", true)]
    [InlineData("{id:guid}/extensions", true)]
    [InlineData("{roomId:guid}/bookings/{day:datetime}", true)]
    [InlineData("items/{page:int:min(1)}", true)]
    [InlineData("items/{slug?}", true)]
    [InlineData("Versions", false)]
    [InlineData("versions/", false)]
    [InlineData("schedule//versions", false)]
    [InlineData("meeting rooms", false)]
    [InlineData("-versions", false)]
    [InlineData("{id", false)]
    [InlineData("{1id}", false)]
    [InlineData("{id:Guid}", false)]
    [InlineData("versions?date=today", false)]
    public void Slice_item_templates_accept_a_route_of_words_and_route_parameters(string route, bool accepted)
    {
        var repository = FindRepositoryRoot();
        foreach (var root in new[] { CommandTemplateRoot(repository), QueryTemplateRoot(repository) })
        {
            using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
            var symbols = template.RootElement.GetProperty("symbols");

            Matches(symbols, "RouteIsValid", route).ShouldBe(accepted);
            symbols.GetProperty("SliceRoute").GetProperty("parameters").GetProperty("source").GetString().ShouldBe("RouteOrDefault");
            symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("RouteIsValid && !RouteIsEmpty");
        }
    }

    // PB-065: a single result read by its id appends /{id:guid} to --route, which must not name id already: ASP.NET Core refuses a
    // route parameter twice when it maps the endpoint. PB-154: a DELETE appends it only to a route without parameter, and reads the
    // fields of a route that names them, id included.
    [Theory]
    [InlineData("{id}/history", true)]
    [InlineData("{Id:guid}", true)]
    [InlineData("{id?}", true)]
    [InlineData("{identifier}/history", false)]
    [InlineData("{roomId:guid}", false)]
    [InlineData("ids", false)]
    public void Query_item_template_refuses_a_route_that_names_the_id_it_appends(string route, bool named)
    {
        var repository = FindRepositoryRoot();
        using var command = JsonDocument.Parse(File.ReadAllText(Path.Combine(CommandTemplateRoot(repository), ".template.config", "template.json")));
        using var query = JsonDocument.Parse(File.ReadAllText(Path.Combine(QueryTemplateRoot(repository), ".template.config", "template.json")));

        Matches(command.RootElement.GetProperty("symbols"), "RouteNamesId", route).ShouldBe(named);
        Matches(query.RootElement.GetProperty("symbols"), "RouteNamesId", route).ShouldBe(named);
        command.RootElement.GetProperty("symbols").TryGetProperty("RouteHidesId", out _).ShouldBeFalse();
        command.RootElement.GetProperty("symbols").GetProperty("ReadsIdFromRoute").GetProperty("value").GetString().ShouldBe("(MethodIsDelete && !ParametersIsNone && !FieldsIsList)");
        query.RootElement.GetProperty("symbols").GetProperty("RouteHidesId").GetProperty("value").GetString().ShouldBe("((ReadsById || ResultIsFile) && RouteNamesId)");
    }

    // PB-065: a command answers POST by default, PUT, PATCH or DELETE, a query GET only, in any case; the endpoint and the test follow.
    [Fact]
    public void Slice_item_templates_map_and_call_the_method_of_their_use_case()
    {
        var repository = FindRepositoryRoot();
        using var command = JsonDocument.Parse(File.ReadAllText(Path.Combine(CommandTemplateRoot(repository), ".template.config", "template.json")));
        using var query = JsonDocument.Parse(File.ReadAllText(Path.Combine(QueryTemplateRoot(repository), ".template.config", "template.json")));
        var commandSymbols = command.RootElement.GetProperty("symbols");
        var querySymbols = query.RootElement.GetProperty("symbols");

        foreach (var symbols in new[] { commandSymbols, querySymbols })
        {
            symbols.GetProperty("Route").TryGetProperty("defaultValue", out _).ShouldBeFalse();
            symbols.GetProperty("HttpMethod").GetProperty("generator").GetString().ShouldBe("casing");
            symbols.GetProperty("HttpMethod").GetProperty("parameters").GetProperty("toLower").GetBoolean().ShouldBeFalse();
        }
        // POST by default, without defaultValue: --endpoint none refuses a --method that was passed (PB-067).
        commandSymbols.GetProperty("Method").TryGetProperty("defaultValue", out _).ShouldBeFalse();
        commandSymbols.GetProperty("DefaultMethod").GetProperty("parameters").GetProperty("value").GetString().ShouldBe("POST");
        commandSymbols.GetProperty("HttpMethod").GetProperty("parameters").GetProperty("source").GetString().ShouldBe("MethodOrDefault");
        commandSymbols.GetProperty("MethodIsAccepted").GetProperty("value").GetString().ShouldBe("(MethodIsPost || MethodIsPut || MethodIsPatch || MethodIsDelete)");
        commandSymbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("MethodIsAccepted");
        querySymbols.GetProperty("Method").GetProperty("defaultValue").GetString().ShouldBe("GET");
        querySymbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("MethodIsGet");
        foreach (var (symbol, replaced, values) in new[]
        {
            ("MapMethod", "MapPost", new[] { "MapPut", "MapPatch", "MapDelete", "MapPost" }),
            ("SendJson", "PostAsJsonAsync", new[] { "PutAsJsonAsync", "PatchAsJsonAsync", "PostAsJsonAsync" }),
            ("SendWithoutBody", "PostAsync", new[] { "PutAsync", "PatchAsync", "PostAsync" }),
        })
        {
            var generated = commandSymbols.GetProperty(symbol);
            generated.GetProperty("replaces").GetString().ShouldBe(replaced);
            generated.GetProperty("parameters").GetProperty("cases").EnumerateArray().Select(@case => @case.GetProperty("value").GetString()).ShouldBe(values);
        }

        var slice = File.ReadAllText(Path.Combine(CommandTemplateRoot(repository), "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"));
        slice.ShouldContain("group.MapPost(\"/command-id-route\", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>");
        var commandTests = File.ReadAllText(Path.Combine(CommandTemplateRoot(repository), "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        commandTests.ShouldContain("DeleteAsync($\"{Route}/{command.Id}\", TestContext.Current.CancellationToken)");
        commandTests.ShouldContain("DeleteAsync(Route, TestContext.Current.CancellationToken)");
        var querySlice = File.ReadAllText(Path.Combine(QueryTemplateRoot(repository), "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"));
        querySlice.ShouldContain("group.MapGet(\"/query-id-route\", ");
        querySlice.ShouldContain("group.MapGet(\"/query-route\", ");
    }

    // PB-065: the generated tests call the route of the slice under the constant Route of its module, the group of --route included,
    // and a route parameter left between braces is a marker to replace, except the filter of a query that its route names (PB-104)
    // and the field of a command that its route names (PB-154).
    [Theory]
    [InlineData("hardslice-command", "CommandName", "/command-route", "RouteHasParameters && !ReadsRouteFields")]
    [InlineData("hardslice-query", "QueryName", "/query-route", "RouteHasParameters && !HasRouteFilters")]
    public void Slice_item_templates_test_the_route_of_the_slice_under_the_group_of_its_module(string template, string name, string token, string markerCondition)
    {
        var root = Path.Combine(FindRepositoryRoot(), "src", "HardSlice.Templates", "content", template);
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", name, $"{name}Tests.cs"));
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = config.RootElement.GetProperty("symbols");

        tests.ShouldContain("using MyApp.Features.ModuleName;\n");
        tests.ShouldContain("#if (RouteIsGroup)\n    private const string Route = ModuleNameModule.Route;\n#else\n"
            + $"    private const string Route = ModuleNameModule.Route + \"{token}\";\n#endif\n");
        tests.ShouldContain($"#if ({markerCondition})\n    // TODO(hardslice): replace each route parameter between braces in Route with a value of the test");
        tests.ShouldNotContain("module-route");
        symbols.GetProperty("EndpointRoute").GetProperty("replaces").GetString().ShouldBe(token);
        symbols.TryGetProperty("ModuleRoute", out _).ShouldBeFalse();
    }

    // hardslice-query generates the two files of a query slice, at the paths of HS004 and HS018, and the tests of the validator of a
    // filtered query (PB-070), excluded from the other results, which have no validator.
    [Fact]
    public void Query_item_template_generates_a_slice_and_its_integration_tests_only()
    {
        var root = QueryTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;

        Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ShouldBe(QueryTemplateFiles.Order(StringComparer.Ordinal));
        config.GetProperty("shortName").GetString().ShouldBe("hardslice-query");
        config.GetProperty("tags").GetProperty("type").GetString().ShouldBe("item");
        config.GetProperty("sourceName").GetString().ShouldBe("QueryName");
        var symbols = config.GetProperty("symbols");
        var application = symbols.GetProperty("AppName");
        application.GetProperty("type").GetString().ShouldBe("bind");
        application.GetProperty("binding").GetString().ShouldBe("msbuild:RootNamespace");
        application.GetProperty("replaces").GetString().ShouldBe("MyApp");
        // --aggregate is required by every result but computed (PB-116) and computed-many (PB-122), which its refusals check.
        symbols.GetProperty("Aggregate").TryGetProperty("isRequired", out _).ShouldBeFalse();
        // Never list: dotnet new would read '--result list' as its own list command.
        symbols.GetProperty("Result").GetProperty("choices").EnumerateArray()
            .Select(choice => choice.GetProperty("choice").GetString())
            .ShouldBe(["single", "many", "filtered", "page", "summary", "computed", "computed-many", "file", "stream"]);
        symbols.GetProperty("Result").GetProperty("defaultValue").GetString().ShouldBe("single");
        var modifiers = config.GetProperty("sources")[0].GetProperty("modifiers");
        modifiers[1].GetProperty("condition").GetString().ShouldBe("(!ResultTakesFilters)");
        modifiers[1].GetProperty("exclude").EnumerateArray().Select(glob => glob.GetString()).ShouldBe(["tests/MyApp.Tests/**/*"]);
    }

    // PB-070: the DTO is named after the slice without its first word, the verb of the use case, for every result. A name of one word,
    // or whose first word is a single capital, is kept whole.
    [Theory]
    [InlineData("GetBooking", "BookingDto")]
    [InlineData("ListRoomBookings", "RoomBookingsDto")]
    [InlineData("GetScheduledTrips", "ScheduledTripsDto")]
    [InlineData("CountBookings", "BookingsDto")]
    [InlineData("Bookings", "BookingsDto")]
    [InlineData("URLStatus", "URLStatusDto")]
    public void Query_item_template_names_its_dto_without_the_verb_of_the_slice(string name, string dto)
    {
        var root = QueryTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var symbol = symbols.GetProperty("DerivedDto");

        symbol.GetProperty("parameters").GetProperty("source").GetString().ShouldBe("name");
        symbol.GetProperty("parameters").GetProperty("steps").EnumerateArray()
            .Aggregate(name, (value, step) => Regex.Replace(
                value, step.GetProperty("regex").GetString()!, step.GetProperty("replacement").GetString()!))
            .ShouldBe(dto);
        // --dto names it otherwise (PB-116).
        var resultDto = symbols.GetProperty("ResultDto");
        resultDto.GetProperty("generator").GetString().ShouldBe("coalesce");
        resultDto.GetProperty("parameters").GetProperty("sourceVariableName").GetString().ShouldBe("Dto");
        resultDto.GetProperty("parameters").GetProperty("fallbackVariableName").GetString().ShouldBe("DerivedDto");
        resultDto.GetProperty("replaces").GetString().ShouldBe("ResultDtoName");
        foreach (var file in QueryTemplateFiles.Where(file => file.EndsWith(".cs", StringComparison.Ordinal)))
            File.ReadAllText(Path.Combine(root, file)).ShouldNotContain("QueryNameDto");
    }

    // PB-070, PB-105: --parameters of hardslice-command and of --result filtered is a list of <Name>:<Type> separated by commas, each
    // a PascalCase name and one of the listed types, written as in C#. The spaces of a list are ignored, and an unknown type is named.
    [Theory]
    [InlineData("Date:DateOnly", true, true, null)]
    [InlineData("ServiceDate:DateOnly", true, true, null)]
    [InlineData("From:DateOnly,To:DateOnly", true, true, null)]
    [InlineData(" From:DateOnly, To:DateOnly ", true, true, null)]
    [InlineData("Name:string,At:DateTimeOffset,Count:int,Id:Guid", true, true, null)]
    [InlineData("Date:DateTime", true, false, "Date:DateTime")]
    [InlineData("From:DateOnly,To:DateTime", true, false, "To:DateTime")]
    [InlineData("Name:String", true, false, "Name:String")]
    [InlineData("From:DateOnly,Status:BookingStatus,To:Foo", true, false, "Status:BookingStatus")]
    [InlineData("date:DateOnly", false, false, null)]
    [InlineData("From:DateOnly,to:DateOnly", false, false, null)]
    [InlineData("Date", false, false, null)]
    [InlineData("Date:", false, false, null)]
    [InlineData("Date:DateOnly:Extra", false, false, null)]
    [InlineData("From:DateOnly,,To:DateOnly", false, false, null)]
    [InlineData("From:DateOnly,", false, false, null)]
    public void Slice_item_templates_accept_a_list_of_parameters_of_the_listed_types_only(string parameters, bool wellFormed, bool generated, string? unknown)
    {
        foreach (var root in new[] { CommandTemplateRoot(FindRepositoryRoot()), QueryTemplateRoot(FindRepositoryRoot()) })
        {
            using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
            var symbols = template.RootElement.GetProperty("symbols");
            var inputs = new Dictionary<string, string> { ["Parameters"] = parameters };

            Evaluated(symbols, "ParametersIsWellFormed", inputs).ShouldBe(wellFormed ? "true" : "false");
            (wellFormed && Evaluated(symbols, "ParameterTypesAreKnown", inputs) == "true").ShouldBe(generated);
            if (unknown is not null)
                $"{Evaluated(symbols, "UnknownParameterName", inputs)}:{Evaluated(symbols, "UnknownParameterType", inputs)}".ShouldBe(unknown);
            symbols.GetProperty("Parameters").GetProperty("datatype").GetString().ShouldBe("text");
            symbols.GetProperty("ParameterTypeIsUnknown").GetProperty("value").GetString()!.ShouldContain("!ParameterTypesAreKnown");
            var refusal = template.RootElement.GetProperty("postActions").EnumerateArray()
                .Single(action => action.GetProperty("id").GetString() == "refuseUnknownParameterType");
            refusal.GetProperty("condition").GetString().ShouldBe("(ParameterTypeIsUnknown)");
            refusal.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!
                .ShouldStartWith("error: --parameters 'ParametersText' gives UnknownParameterName the type 'UnknownParameterType', which is not one of string, bool, int, long, decimal, double, Guid, DateOnly, TimeOnly and DateTimeOffset");
            using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
            host.RootElement.GetProperty("symbolInfo").GetProperty("Parameters").GetProperty("longName").GetString().ShouldBe("parameters");
            host.RootElement.GetProperty("symbolInfo").TryGetProperty("Parameter", out _).ShouldBeFalse();
        }
    }

    // PB-105: a parameter named twice, whatever its case, is refused: a field of the command and the key of its JSON value, or a filter
    // of the query bound by its name.
    [Theory]
    [InlineData("From:DateOnly,FROM:int", "From")]
    [InlineData("Day:DateOnly,To:int,DAY:bool", "Day")]
    [InlineData("From:DateOnly,To:DateOnly,To:int", "To")]
    [InlineData("Date:DateOnly,DateTo:int", null)]
    [InlineData("RoomId:Guid,Room:Guid", null)]
    public void Slice_item_templates_refuse_a_parameter_named_twice(string parameters, string? duplicate)
    {
        foreach (var root in new[] { CommandTemplateRoot(FindRepositoryRoot()), QueryTemplateRoot(FindRepositoryRoot()) })
        {
            using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
            var symbols = template.RootElement.GetProperty("symbols");
            var inputs = new Dictionary<string, string> { ["Parameters"] = parameters };

            Evaluated(symbols, "ParametersHaveDuplicate", inputs).ShouldBe(duplicate is null ? "false" : "true");
            if (duplicate is not null)
                Evaluated(symbols, "DuplicateParameterName", inputs).ShouldBe(duplicate);
            symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("!ParameterIsDuplicated");
            template.RootElement.GetProperty("postActions").EnumerateArray()
                .Single(action => action.GetProperty("id").GetString() == "refuseDuplicateParameter")
                .GetProperty("manualInstructions")[0].GetProperty("text").GetString()!
                .ShouldStartWith("error: --parameters 'ParametersText' names DuplicateParameterName twice, whatever its case");
        }
    }

    // PB-070, PB-105: each parameter becomes a nullable field of the command or the query, a rule of its validator (NotEmpty for a
    // string, NotNull otherwise), a value of the complete command or query of the tests, a null of the one that misses them all, and
    // an assertion of the unit test that names it.
    [Theory]
    [InlineData("hardslice-command", "CommandName", "command")]
    [InlineData("hardslice-query", "QueryName", "query")]
    public void Slice_item_templates_write_each_parameter_in_the_record_its_validator_and_its_tests(string template, string name, string variable)
    {
        var root = Path.Combine(FindRepositoryRoot(), "src", "HardSlice.Templates", "content", template);
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = config.RootElement.GetProperty("symbols");
        var inputs = new Dictionary<string, string> { ["Parameters"] = "ServiceDate:DateOnly,Note:string,Count:int" };
        var kind = template == "hardslice-command" ? "Command" : "Query";
        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", name, $"{name}.cs"));
        var unitTests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.Tests", "Features", "ModuleName", name, $"{name}ValidatorTests.cs"));

        Evaluated(symbols, "ParameterDeclarations", inputs).ShouldBe("DateOnly? ServiceDate, string? Note, int? Count");
        Evaluated(symbols, "ParameterValues", inputs).ShouldBe("new DateOnly(2026, 11, 4), \"value\", 1");
        Evaluated(symbols, "ParameterNulls", inputs).ShouldBe("null, null, null");
        Evaluated(symbols, "ParameterRules", inputs).ShouldBe(
            $"RuleFor({variable} => {variable}.ServiceDate).NotNull();\n        RuleFor({variable} => {variable}.Note).NotEmpty();\n        RuleFor({variable} => {variable}.Count).NotNull();");
        Evaluated(symbols, "ParameterMissingAssertions", inputs).ShouldBe(
            $"result.ShouldHaveValidationErrorFor({variable} => {variable}.ServiceDate);\n        result.ShouldHaveValidationErrorFor({variable} => {variable}.Note);\n        result.ShouldHaveValidationErrorFor({variable} => {variable}.Count);");
        foreach (var token in new[] { "ParameterDeclarations", "ParameterValues", "ParameterNulls", "ParameterRules", "ParameterMissingAssertions" })
            symbols.GetProperty(token).GetProperty("replaces").GetString().ShouldBe(token);
        slice.ShouldContain($"public sealed record {name}{kind}(ParameterDeclarations) : I{kind}<");
        slice.ShouldContain(template == "hardslice-command"
            ? $"    public {name}Validator()\n    {{\n        ParameterRules\n    }}\n"
            : $"    public {name}Validator()\n    {{\n#if (HasFilterRules)\n        ParameterRules\n#endif\n");
        unitTests.ShouldContain($"await ValidateAsync(new {name}{kind}(ParameterValues))");
        unitTests.ShouldContain($"var result = await ValidateAsync(new {name}{kind}(ParameterNulls));\n\n        ParameterMissingAssertions\n");
        // PB-158: a validator that receives a service runs its rules of MustAsync, which TestValidate refuses on every case.
        unitTests.ShouldContain($"_validator.TestValidateAsync({variable}, cancellationToken: TestContext.Current.CancellationToken);");
        unitTests.ShouldNotContain(".TestValidate(");
        unitTests.ShouldNotContain("public void ");
    }

    // PB-070, PB-105: each listed type has a value of its own in the tests, a C# expression, the text of the query string and of the route, and
    // a value that its binding cannot read. The template engine reads a value shaped as a date and time as a date: the one of
    // DateTimeOffset is encoded so that it stays text.
    [Theory]
    [InlineData("string", "\"value\"", "value", null)]
    [InlineData("bool", "true", "true", "not-a-boolean")]
    [InlineData("int", "1", "1", "not-a-number")]
    [InlineData("long", "1L", "1", "not-a-number")]
    [InlineData("decimal", "1.5m", "1.5", "not-a-number")]
    [InlineData("double", "1.5", "1.5", "not-a-number")]
    [InlineData("Guid", "Guid.NewGuid()", "0f8fad5b-d9cb-469f-a165-70867728950e", "not-a-guid")]
    [InlineData("DateOnly", "new DateOnly(2026, 11, 4)", "2026-11-04", "not-a-date")]
    [InlineData("TimeOnly", "new TimeOnly(8, 30)", "08:30", "not-a-time")]
    [InlineData("DateTimeOffset", "new DateTimeOffset(2026, 11, 4, 8, 30, 0, TimeSpan.Zero)", "2026-11-04T08:30:00%2B00:00", "not-an-instant")]
    public void Slice_item_templates_give_every_listed_type_a_test_value(string type, string value, string text, string? refused)
    {
        var repository = FindRepositoryRoot();
        using var command = JsonDocument.Parse(File.ReadAllText(Path.Combine(CommandTemplateRoot(repository), ".template.config", "template.json")));
        using var query = JsonDocument.Parse(File.ReadAllText(Path.Combine(QueryTemplateRoot(repository), ".template.config", "template.json")));
        var symbols = query.RootElement.GetProperty("symbols");
        var parameters = $"First:int,Value:{type}";

        Evaluated(command.RootElement.GetProperty("symbols"), "ParameterValues", new Dictionary<string, string> { ["Parameters"] = parameters }).ShouldBe($"1, {value}");
        Evaluated(symbols, "ParameterValues", new Dictionary<string, string> { ["Parameters"] = parameters }).ShouldBe($"1, {value}");
        Evaluated(symbols, "QueryStringExample", new Dictionary<string, string> { ["Parameters"] = parameters, ["SliceRoute"] = "readings" })
            .ShouldBe($"first=1&value={text}");
        var inRoute = new Dictionary<string, string> { ["Parameters"] = parameters, ["SliceRoute"] = "readings/{value}" };
        Evaluated(symbols, "RouteFilterReplacements", inRoute).ShouldBe($".Replace(\"{{value}}\", filter == \"value\" ? value : \"{text}\", StringComparison.Ordinal)");
        Evaluated(symbols, "BindingRouteFilterCases", inRoute).ShouldBe(refused is null ? "" : $"[InlineData(\"value\", \"{refused}\")]");
        Evaluated(symbols, "StringRouteFilterCases", inRoute).ShouldBe(refused is null ? "[InlineData(\"value\", \"refused-value\")]" : "");
    }

    // PB-105: the key of a parameter in the 400 of a request is its name in camel case, as the application writes it in JSON: the
    // command names each field, the query each filter of the query string.
    [Fact]
    public void Slice_item_templates_name_each_parameter_by_its_json_key_in_the_test_of_the_400()
    {
        var repository = FindRepositoryRoot();
        using var command = JsonDocument.Parse(File.ReadAllText(Path.Combine(CommandTemplateRoot(repository), ".template.config", "template.json")));
        using var query = JsonDocument.Parse(File.ReadAllText(Path.Combine(QueryTemplateRoot(repository), ".template.config", "template.json")));
        string[] names = ["ServiceDate", "URLStatus", "ID", "Id", "IPAddress", "A1", "ABc", "X"];
        var parameters = string.Join(',', names.Select(name => $"{name}:int"));
        var keys = string.Join(", ", names.Select(name => $"\"{JsonNamingPolicy.CamelCase.ConvertName(name)}\""));

        keys.ShouldBe("\"serviceDate\", \"urlStatus\", \"id\", \"id\", \"ipAddress\", \"a1\", \"aBc\", \"x\"");
        Evaluated(command.RootElement.GetProperty("symbols"), "ParameterKeys", new Dictionary<string, string> { ["Parameters"] = parameters }).ShouldBe(keys);
        Evaluated(command.RootElement.GetProperty("symbols"), "ParameterPropertyNames", new Dictionary<string, string> { ["Parameters"] = parameters })
            .ShouldBe(string.Join(", ", names.Select(name => $"\"{name}\"")));
        Evaluated(query.RootElement.GetProperty("symbols"), "ParameterKeys", new Dictionary<string, string> { ["Parameters"] = parameters, ["SliceRoute"] = "readings" })
            .ShouldBe(keys);
        Evaluated(query.RootElement.GetProperty("symbols"), "ParameterKeys", new Dictionary<string, string> { ["Parameters"] = "Date:DateOnly,ServiceDate:int", ["SliceRoute"] = "{date}" })
            .ShouldBe("\"serviceDate\"");
        command.RootElement.GetProperty("symbols").GetProperty("ParameterKeys").GetProperty("replaces").GetString().ShouldBe("parameter-keys");
        query.RootElement.GetProperty("symbols").GetProperty("ParameterKeys").GetProperty("replaces").GetString().ShouldBe("parameter-keys");
        var commandTests = File.ReadAllText(Path.Combine(CommandTemplateRoot(repository), "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        commandTests.ShouldContain("#if (FieldsIsList)\n        problem.Errors.Keys.ShouldBe([parameter-keys]);\n#else\n        problem.Errors.Keys.ShouldBe([\"id\"]);\n#endif");
        commandTests.ShouldContain("exception.Errors.Select(error => error.PropertyName).ShouldBe([ParameterPropertyNames]);");
        var queryTests = File.ReadAllText(Path.Combine(QueryTemplateRoot(repository), "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "QueryName", "QueryNameTests.cs"));
        queryTests.ShouldContain("    public async Task Rejects_a_request_without_its_filters_with_a_validation_problem_before_its_handler()");
        queryTests.ShouldContain("        problem.Errors.Keys.ShouldBe([parameter-keys]);");
    }

    // PB-105: --parameters of hardslice-command is id (by default, with or without the option), none, or a list of fields, which
    // --every and --daily-at refuse, since they build their command without parameter. PB-154: a DELETE refuses a field of its body
    // only, since it has no body.
    [Fact]
    public void Command_item_template_takes_the_list_of_its_fields_and_refuses_a_field_of_a_body_with_a_delete()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var actions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"));
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));

        symbols.GetProperty("ParametersNamesId").GetProperty("value").GetString().ShouldBe("(ParametersList == \"id\")");
        symbols.GetProperty("ParametersIsList").GetProperty("value").GetString().ShouldBe("(ParametersIsGiven && !ParametersNamesId && !ParametersNamesNone)");
        symbols.GetProperty("ParametersIsMalformed").GetProperty("value").GetString().ShouldBe("(ParametersIsList && !ParametersIsWellFormed)");
        symbols.GetProperty("ParametersWithDelete").GetProperty("value").GetString().ShouldBe("(MethodIsDelete && ParametersIsList && ParametersIsWellFormed && HasBodyFields)");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!
            .ShouldContain("!ParametersIsMalformed && !ParameterTypeIsUnknown && !ParameterIsDuplicated && !ParametersWithDelete");
        foreach (var (refusal, condition, start) in new[]
        {
            ("refuseMalformedParameters", "(ParametersIsMalformed)", "error: --parameters 'ParametersText' is neither id, none nor a list of <Name>:<Type>"),
            ("refuseUnknownParameterType", "(ParameterTypeIsUnknown)", "error: --parameters 'ParametersText' gives UnknownParameterName the type"),
            ("refuseDuplicateParameter", "(ParameterIsDuplicated)", "error: --parameters 'ParametersText' names DuplicateParameterName twice"),
            ("refuseParametersWithDelete", "(ParametersWithDelete)", "error: --method DELETE has no body, so its command reads each of its fields from its route, while --route '/slice-route' does not name BodyFieldName of --parameters 'ParametersText'."),
        })
        {
            var action = actions.Single(action => action.GetProperty("id").GetString() == refusal);
            action.GetProperty("condition").GetString().ShouldBe(condition);
            action.GetProperty("applyFileRenamesToManualInstructions").GetBoolean().ShouldBeTrue();
            action.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!.ShouldStartWith(start);
        }
        foreach (var refusal in new[] { "refuseEveryWithOptions", "refuseDailyTimeWithOptions" })
            actions.Single(action => action.GetProperty("id").GetString() == refusal).GetProperty("manualInstructions")[0].GetProperty("text").GetString()!
                .ShouldContain("while --parameters id, a list of parameters or --endpoint http asks for the opposite");
        slice.ShouldContain("#elif (FieldsIsList)\n#if (HasOptionalFields && HasRequiredFields)\n");
        slice.ShouldContain("#else\n// The fields of the use case, each nullable: the validator refuses a command without one of them, naming it.\n#endif\n");
        Regex.Matches(slice, @"public sealed record CommandNameCommand\(ParameterDeclarations\)").Count.ShouldBe(8);
        tests.ShouldContain("#if (FieldsIsList)\n        var command = new CommandNameCommand(ParameterValues);\n#else\n        var command = new CommandNameCommand(Guid.NewGuid());\n#endif");
        tests.ShouldContain("PostAsJsonAsync(Route, new CommandNameCommand(ParameterNulls), TestContext.Current.CancellationToken)");
        tests.ShouldContain("mediator.Send(new CommandNameCommand(ParameterNulls), TestContext.Current.CancellationToken)");
    }

    // PB-154: each field that --route names between braces, whatever the method, is read from the route: a field of --parameters by
    // its name, whatever its case, and a route parameter that the list does not name, typed by its constraint, before the others.
    // A command with a body too ignores the fields of the route in its JSON, which its endpoint sets with with, and its test of the
    // 400 names the fields of the body alone. --parameters id with a route that names parameters takes them alone, without body.
    [Theory]
    [InlineData("Role:string", "{id:guid}/role", "RB", "[property: JsonIgnore] Guid? Id, string? Role", "Guid id,", "Id = id", "\"role\"", "Guid.NewGuid(), null")]
    [InlineData("", "{id:guid}/contacts/{contactId:guid}", "RR", "Guid? Id, Guid? ContactId", "Guid id, Guid contactId,", "Id = id, ContactId = contactId", "", "Guid.NewGuid(), Guid.NewGuid()")]
    [InlineData("id", "{id:guid}/invitation/resend", "R", "Guid? Id", "Guid id,", "Id = id", "", "Guid.NewGuid()")]
    [InlineData("Key:string,Subject:string,Body:string", "templates/{key}", "RBB", "[property: JsonIgnore] string? Key, string? Subject, string? Body", "string key,", "Key = key", "\"subject\", \"body\"", "\"value\", null, null")]
    [InlineData("Label:string,code:string,KEY:string", "{key}/values/{Code:alpha}", "BRR", "string? Label, [property: JsonIgnore] string? code, [property: JsonIgnore] string? KEY", "string Code, string key,", "code = Code, KEY = key", "\"label\"", "null, \"value\", \"value\"")]
    [InlineData("id", "{key}/values/{n:int:min(1)}/{flag:bool}/{when}", "RRRR", "string? Key, int? N, bool? Flag, string? When", "string key, int n, bool flag, string when,", "Key = key, N = n, Flag = flag, When = when", "", "\"value\", 1, true, \"value\"")]
    [InlineData("ServiceDate:DateOnly,Note:string", "versions", "BB", "DateOnly? ServiceDate, string? Note", "", "", "\"serviceDate\", \"note\"", "null, null")]
    public void Command_item_template_reads_from_its_route_each_field_that_its_route_names(
        string parameters, string route, string kinds, string declarations, string routeParameters, string assignments, string keys, string valuesAndNulls)
    {
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(CommandTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var inputs = new Dictionary<string, string> { ["Parameters"] = parameters, ["SliceRoute"] = route };

        Evaluated(symbols, "FieldKinds", inputs).ShouldBe(kinds);
        Evaluated(symbols, "HasRouteFields", inputs).ShouldBe(kinds.Contains('R') ? "true" : "false");
        Evaluated(symbols, "HasBodyFields", inputs).ShouldBe(kinds.Contains('B') ? "true" : "false");
        Evaluated(symbols, "ParameterDeclarations", inputs).ShouldBe(declarations);
        Evaluated(symbols, "RouteFieldParameters", inputs).ShouldBe(routeParameters);
        Evaluated(symbols, "RouteFieldAssignments", inputs).ShouldBe(assignments);
        Evaluated(symbols, "ParameterKeys", inputs).ShouldBe(keys);
        Evaluated(symbols, "RouteValuesAndBodyNulls", inputs).ShouldBe(valuesAndNulls);
        Evaluated(symbols, "ParameterNulls", inputs).ShouldBe(string.Join(", ", kinds.Select(_ => "null")));
    }

    // PB-154: the test puts the value of each field of the route of the command in its route, as the binding of its type reads it, and
    // a text field of the route takes any text, so that the validator holds the rules of its format.
    [Fact]
    public void Command_item_template_puts_each_field_of_its_route_in_the_route_of_its_tests()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var actions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        var inputs = new Dictionary<string, string>
        {
            ["Parameters"] = "Key:string,When:DateOnly,At:TimeOnly,Moment:DateTimeOffset,Id:Guid,Note:string",
            ["SliceRoute"] = "{key}/{when}/{at}/{moment}/{id:guid}",
        };
        string Formatted(string field, string format) =>
            $"Uri.EscapeDataString(string.Create(CultureInfo.InvariantCulture, $\"{{command.{field}{format}}}\"))";

        Evaluated(symbols, "RouteFieldReplacements", inputs).ShouldBe(string.Join("\n            ",
            ".Replace(\"{key}\", Uri.EscapeDataString(command.Key!), StringComparison.Ordinal)",
            $".Replace(\"{{when}}\", {Formatted("When", ":yyyy-MM-dd")}, StringComparison.Ordinal)",
            $".Replace(\"{{at}}\", {Formatted("At", ":HH:mm:ss")}, StringComparison.Ordinal)",
            $".Replace(\"{{moment}}\", {Formatted("Moment", ":O")}, StringComparison.Ordinal)",
            $".Replace(\"{{id:guid}}\", {Formatted("Id", "")}, StringComparison.Ordinal)"));
        Evaluated(symbols, "RouteFieldComments", inputs).ShouldBe(string.Join("\n",
            "// Key, from the route parameter {key}: its binding takes any text, so the validator holds the rules of its format.",
            "// When, from the route parameter {when}.",
            "// At, from the route parameter {at}.",
            "// Moment, from the route parameter {moment}.",
            "// Id, from the route parameter {id:guid}."));
        Evaluated(symbols, "RouteFieldBindings", inputs).ShouldBe("Key from {key}, When from {when}, At from {at}, Moment from {moment} and Id from {id:guid}");
        Evaluated(symbols, "BodyFieldName", new Dictionary<string, string> { ["Parameters"] = "Id:Guid,Role:string", ["SliceRoute"] = "{id:guid}" }).ShouldBe("Role");
        Evaluated(symbols, "RequireAuthorizationChain", new Dictionary<string, string> { ["Require"] = "AdminKey" }).ShouldBe("\n            .RequireAuthorization(\"AdminKey\")");
        Evaluated(symbols, "RequireAuthorizationChain", new Dictionary<string, string> { ["Require"] = "" }).ShouldBe("");
        symbols.GetProperty("FieldsIsList").GetProperty("value").GetString().ShouldBe("(ParametersIsList || (!ParametersIsNone && RouteHasParameters))");
        symbols.GetProperty("ReadsRouteFields").GetProperty("value").GetString().ShouldBe("(FieldsIsList && HasRouteFields && !EndpointIsNone)");
        actions.ShouldNotContain(action => action.GetProperty("id").GetString() == "refuseRouteThatHidesId");
        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"));
        Regex.Matches(slice, @"\(RouteFieldParameters CommandNameCommand command, IMediator mediator, CancellationToken cancellationToken\)").Count.ShouldBe(4);
        Regex.Matches(slice, @"mediator\.Send\(command with \{ RouteFieldAssignments \}, cancellationToken\)").Count.ShouldBe(4);
        Regex.Matches(slice, @"mediator\.Send\(new CommandNameCommand\(RouteFieldArguments\), cancellationToken\)").Count.ShouldBe(4);
        Regex.Matches(slice, @"\.ProducesValidationProblem\(\)(?:FileEndpointChain)?RequireAuthorizationChain;").Count.ShouldBe(10);
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        tests.ShouldContain("    private static string RouteOf(CommandNameCommand command) =>\n        Route\n            RouteFieldReplacements;\n");
        tests.ShouldContain("        var command = new CommandNameCommand(RouteValuesAndBodyNulls);\n#endif\n");
        tests.ShouldContain("#elif (ReadsRouteFields)\n        var response = await app.CreateClient().PostAsJsonAsync(RouteOf(command), command, TestContext.Current.CancellationToken);");
    }

    // PB-154: --result single with --parameters reads one DTO by the keys that its route names, such as a code, instead of its id: the
    // validator, the filters of the route and their tests of --result filtered, and a 404 on a database of its own. A key that the
    // route does not name is refused.
    [Fact]
    public void Query_item_template_reads_a_dto_by_the_keys_that_its_route_names()
    {
        var root = QueryTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var actions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();

        symbols.GetProperty("ReadsByKey").GetProperty("value").GetString().ShouldBe("(ResultIsSingle && ParametersIsGiven)");
        symbols.GetProperty("ReadsById").GetProperty("value").GetString().ShouldBe("(ResultIsSingle && !ParametersIsGiven && !AggregateIsSingleton)");
        symbols.GetProperty("ResultTakesFilters").GetProperty("value").GetString()!.ShouldContain("ReadsByKey");
        symbols.GetProperty("KeyOutsideRoute").GetProperty("value").GetString().ShouldBe("(ReadsByKey && FiltersAreGenerated && KindsHoldQueryString)");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("!KeyOutsideRoute");
        Evaluated(symbols, "FilterKinds", new Dictionary<string, string> { ["Parameters"] = "Code:string", ["SliceRoute"] = "{code}" }).ShouldBe("S");
        Evaluated(symbols, "FilterKinds", new Dictionary<string, string> { ["Parameters"] = "Code:string", ["SliceRoute"] = "codes" }).ShouldBe("Q");
        var refusal = actions.Single(action => action.GetProperty("id").GetString() == "refuseKeyOutsideRoute");
        refusal.GetProperty("condition").GetString().ShouldBe("(KeyOutsideRoute)");
        refusal.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!
            .ShouldStartWith("error: --result single reads one AggregateName by the keys of --parameters 'ParametersText', which --route '/slice-route' must name each between braces");
        actions.Single(action => action.GetProperty("id").GetString() == "registerSlice").GetProperty("manualInstructions").EnumerateArray()
            .Select(instruction => instruction.GetProperty("condition").GetString()).ShouldContain("(ResultIsSummary || ReadsByKey || (ComputedNotFound && ResultTakesFilters))");
        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"));
        slice.ShouldContain("#elif (ReadsByKey)\n// Reads one AggregateName by the keys of its route: an unknown one is a null response, answered with 404.\nFilterComments\npublic sealed record QueryNameQuery(ParameterDeclarations) : IQuery<ResultDtoName?>;");
        slice.ShouldContain("#elif (ResultIsSummary || ReadsByKey)\n        group.MapGet(\"/query-route\"");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "QueryName", "QueryNameTests.cs"));
        tests.ShouldContain("    public async Task Returns_404_for_unknown_keys()\n    {\n        await using var isolated = await database.CreateIsolatedAsync();");
    }

    // PB-104, PB-105: a route parameter that names a filter of --result filtered, whatever its case, its constraint or its optional mark,
    // binds that filter from the route: a string (S), a filter under a constraint (C) or another one, which its binding reads (B). The
    // other filters come from the query string (Q). A route parameter that names no filter is refused, and named.
    [Theory]
    [InlineData("Date:DateOnly", "days/{date}", "B", null)]
    [InlineData("Date:DateOnly", "days/{Date:datetime}", "C", null)]
    [InlineData("Date:DateOnly", "days/{date?}", "B", null)]
    [InlineData("Date:DateOnly", "{date:datetime}/readings", "C", null)]
    [InlineData("Week:string", "weeks/{week}", "S", null)]
    [InlineData("Week:string", "weeks/{week:minlength(8):maxlength(8)}", "S", null)]
    [InlineData("Date:DateOnly", "days", "Q", null)]
    [InlineData("Date:DateOnly", "days/{day}", "Q", "day")]
    [InlineData("Date:DateOnly", "days/{dateFrom}", "Q", "dateFrom")]
    [InlineData("Date:DateOnly", "{roomId:guid}/days/{date}", "B", "roomId")]
    [InlineData("Date:DateOnly", "days/{date}/{slot:int}", "B", "slot")]
    [InlineData("From:DateOnly,To:DateOnly", "days/{from}", "BQ", null)]
    [InlineData("RoomId:Guid,From:DateOnly,To:DateOnly", "{roomId:guid}/days/{from}", "CBQ", null)]
    [InlineData("From:DateOnly,Week:string,To:DateOnly", "weeks/{week}/{TO}", "QSB", null)]
    [InlineData("From:DateOnly,To:DateOnly", "days/{from}/{until}", "BQ", "until")]
    [InlineData("Date:DateOnly,DateTo:DateOnly", "days/{dateTo}", "QB", null)]
    public void Query_item_template_binds_from_the_route_each_filter_that_it_names(string parameters, string route, string kinds, string? unknown)
    {
        var root = QueryTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var inputs = new Dictionary<string, string> { ["Parameters"] = parameters, ["SliceRoute"] = route };

        Matches(symbols, "RouteIsValid", route).ShouldBeTrue();
        Evaluated(symbols, "FilterKinds", inputs).ShouldBe(kinds);
        Evaluated(symbols, "RouteNamesUnknownParameter", inputs).ShouldBe(unknown is null ? "false" : "true");
        if (unknown is not null)
            Evaluated(symbols, "UnknownRouteParameter", inputs).ShouldBe(unknown);
        symbols.GetProperty("FilterProbe").GetProperty("parameters").GetProperty("symbols").EnumerateArray()
            .Select(part => part.GetProperty("value").GetString()).ShouldBe(["FilterSpec", "\u001f", "SliceRoute"]);
        symbols.GetProperty("FiltersAreGenerated").GetProperty("value").GetString().ShouldBe("(ResultTakesFilters && FilterSpecIsWellFormed)");
        symbols.GetProperty("HasRouteFilters").GetProperty("value").GetString().ShouldBe("(HasBindingRouteFilters || HasConstrainedRouteFilters || HasStringRouteFilters)");
        symbols.GetProperty("RouteNamesNoFilter").GetProperty("value").GetString().ShouldBe("(FiltersAreGenerated && RouteNamesUnknownParameter)");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("!RouteNamesNoFilter");
        var refusal = template.RootElement.GetProperty("postActions").EnumerateArray()
            .Single(action => action.GetProperty("id").GetString() == "refuseRouteParameterWithoutFilter");
        refusal.GetProperty("condition").GetString().ShouldBe("(RouteNamesNoFilter)");
        refusal.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!
            .ShouldStartWith("error: --route '/slice-route' holds the route parameter 'unknown-route-parameter', which names no filter of the query");
    }

    // PB-104, PB-105: a filter of the route is never missing, so its tests replace the test of a request without it with the test of
    // a value that its binding refuses (400), that its route constraint refuses (404), or, for a string, that its validator refuses,
    // marked TODO(hardslice):, one case of a theory per filter. RouteWith puts a valid value in place of each filter of the route, or
    // the value of the case, and the filters of the query string keep a valid value.
    [Fact]
    public void Query_item_template_tests_a_refused_value_of_each_filter_of_the_route()
    {
        var root = QueryTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "QueryName", "QueryNameTests.cs"));
        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"));
        var inputs = new Dictionary<string, string>
        {
            ["Parameters"] = "RoomId:Guid,From:DateOnly,Week:string,Count:int,Until:TimeOnly",
            ["SliceRoute"] = "rooms/{roomId:guid}/days/{from}/weeks/{week}",
        };

        Evaluated(symbols, "RouteFilterReplacements", inputs).ShouldBe(string.Join("\n            ",
            ".Replace(\"{roomId:guid}\", filter == \"roomId\" ? value : \"0f8fad5b-d9cb-469f-a165-70867728950e\", StringComparison.Ordinal)",
            ".Replace(\"{from}\", filter == \"from\" ? value : \"2026-11-04\", StringComparison.Ordinal)",
            ".Replace(\"{week}\", filter == \"week\" ? value : \"value\", StringComparison.Ordinal)"));
        Evaluated(symbols, "QueryStringExample", inputs).ShouldBe("count=1&until=08:30");
        Evaluated(symbols, "ParameterKeys", inputs).ShouldBe("\"count\", \"until\"");
        Evaluated(symbols, "BindingRouteFilterCases", inputs).ShouldBe("[InlineData(\"from\", \"not-a-date\")]");
        Evaluated(symbols, "ConstrainedRouteFilterCases", inputs).ShouldBe("[InlineData(\"roomId\", \"not-a-guid\")]");
        Evaluated(symbols, "StringRouteFilterCases", inputs).ShouldBe("[InlineData(\"week\", \"refused-value\")]");
        Evaluated(symbols, "RouteFilterBindings", inputs)
            .ShouldBe("RoomId from the parameter {roomId:guid}, From from the parameter {from} and Week from the parameter {week}");
        Evaluated(symbols, "FilterComments", inputs).Split('\n').ShouldBe([
            "// RoomId, from the route parameter {roomId:guid}: its constraint lets no value that it refuses reach the endpoint (404).",
            "// From, from the route parameter {from}: its binding answers 400 to a value that it cannot read as DateOnly, before the validator.",
            "// Week, from the route parameter {week}: its binding takes any text, so the validator holds the rules of its format.",
            "// Count, from the query string: nullable, so that the validator answers 400 to a request without it.",
            "// Until, from the query string: nullable, so that the validator answers 400 to a request without it."]);
        Evaluated(symbols, "FirstFilterName", inputs).ShouldBe("RoomId");
        foreach (var (symbol, token) in new[]
        {
            ("RouteFilterReplacements", "RouteFilterReplacements"), ("QueryStringExample", "query-string-example"), ("BindingRouteFilterCases", "BindingRouteFilterCases"),
            ("ConstrainedRouteFilterCases", "ConstrainedRouteFilterCases"), ("StringRouteFilterCases", "StringRouteFilterCases"),
            ("RouteFilterBindings", "route-filter-bindings"), ("FilterComments", "FilterComments"), ("FirstFilterName", "FirstFilterName"),
        })
            symbols.GetProperty(symbol).GetProperty("replaces").GetString().ShouldBe(token);
        tests.ShouldContain("    private const string QueryString = \"?query-string-example\";");
        tests.ShouldContain("    private static string RouteWith(string? filter = null, string? value = null) =>\n        Route\n            RouteFilterReplacements;\n");
        tests.ShouldContain("#if (HasStringRouteFilters)\n");
        tests.ShouldContain("    [Theory]\n    StringRouteFilterCases\n    public async Task Rejects_a_filter_that_its_validator_refuses_with_a_validation_problem_before_its_handler(string filter, string value)\n    {\n        Assert.Fail(\"TODO(hardslice): ");
        tests.ShouldContain("#if (HasConstrainedRouteFilters)\n");
        tests.ShouldContain("    [Theory]\n    ConstrainedRouteFilterCases\n    public async Task Does_not_match_a_filter_that_its_route_constraint_refuses(string filter, string value)");
        tests.ShouldContain("        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);");
        tests.ShouldContain("#if (HasBindingRouteFilters)\n");
        tests.ShouldContain("    [Theory]\n    BindingRouteFilterCases\n    public async Task Rejects_a_filter_that_its_binding_cannot_read_before_its_handler(string filter, string value)");
        tests.ShouldContain("        var response = await app.CreateClient().GetAsync(RouteWith(filter, value) + QueryString, TestContext.Current.CancellationToken);");
        tests.ShouldContain("#if (HasRequiredQueryStringFilters)\n\n    [Fact]\n    public async Task Rejects_a_request_without_its_filters_with_a_validation_problem_before_its_handler()");
        tests.ShouldNotContain("Filter" + "Name");
        slice.ShouldContain("#elif (ResultIsFiltered)\n// Reads the AggregateName that its filters select. Add the other filters of the use case, each with its rule.\nFilterComments\n");
        slice.ShouldContain("#elif (HasRouteFilters && HasQueryStringFilters)\n    // [AsParameters] binds route-filter-bindings of the route,\n");
    }

    // PB-155: a type followed by ? is an optional field: nullable as any other, without rule of presence, out of the missing fields
    // of the unit test and of the 400, and a unit test sends the command without it. An optional Guid refuses Guid.Empty when it is
    // given. A field of the route is never missing: its ? is ignored. Brenier 32.
    [Fact]
    public void Command_item_template_writes_an_optional_field_without_rule_of_presence()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var inputs = new Dictionary<string, string> { ["Parameters"] = "Name:string,Address:string?,CustomerId:Guid?,Count:int", ["SliceRoute"] = "settings" };

        Evaluated(symbols, "ParameterTypesAreKnown", inputs).ShouldBe("true");
        Evaluated(symbols, "ParameterDeclarations", inputs).ShouldBe("string? Name, string? Address, Guid? CustomerId, int? Count");
        Evaluated(symbols, "ParameterValues", inputs).ShouldBe("\"value\", \"value\", Guid.NewGuid(), 1");
        Evaluated(symbols, "ParameterRules", inputs).ShouldBe(string.Join("\n        ",
            "RuleFor(command => command.Name).NotEmpty();",
            "RuleFor(command => command.CustomerId).NotEqual(Guid.Empty).When(command => command.CustomerId is not null, ApplyConditionTo.CurrentValidator);",
            "RuleFor(command => command.Count).NotNull();"));
        Evaluated(symbols, "ParameterMissingAssertions", inputs).ShouldBe(
            "result.ShouldHaveValidationErrorFor(command => command.Name);\n        result.ShouldHaveValidationErrorFor(command => command.Count);");
        Evaluated(symbols, "ParameterKeys", inputs).ShouldBe("\"name\", \"count\"");
        Evaluated(symbols, "ParameterPropertyNames", inputs).ShouldBe("\"Name\", \"Count\"");
        Evaluated(symbols, "ParameterValuesWithoutOptional", inputs).ShouldBe("\"value\", null, null, 1");
        Evaluated(symbols, "ParameterValuesWithEmptyGuids", inputs).ShouldBe("\"value\", \"value\", Guid.Empty, 1");
        Evaluated(symbols, "OptionalGuidNames", inputs).ShouldBe("\"CustomerId\"");
        Evaluated(symbols, "FirstOptionalFieldName", inputs).ShouldBe("Address");
        foreach (var symbol in new[] { "HasRequiredFields", "HasRequiredBodyFields", "HasOptionalFields", "HasOptionalGuids" })
            Evaluated(symbols, symbol, inputs).ShouldBe("true");
        var routed = new Dictionary<string, string> { ["Parameters"] = "Key:string?,Address:string?", ["SliceRoute"] = "templates/{key}" };
        Evaluated(symbols, "FieldList", routed).ShouldBe("Key:string,Address:string?");
        Evaluated(symbols, "ParameterRules", routed).ShouldBe("RuleFor(command => command.Key).NotEmpty();");
        Evaluated(symbols, "HasRequiredBodyFields", routed).ShouldBe("false");
        Evaluated(symbols, "ParameterTypesAreKnown", new Dictionary<string, string> { ["Parameters"] = "Address:string??" }).ShouldBe("false");
        symbols.GetProperty("RejectsMissingFields").GetProperty("value").GetString()
            .ShouldBe("(!FieldsIsList || (ReadsRouteFields && HasRequiredBodyFields) || (!ReadsRouteFields && HasRequiredFields))");
        foreach (var (symbol, token) in new[]
        {
            ("ParameterValuesWithoutOptional", "ParameterValuesWithoutOptional"), ("ParameterValuesWithEmptyGuids", "ParameterValuesWithEmptyGuids"),
            ("OptionalGuidNames", "OptionalGuidNames"), ("FirstOptionalFieldName", "FirstOptionalFieldName"),
        })
            symbols.GetProperty(symbol).GetProperty("replaces").GetString().ShouldBe(token);
        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"));
        slice.ShouldContain("    // .When(command => command.FirstOptionalFieldName is not null, ApplyConditionTo.CurrentValidator).\n");
        var unitTests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.Tests", "Features", "ModuleName", "CommandName", "CommandNameValidatorTests.cs"));
        unitTests.ShouldContain("#if (!FieldsIsList || HasRequiredFields)\n\n    [Fact]\n    public async Task Names_every_missing_field()");
        unitTests.ShouldContain("    public async Task Accepts_a_command_without_its_optional_fields()\n    {\n        (await ValidateAsync(new CommandNameCommand(ParameterValuesWithoutOptional)))");
        unitTests.ShouldContain("        var result = await ValidateAsync(new CommandNameCommand(ParameterValuesWithEmptyGuids));\n\n        result.Errors.Select(error => error.PropertyName).ShouldBe([OptionalGuidNames]);");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        tests.ShouldContain("#if ((!ParametersIsNone && RejectsMissingFields) || ReceivesFile)\nusing Microsoft.AspNetCore.Http;");
        tests.ShouldContain("#elif (!RejectsMissingFields)\n\n    // Every field of the body is optional, so the request without them is valid");
        tests.ShouldContain("#if (RejectsMissingFields)\n\n    [Fact]\n    public async Task Rejects_an_invalid_command_before_its_handler()");
    }

    // PB-155: an optional filter of the query string, followed by ?, has no rule of presence, leaves the test of the 400, which runs only
    // with a required filter of the query string, and the handler applies it only when it is given. A filter of the route keeps its
    // rule. Brenier 40 and 67.
    [Fact]
    public void Query_item_template_writes_an_optional_filter_without_rule_of_presence()
    {
        var root = QueryTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var inputs = new Dictionary<string, string>
        {
            ["Parameters"] = "Date:DateOnly?,From:DateOnly,Status:string?,CustomerId:Guid?", ["SliceRoute"] = "days/{date}", ["Result"] = "filtered",
        };

        Evaluated(symbols, "FilterKinds", inputs).ShouldBe("BQOO");
        Evaluated(symbols, "ParameterDeclarations", inputs).ShouldBe("DateOnly? Date, DateOnly? From, string? Status, Guid? CustomerId");
        Evaluated(symbols, "ParameterRules", inputs).ShouldBe(string.Join("\n        ",
            "RuleFor(query => query.Date).NotNull();",
            "RuleFor(query => query.From).NotNull();",
            "RuleFor(query => query.CustomerId).NotEqual(Guid.Empty).When(query => query.CustomerId is not null, ApplyConditionTo.CurrentValidator);"));
        Evaluated(symbols, "ParameterMissingAssertions", inputs).ShouldBe(
            "result.ShouldHaveValidationErrorFor(query => query.Date);\n        result.ShouldHaveValidationErrorFor(query => query.From);");
        Evaluated(symbols, "ParameterKeys", inputs).ShouldBe("\"from\"");
        Evaluated(symbols, "QueryStringExample", inputs).ShouldBe("from=2026-11-04&status=value&customerId=0f8fad5b-d9cb-469f-a165-70867728950e");
        Evaluated(symbols, "ValuesWithoutOptionalFilters", inputs).ShouldBe("new DateOnly(2026, 11, 4), new DateOnly(2026, 11, 4), null, null");
        Evaluated(symbols, "ValuesWithEmptyGuids", inputs).ShouldBe("new DateOnly(2026, 11, 4), new DateOnly(2026, 11, 4), \"value\", Guid.Empty");
        Evaluated(symbols, "OptionalGuidNames", inputs).ShouldBe("\"CustomerId\"");
        Evaluated(symbols, "FirstFilterName", inputs).ShouldBe("Date");
        Evaluated(symbols, "FirstOptionalFilterName", inputs).ShouldBe("Status");
        Evaluated(symbols, "FilterComments", inputs).Split('\n')[2]
            .ShouldBe("// Status, from the query string: optional, so that a request may leave it out, and read only when it is given.");
        Evaluated(symbols, "KindsHoldRequiredQueryString", new Dictionary<string, string> { ["Parameters"] = "Status:string?", ["SliceRoute"] = "emails" }).ShouldBe("false");
        Evaluated(symbols, "ParameterTypesAreKnown", inputs).ShouldBe("true");
        symbols.GetProperty("HasRequiredQueryStringFilters").GetProperty("value").GetString().ShouldBe("(FiltersAreGenerated && KindsHoldRequiredQueryString)");
        symbols.GetProperty("ParameterTypeIsUnknown").GetProperty("value").GetString().ShouldBe("(FiltersAreGenerated && ParametersIsGiven && !ParameterTypesAreKnown)");
        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"));
        slice.ShouldContain(".Where(aggregate => query.FirstOptionalFilterName == null || aggregate.FirstOptionalFilterName == query.FirstOptionalFilterName)");
        var unitTests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.Tests", "Features", "ModuleName", "QueryName", "QueryNameValidatorTests.cs"));
        unitTests.ShouldContain("#if (HasRequiredFilters)\n\n    [Fact]\n    public async Task Names_every_missing_filter()");
        unitTests.ShouldContain("        (await ValidateAsync(new QueryNameQuery(ValuesWithoutOptionalFilters)))\n            .ShouldNotHaveAnyValidationErrors();");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "QueryName", "QueryNameTests.cs"));
        tests.ShouldContain("#if (HasRequiredQueryStringFilters || HasStringRouteFilters)\nusing Microsoft.AspNetCore.Http;");
    }

    // PB-155: --result page reads one page of the aggregates that its filters select, if any, with their total: Page, an optional int of
    // the query string, follows the filters of --parameters, which cannot name it, the size of a page is a constant of the handler, the
    // order ends with the identifier, and its tests read the first page, the next one and the one past the end on a database of
    // their own, without the optional filters. --aggregate is required with it. Brenier 40.
    [Fact]
    public void Query_item_template_reads_a_page_of_the_selected_aggregates_with_their_total()
    {
        var root = QueryTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var actions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        var inputs = new Dictionary<string, string>
        {
            ["Parameters"] = "Status:string?,From:DateOnly", ["SliceRoute"] = "emails", ["Result"] = "page", ["name"] = "ListOutgoingEmails",
        };

        Evaluated(symbols, "FilterSpec", inputs).ShouldBe("Status:string?,From:DateOnly,Page:int?");
        Evaluated(symbols, "ParameterDeclarations", inputs).ShouldBe("string? Status, DateOnly? From, int? Page");
        Evaluated(symbols, "ParameterDeclarations", new Dictionary<string, string> { ["Parameters"] = "", ["Result"] = "page" }).ShouldBe("int? Page");
        Evaluated(symbols, "FilterSpecIsWellFormed", new Dictionary<string, string> { ["Parameters"] = "", ["Result"] = "page" }).ShouldBe("true");
        Evaluated(symbols, "ParameterRules", inputs).ShouldBe("RuleFor(query => query.From).NotNull();");
        Evaluated(symbols, "PageQueryString", inputs).ShouldBe("from=2026-11-04&page");
        Evaluated(symbols, "RequiredQueryString", inputs).ShouldBe("from=2026-11-04");
        Evaluated(symbols, "PageQueryString", new Dictionary<string, string> { ["Parameters"] = "", ["Result"] = "page" }).ShouldBe("page");
        Evaluated(symbols, "FilterComments", inputs).Split('\n')[^1]
            .ShouldBe("// Page, from the query string: the number of the page from 1, optional, the first by default.");
        Evaluated(symbols, "KindsHoldOptionalBeforeLast", inputs).ShouldBe("true");
        Evaluated(symbols, "ResultPage", inputs).ShouldBe("OutgoingEmailsPage");
        Evaluated(symbols, "ParametersNamePage", new Dictionary<string, string> { ["Parameters"] = "page:int" }).ShouldBe("true");
        foreach (var (symbol, value) in new[]
        {
            ("ResultIsPage", "(Result == \"page\")"),
            ("PageNamedByParameters", "(ResultIsPage && ParametersNamePage)"),
            ("HasOptionalParameters", "(FiltersAreGenerated && ((ResultIsPage && KindsHoldOptionalBeforeLast) || (!ResultIsPage && KindsHoldOptional)))"),
        })
            symbols.GetProperty(symbol).GetProperty("value").GetString().ShouldBe(value);
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("!PageNamedByParameters");
        symbols.GetProperty("AggregateIsMissing").GetProperty("value").GetString().ShouldBe("(!ResultIsComputed && !AggregateIsGiven)");
        symbols.GetProperty("ResultPage").GetProperty("replaces").GetString().ShouldBe("ResultPageName");
        symbols.GetProperty("PageQueryString").GetProperty("replaces").GetString().ShouldBe("page-query-string");
        var refusal = actions.Single(action => action.GetProperty("id").GetString() == "refusePageParameter");
        refusal.GetProperty("condition").GetString().ShouldBe("(PageNamedByParameters)");
        refusal.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!.ShouldStartWith("error: --result page adds the filter Page");
        actions.Single(action => action.GetProperty("id").GetString() == "registerSlice").GetProperty("manualInstructions").EnumerateArray()
            .Single(instruction => instruction.GetProperty("condition").GetString() == "(ResultIsPage)").GetProperty("text").GetString()!
            .ShouldContain("            .AddScoped<IRequestHandler<QueryNameQuery, ResultPageName>, QueryNameHandler>()\n            .AddScoped<IValidator<QueryNameQuery>, QueryNameValidator>()\n");

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"));
        slice.ShouldContain("public sealed record ResultPageName(IReadOnlyList<ResultDtoName> Items, int Total, int Page, int PageSize)CanPageMembers\n");
        slice.ShouldContain("    internal const int PageSize = 20;");
        slice.ShouldContain("        var total = await selected.CountAsync(cancellationToken);\n        var items = await selected\n            .OrderBy(aggregate => aggregate.Id)\n"
            + "            .Skip((page - 1) * PageSize)\n            .Take(PageSize)\n");
        slice.ShouldContain("RuleFor(query => query.Page).InclusiveBetween(1, int.MaxValue / QueryNameHandler.PageSize).When(query => query.Page is not null, ApplyConditionTo.CurrentValidator);");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "QueryName", "QueryNameTests.cs"));
        tests.ShouldContain("        $\"{Route}?page-query-string={page}\";");
        tests.ShouldContain("    public async Task Reads_the_selected_aggregates_page_by_page_with_their_total()\n    {\n        await using var isolated = await database.CreateIsolatedAsync();");
        tests.ShouldContain("        beyond.Items.ShouldBeEmpty();");
        tests.ShouldContain("    public async Task Reads_the_first_page_when_the_request_gives_none()");
        tests.ShouldContain("#if (ResultIsSummary || ResultIsPage || ReadsSingleton)\n    // Stores, outside the application, the AggregateName that the query reads in the database <isolated>");
        var unitTests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.Tests", "Features", "ModuleName", "QueryName", "QueryNameValidatorTests.cs"));
        unitTests.ShouldContain("    public async Task Refuses_a_page_out_of_range(int page)");
    }

    // The value of the generated symbol <symbol> of a template.json for the values <inputs> of its parameters, as the template engine
    // evaluates its regex, regexMatch, join, coalesce and constant generators, step after step.
    private static string Evaluated(JsonElement symbols, string symbol, IReadOnlyDictionary<string, string> inputs)
    {
        if (inputs.TryGetValue(symbol, out var input))
            return input;
        // The name of the slice, which dotnet new gives every template: empty unless a test passes it.
        if (symbol == "name")
            return "";
        var definition = symbols.GetProperty(symbol);
        if (definition.GetProperty("type").GetString() != "generated")
            return "";
        var parameters = definition.GetProperty("parameters");
        string Source(string name) => Evaluated(symbols, parameters.GetProperty(name).GetString()!, inputs);
        return definition.GetProperty("generator").GetString() switch
        {
            "regex" => parameters.GetProperty("steps").EnumerateArray().Aggregate(Source("source"),
                (value, step) => Regex.Replace(value, step.GetProperty("regex").GetString()!, step.GetProperty("replacement").GetString()!)),
            "regexMatch" => Regex.IsMatch(Source("source"), parameters.GetProperty("pattern").GetString()!) ? "true" : "false",
            "join" => string.Concat(parameters.GetProperty("symbols").EnumerateArray().Select(part => part.GetProperty("type").GetString() == "ref"
                ? Evaluated(symbols, part.GetProperty("value").GetString()!, inputs)
                : part.GetProperty("value").GetString())),
            "coalesce" => Source("sourceVariableName") is { Length: > 0 } value ? value : Source("fallbackVariableName"),
            "constant" => parameters.GetProperty("value").GetString()!,
            "casing" => parameters.GetProperty("toLower").GetBoolean() ? Source("source").ToLowerInvariant() : Source("source").ToUpperInvariant(),
            var generator => throw new InvalidOperationException($"{symbol} uses the generator {generator}, which the tests do not evaluate."),
        };
    }

    // PB-156: --response accepted makes the endpoint answer 202 whatever the handler returns, a bool that only its tests read, so that
    // the response never tells what the command found, such as whether an account holds an address. The generated tests send a
    // command that the handler answers with true, then one that it answers with false, and expect 202 both times. A system command has
    // no endpoint to answer it (exit 105). Brenier 25.
    [Fact]
    public void Command_item_template_answers_202_whatever_its_handler_returns_with_response_accepted()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");

        symbols.GetProperty("Response").GetProperty("description").GetString()!.ShouldContain("accepted (a bool that only its tests read, the endpoint always answering 202");
        symbols.GetProperty("ResponseIsAlwaysAccepted").GetProperty("value").GetString().ShouldBe("(Response == \"accepted\")");
        symbols.GetProperty("ResponseIsAccepted").GetProperty("value").GetString()!.ShouldContain("ResponseIsAlwaysAccepted");
        symbols.GetProperty("ResponseIsDto").GetProperty("value").GetString().ShouldBe("(!ResponseIsId && !ResponseIsNone && !ResponseIsAlwaysAccepted)");
        symbols.GetProperty("ResponseIsBool").GetProperty("value").GetString().ShouldBe("(ResponseIsNone || ResponseIsAlwaysAccepted)");
        symbols.GetProperty("ResponseIsFixedStatus").GetProperty("value").GetString()
            .ShouldBe("(!EndpointIsNone && (ResponseIsAlwaysAccepted || (ResponseIsNone && AggregateIsSingleton)))");
        foreach (var (symbol, accepted, otherwise) in new[]
        {
            ("FixedResultType", "Accepted", "NoContent"), ("FixedResultValue", "TypedResults.Accepted((string?)null)", "TypedResults.NoContent()"),
        })
        {
            var switchSymbol = symbols.GetProperty(symbol);
            switchSymbol.GetProperty("replaces").GetString().ShouldBe(symbol);
            var cases = switchSymbol.GetProperty("parameters").GetProperty("cases").EnumerateArray().ToArray();
            cases.Select(item => item.GetProperty("value").GetString()).ShouldBe([accepted, otherwise]);
            cases[0].GetProperty("condition").GetString().ShouldBe("(Response == \"accepted\")");
        }
        symbols.GetProperty("AcceptedWithoutEndpoint").GetProperty("value").GetString().ShouldBe("(ResponseIsAlwaysAccepted && EndpointIsNone)");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("!AcceptedWithoutEndpoint");
        var refusal = config.GetProperty("postActions").EnumerateArray().Single(action => action.GetProperty("id").GetString() == "refuseAcceptedWithoutEndpoint");
        refusal.GetProperty("condition").GetString().ShouldBe("(AcceptedWithoutEndpoint)");
        refusal.GetProperty("manualInstructions")[0].GetProperty("text").GetString().ShouldBe(
            "error: --response accepted makes the endpoint answer 202 whatever the command returns, while a system command of --endpoint none, "
            + "--every or --daily-at has no endpoint: the type of its module that sends it reads its response. Pass --response none for a bool. Nothing was created.");

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"));
        slice.ShouldContain("#if ((ResponseIsBool || DtoOrNotFound) && !EndpointIsNone)\nusing Microsoft.AspNetCore.Http.HttpResults;");
        Regex.Matches(slice, @"#elif \(ResponseIsAlwaysAccepted\)\n// Returns whether it did what it was asked, which only its tests read: the endpoint answers 202 either way").Count.ShouldBe(4);
        slice.ShouldContain("#elif (ResponseIsBool)\ninternal sealed class CommandNameHandler : IRequestHandler<CommandNameCommand, bool>");
        slice.ShouldContain("#elif (ResponseIsFixedStatus)\n        group.MapPost(\"/command-route\", async Task<FixedResultType> (CommandBodyParameter, IMediator mediator, CancellationToken cancellationToken) =>\n"
            + "            {\n                await mediator.Send(SentCommand, cancellationToken);\n                return FixedResultValue;\n            })\n"
            + "            .ProducesValidationProblem()FileEndpointChainRequireAuthorizationChain;");
        Regex.Matches(slice, @"async Task<FixedResultType> \(").Count.ShouldBe(5);
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        Regex.Matches(tests, @"public async Task Answers_202_when_its_handler_returns_false\(\)").Count.ShouldBe(2);
        Regex.Matches(tests, @"#if \(ResponseIsAlwaysAccepted\)\n(        response\.StatusCode\.ShouldBe\(\n)?            HttpStatusCode\.Accepted,").Count.ShouldBe(2);
    }

    // PB-156: --response names a type of the contract of the module, a file src/<App>/Features/<Module>/<Type>.cs such as NewSession,
    // which HS005 admits as it admits a DTO of values: the slice declares no DTO, and its endpoint carries a TODO(hardslice): marker
    // to turn the response into its HTTP effect once the pipeline validated and committed the command. Brenier 27.
    [Fact]
    public void Command_item_template_returns_a_type_of_the_contract_of_the_module_and_leaves_its_endpoint_to_write()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        const string files = "/app/src/Brenier/Features/Auth/AuthModule.cs;/app/src/Brenier/Features/Auth/NewSession.cs;/app/src/Brenier/Features/Auth/Login/Login.cs";

        foreach (var (module, response, sliceFiles, contract) in new[]
        {
            ("Auth", "NewSession", files, true),
            ("Auth", "Login", files, false),
            ("Team", "NewSession", files + ";/app/src/Brenier/Features/Team/TeamModule.cs", false),
            ("Auth", "NewSessionDto", files, false),
            ("Auth", "none", files, false),
        })
            Evaluated(symbols, "ResponseIsContract", new Dictionary<string, string> { ["Module"] = module, ["Response"] = response, ["SliceFiles"] = sliceFiles })
                .ShouldBe(contract ? "true" : "false", $"{module}/{response}");
        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"));
        Regex.Matches(slice, @"#if \(!ResponseIsContract\)\n\n// Values only: never an entity, not even in a property \(HS005\)\.[^\n]*\npublic sealed record ResponseTypeName\(Guid Id\);\n#endif\n").Count.ShouldBe(7);
        Regex.Matches(slice, @"public sealed record ResponseTypeName\(").Count.ShouldBe(7);
        slice.ShouldContain("#if (ResponseIsContract)\n    // TODO(hardslice): turn the ResponseTypeName that the command returns into the HTTP effect of the endpoint, once the pipeline validated\n"
            + "    // and committed the command, such as a cookie of session written with TypedResults.SignIn, and declare each result in the signature of\n");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        Regex.Matches(tests, @"#if \(ResponseIsContract\)\nusing MyApp\.Features\.ModuleName;\n#endif\nusing MyApp\.Features\.ModuleName\.CommandName;").Count.ShouldBe(2);
    }

    // PB-156: hardslice-aggregate --singleton makes one row for the whole application: a constant identifier, SingletonId, in a file of
    // its own that hardslice-query and hardslice-command find, a factory method without New, a primary key that refuses a second row,
    // and the test of two first saves at the same time. hardslice-query reads it without identifier, with the values by default of its
    // DTO until its first save, and hardslice-command --aggregate changes it without identifier, --response none answered with 204.
    // Brenier 31 and 36.
    [Fact]
    public void Aggregate_item_template_makes_a_singleton_that_queries_and_commands_read_and_change_without_identifier()
    {
        var repository = FindRepositoryRoot();
        var aggregateRoot = AggregateTemplateRoot(repository);
        using var aggregateTemplate = JsonDocument.Parse(File.ReadAllText(Path.Combine(aggregateRoot, ".template.config", "template.json")));
        using var aggregateHost = JsonDocument.Parse(File.ReadAllText(Path.Combine(aggregateRoot, ".template.config", "dotnetcli.host.json")));
        var aggregateSymbols = aggregateTemplate.RootElement.GetProperty("symbols");
        aggregateHost.RootElement.GetProperty("symbolInfo").GetProperty("Singleton").GetProperty("longName").GetString().ShouldBe("singleton");
        aggregateSymbols.GetProperty("Singleton").GetProperty("datatype").GetString().ShouldBe("bool");
        aggregateSymbols.GetProperty("Singleton").GetProperty("defaultValue").GetString().ShouldBe("false");
        aggregateSymbols.GetProperty("SingletonIdValue").GetProperty("generator").GetString().ShouldBe("guid");
        aggregateSymbols.GetProperty("SingletonIdValue").GetProperty("replaces").GetString().ShouldBe("SingletonIdValue");
        aggregateTemplate.RootElement.GetProperty("sources")[0].GetProperty("modifiers").EnumerateArray()
            .Single(modifier => modifier.GetProperty("condition").GetString() == "(!Singleton)")
            .GetProperty("exclude").EnumerateArray().Select(pattern => pattern.GetString()).ShouldBe(["src/MyApp.Domain/ModuleName/AggregateName.Singleton.cs"]);
        var domain = Path.Combine(aggregateRoot, "src", "MyApp.Domain", "ModuleName");
        File.ReadAllLines(Path.Combine(domain, "AggregateName.Singleton.cs"))
            .ShouldContain("    public static readonly AggregateNameId SingletonId = new(new Guid(\"SingletonIdValue\"));");
        var aggregate = File.ReadAllText(Path.Combine(domain, "AggregateName.cs"));
        aggregate.ShouldContain("#if (Singleton)\n// The root of the AggregateName aggregate, a singleton: one row for the whole application, under SingletonId\n");
        aggregate.ShouldContain("public sealed partial class AggregateName : IAggregateRoot\n#else");
        aggregate.ShouldContain("    public static AggregateName Create() => new(SingletonId);\n#else");
        File.ReadAllText(Path.Combine(domain, "AggregateNameId.cs"))
            .ShouldContain("#else\n// The identifier of the aggregate AggregateName: other aggregates hold it, never the AggregateName itself (HS008).\n"
                + "public readonly record struct AggregateNameId(Guid Value)\n{\n    public static AggregateNameId New() => new(Guid.CreateVersion7());\n\n#endif");
        File.ReadAllText(Path.Combine(aggregateRoot, "tests", "MyApp.Tests", "Domain", "ModuleName", "AggregateNameTests.cs"))
            .ShouldContain("        AggregateName.Create().Id.ShouldBe(AggregateName.SingletonId);");
        var configurationTests = File.ReadAllText(Path.Combine(aggregateRoot, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "AggregateNameConfigurationTests.cs"));
        configurationTests.ShouldContain("    public async Task Stores_one_AggregateName_when_two_first_saves_meet()\n    {\n        await using var isolated = await database.CreateIsolatedAsync();");
        configurationTests.ShouldContain("        refused.Count(save => save).ShouldBe(1, \"The primary key of AggregateName refuses the second of two first saves.\");");
        configurationTests.ShouldContain("        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })");
        aggregateTemplate.RootElement.GetProperty("postActions").EnumerateArray().Single(action => action.GetProperty("id").GetString() == "singleton")
            .GetProperty("condition").GetString().ShouldBe("(Accepted && Singleton)");

        // The file of the singleton, among the files of the domain that HardSliceDomainFiles lists, tells hardslice-query and
        // hardslice-command that the aggregate of --aggregate is a singleton.
        const string domainFiles = "/app/src/Brenier.Domain/Settings/CompanySettings.cs;/app/src/Brenier.Domain/Settings/CompanySettings.Singleton.cs;"
            + "/app/src/Brenier.Domain/Settings/CompanySettingsId.cs;/app/src/Brenier.Domain/Team/TeamMember.cs";
        using var query = JsonDocument.Parse(File.ReadAllText(Path.Combine(QueryTemplateRoot(repository), ".template.config", "template.json")));
        using var command = JsonDocument.Parse(File.ReadAllText(Path.Combine(CommandTemplateRoot(repository), ".template.config", "template.json")));
        foreach (var symbols in new[] { query.RootElement.GetProperty("symbols"), command.RootElement.GetProperty("symbols") })
        {
            symbols.GetProperty("DomainFiles").GetProperty("binding").GetString().ShouldBe("msbuild:HardSliceDomainFiles");
            foreach (var (module, aggregateName, singleton) in new[]
            {
                ("Settings", "CompanySettings", true), ("Team", "TeamMember", false), ("Team", "CompanySettings", false), ("Settings", "Company", false),
            })
                Evaluated(symbols, "AggregateIsSingleton", new Dictionary<string, string> { ["Module"] = module, ["Aggregate"] = aggregateName, ["DomainFiles"] = domainFiles })
                    .ShouldBe(singleton ? "true" : "false", $"{module}/{aggregateName}");
        }

        var querySymbols = query.RootElement.GetProperty("symbols");
        querySymbols.GetProperty("ReadsSingleton").GetProperty("value").GetString().ShouldBe("(ResultIsSingle && !ParametersIsGiven && AggregateIsSingleton)");
        querySymbols.GetProperty("SingletonIsNotSingle").GetProperty("value").GetString()
            .ShouldBe("(AggregateIsSingleton && !ResultIsComputed && (!ResultIsSingle || ParametersIsGiven))");
        querySymbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("!SingletonIsNotSingle");
        query.RootElement.GetProperty("postActions").EnumerateArray().Single(action => action.GetProperty("id").GetString() == "refuseSingletonNotSingle")
            .GetProperty("manualInstructions")[0].GetProperty("text").GetString().ShouldBe(
                "error: AggregateName is a singleton, one row for the whole application (src/MyApp.Domain/OwnerOfAggregate/AggregateName.Singleton.cs): a query reads it "
                + "with --result single, by default, without --parameters, and its route names no identifier. Nothing was created.");
        var querySlice = File.ReadAllText(Path.Combine(QueryTemplateRoot(repository), "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"));
        querySlice.ShouldContain("#if (ReadsSingleton)\n// Reads the one AggregateName of the application, a singleton, without identifier: until its first save, the values by default\n"
            + "// of ResultDtoName, never a 404.\npublic sealed record QueryNameQuery : IQuery<ResultDtoName>;");
        querySlice.ShouldContain("    private static readonly ResultDtoName Default = new(Saved: false);");
        querySlice.ShouldContain("            .Where(aggregate => aggregate.Id == AggregateName.SingletonId)\n            .Select(aggregate => new ResultDtoName(true))\n"
            + "            .SingleOrDefaultAsync(cancellationToken)\n        ?? Default;");
        var queryTests = File.ReadAllText(Path.Combine(QueryTemplateRoot(repository), "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "QueryName", "QueryNameTests.cs"));
        queryTests.ShouldContain("    public async Task Reads_the_values_by_default_then_the_stored_aggregate_as_its_dto()\n    {\n        await using var isolated = await database.CreateIsolatedAsync();");
        queryTests.ShouldContain("#if (ResultIsSummary || ResultIsPage || ReadsSingleton)\n");

        var commandSymbols = command.RootElement.GetProperty("symbols");
        using var commandHost = JsonDocument.Parse(File.ReadAllText(Path.Combine(CommandTemplateRoot(repository), ".template.config", "dotnetcli.host.json")));
        commandHost.RootElement.GetProperty("symbolInfo").GetProperty("Aggregate").GetProperty("longName").GetString().ShouldBe("aggregate");
        commandSymbols.GetProperty("Aggregate").GetProperty("replaces").GetString().ShouldBe("AggregateName");
        commandSymbols.GetProperty("AggregateIsNotSingleton").GetProperty("value").GetString().ShouldBe("(AggregateIsGiven && !AggregateIsSingleton)");
        commandSymbols.GetProperty("SingletonWithId").GetProperty("value").GetString().ShouldBe("(AggregateIsSingleton && ParametersNamesId)");
        foreach (var refusal in new[] { "!AggregateIsNotSingleton", "!SingletonWithId", "!ResponseNeedsParameters" })
            commandSymbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain(refusal);
        var commandRefusals = command.RootElement.GetProperty("postActions").EnumerateArray()
            .Where(action => action.GetProperty("id").GetString() is "refuseAggregateNotSingleton" or "refuseIdOfSingleton")
            .ToDictionary(action => action.GetProperty("condition").GetString()!, action => action.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!);
        commandRefusals.Keys.ShouldBe(["(AggregateIsNotSingleton)", "(SingletonWithId)"]);
        commandRefusals["(AggregateIsNotSingleton)"].ShouldStartWith("error: --aggregate 'AggregateName' is not a singleton of module ModuleName: src/MyApp.Domain/ModuleName/AggregateName.Singleton.cs");
        var commandSlice = File.ReadAllText(Path.Combine(CommandTemplateRoot(repository), "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"));
        commandSlice.ShouldContain("#elif (ResponseIsNone)\n// Returns whether it changed AggregateName, which only its tests read: there is no row to miss, so the endpoint answers 204 either way.\n"
            + "public sealed record CommandNameCommand : ICommand<bool>;");
        commandSlice.ShouldContain("            + \"db.Set<AggregateName>().SingleOrDefaultAsync(aggregate => aggregate.Id == AggregateName.SingletonId, cancellationToken), \"");
        commandSlice.ShouldContain("#elif (ResponseIsFixedStatus && ParametersIsNone)\n        group.MapPost(\"/command-route\", async Task<FixedResultType> (IMediator mediator, CancellationToken cancellationToken) =>");
        var commandTests = File.ReadAllText(Path.Combine(CommandTemplateRoot(repository), "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        commandTests.ShouldContain("        response.StatusCode.ShouldBe(\n#if (ResponseIsAlwaysAccepted)\n            HttpStatusCode.Accepted,\n#elif (ResponseIsNone)\n            HttpStatusCode.NoContent,\n#else\n            HttpStatusCode.OK,\n#endif");
    }

    // PB-157: --result file serves the content of a DTO (Tag, ContentType, Content) under its tag, answers 304 to a request that holds
    // it, and gives its content type to the OpenAPI document. --result stream returns the FileStreamDto of Shared/Messaging, whose
    // function the endpoint runs after the pipeline, so that no row is read before the response is written. Brenier 35, 47 and 64.
    [Fact]
    public void Query_item_template_serves_a_file_under_its_tag_and_streams_a_file_written_after_its_pipeline()
    {
        var repository = FindRepositoryRoot();
        var root = QueryTemplateRoot(repository);
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var postActions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();

        symbols.GetProperty("ResultIsFile").GetProperty("value").GetString().ShouldBe("(Result == \"file\")");
        symbols.GetProperty("ResultIsStream").GetProperty("value").GetString().ShouldBe("(Result == \"stream\")");
        symbols.GetProperty("RouteHidesId").GetProperty("value").GetString().ShouldBe("((ReadsById || ResultIsFile) && RouteNamesId)");
        symbols.GetProperty("DtoOfStream").GetProperty("value").GetString().ShouldBe("(ResultIsStream && DtoIsGiven)");
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseDtoOfStream").GetProperty("manualInstructions")[0]
            .GetProperty("text").GetString().ShouldBe("error: --result stream returns the FileStreamDto of Shared/Messaging, whose function writes the file, and no DTO of the slice: leave --dto out. Nothing was created.");
        var registrations = postActions.Single(action => action.GetProperty("id").GetString() == "registerSlice").GetProperty("manualInstructions")
            .EnumerateArray().ToDictionary(instruction => instruction.GetProperty("condition").GetString()!, instruction => instruction.GetProperty("text").GetString()!);
        registrations["(ReadsById || ResultIsFile || (ComputedNotFound && !ResultTakesFilters))"].ShouldContain(".AddScoped<IRequestHandler<QueryNameQuery, ResultDtoName?>, QueryNameHandler>()");
        registrations["(ResultIsStream && ResultTakesFilters)"].ShouldContain(".AddScoped<IRequestHandler<QueryNameQuery, FileStreamDto>, QueryNameHandler>()\n            .AddScoped<IValidator<QueryNameQuery>, QueryNameValidator>()");
        registrations["(ResultIsStream && !ResultTakesFilters)"].ShouldContain(".AddScoped<IRequestHandler<QueryNameQuery, FileStreamDto>, QueryNameHandler>()\n3.");

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"));
        slice.ShouldContain("public sealed record ResultDtoName(string Tag, string ContentType, Stream Content);");
        slice.ShouldContain("return TypedResults.Stream(file.Content, file.ContentType, entityTag: new EntityTagHeaderValue($\"\\\"{file.Tag}\\\"\"));");
        slice.ShouldContain("            .Produces(StatusCodes.Status200OK, typeof(Stream), \"application/octet-stream\")\n            .Produces(StatusCodes.Status304NotModified);");
        Regex.Matches(slice, @"return TypedResults\.Stream\(output => file\.WriteAsync\(output, cancellationToken\), file\.ContentType, file\.FileName\);").Count.ShouldBe(4);
        slice.ShouldContain("        Task.FromResult(new FileStreamDto(\"query-file-name.csv\", \"text/csv\", async (output, writeCancellation) =>");
        slice.ShouldContain(".AsAsyncEnumerable();");
        var dto = File.ReadAllText(Path.Combine(TemplateRoot(repository), "src", "MyApp", "Shared", "Messaging", "FileStreamDto.cs"));
        dto.ShouldContain("public sealed record FileStreamDto(string FileName, string ContentType, Func<Stream, CancellationToken, Task> WriteAsync);");

        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "QueryName", "QueryNameTests.cs"));
        foreach (var test in new[]
        {
            "Serves_the_file_of_a_stored_aggregate_under_its_tag", "Answers_304_to_a_request_that_holds_its_tag", "Gives_the_content_type_of_its_file_to_the_OpenAPI_document",
            "Writes_its_file_with_its_headers", "Reads_no_row_before_the_endpoint_writes_the_file",
        })
            tests.ShouldContain($"    public async Task {test}()");
        tests.ShouldContain("HttpStatusCode.NotModified");
    }

    // PB-157: --result computed answers its null DTO with 404 under --not-found, and binds its query from the JSON body of a POST under
    // --method POST, with its validator and outside any transaction. --can <Policy> adds Can<Policy> to the DTO, filled by the endpoint
    // through IAuthorizationService. --aggregate <Module>.<Aggregate> reads the aggregate of another module. Brenier 8, 38, 51 and 56.
    [Fact]
    public void Query_item_template_computes_a_dto_by_POST_or_404_tells_what_the_client_may_do_and_reads_the_aggregate_of_another_module()
    {
        var root = QueryTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var postActions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        string Refusal(string id) => postActions.Single(action => action.GetProperty("id").GetString() == id).GetProperty("manualInstructions")[0].GetProperty("text").GetString()!;

        foreach (var (symbol, value) in new[]
        {
            ("ReadsBody", "(Result == \"computed\" && MethodIsPost)"), ("ComputedNotFound", "(Result == \"computed\" && NotFound)"),
            ("NotFoundIsMisplaced", "(NotFound && Result != \"computed\")"), ("BodyWithoutParameters", "(ReadsBody && !ParametersIsGiven)"),
            ("BodyRouteParameter", "(ReadsBody && RouteHasParameters)"),
            ("CanIsMisplaced", "(CanIsGiven && (ResultIsMany || ResultIsFiltered || ResultIsComputedMany || ResultIsFile || ResultIsStream))"),
        })
            symbols.GetProperty(symbol).GetProperty("value").GetString().ShouldBe(value);
        host.RootElement.GetProperty("symbolInfo").GetProperty("NotFound").GetProperty("longName").GetString().ShouldBe("not-found");
        host.RootElement.GetProperty("symbolInfo").GetProperty("Can").GetProperty("longName").GetString().ShouldBe("can");
        Refusal("refuseCommandMethod").ShouldStartWith("error: --method 'HttpMethodName' is not GET: a query only reads and answers GET, or POST with --result computed");
        Refusal("refuseMisplacedNotFound").ShouldStartWith("error: --not-found answers 404 to the null DTO of --result computed");
        Refusal("refuseBodyRouteParameter").ShouldStartWith("error: --method POST reads every parameter of the query from the JSON body of the request");

        // The policy: a name written as a string, or a constant of the application written as is, the property named after its last name.
        Evaluated(symbols, "CanWith", new Dictionary<string, string> { ["CanOrUnbound"] = "AdminKey" })
            .ShouldBe(" with { CanAdminKey = (await authorization.AuthorizeAsync(user, \"AdminKey\")).Succeeded }");
        Evaluated(symbols, "CanWith", new Dictionary<string, string> { ["CanOrUnbound"] = "Policies.CustomersWrite" })
            .ShouldBe(" with { CanCustomersWrite = (await authorization.AuthorizeAsync(user, Policies.CustomersWrite)).Succeeded }");
        Evaluated(symbols, "CanWith", new Dictionary<string, string> { ["CanOrUnbound"] = "" }).ShouldBe("");
        // [FromServices]: an application that registers no authorization fails on this endpoint alone, never on the inference of a body.
        Evaluated(symbols, "CanParameters", new Dictionary<string, string> { ["CanOrUnbound"] = "AdminKey" })
            .ShouldBe("ClaimsPrincipal user, [FromServices] IAuthorizationService authorization, ");
        Evaluated(symbols, "CanDtoMembers", new Dictionary<string, string> { ["CanMembersProbe"] = "single|Policies.CustomersWrite" })
            .ShouldContain("    public bool CanCustomersWrite { get; init; }\n}");
        Evaluated(symbols, "CanDtoMembers", new Dictionary<string, string> { ["CanMembersProbe"] = "page|AdminKey" }).ShouldBe(";");
        Evaluated(symbols, "CanPageMembers", new Dictionary<string, string> { ["CanMembersProbe"] = "page|AdminKey" }).ShouldContain("    public bool CanAdminKey { get; init; }");

        // The aggregate of another module: its type and the module of its namespace, the module of the slice otherwise.
        Matches(symbols, "AggregateIsPascalCase", "Team.TeamMember").ShouldBeTrue();
        Matches(symbols, "AggregateIsPascalCase", "Team.teamMember").ShouldBeFalse();
        Evaluated(symbols, "AggregateType", new Dictionary<string, string> { ["AggregateOrEmpty"] = "Team.TeamMember" }).ShouldBe("TeamMember");
        Evaluated(symbols, "AggregateOwner", new Dictionary<string, string> { ["Module"] = "Auth", ["AggregateOrEmpty"] = "Team.TeamMember" }).ShouldBe("Team");
        Evaluated(symbols, "AggregateOwner", new Dictionary<string, string> { ["Module"] = "Auth", ["AggregateOrEmpty"] = "Session" }).ShouldBe("Auth");

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"));
        slice.ShouldContain("using MyApp.Domain.OwnerOfAggregate;");
        slice.ShouldContain("#elif (ReadsBody && RequireIsGiven)\n        group.MapPost(\"/query-route\", async (QueryNameQuery query, CanParametersIMediator mediator, CancellationToken cancellationToken) =>");
        slice.ShouldContain("#elif (ComputedNotFound)\n        group.MapGet(\"/query-route\", async Task<Results<Ok<ResultDtoName>, NotFound>> (CanParametersIMediator mediator, CancellationToken cancellationToken) =>");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "QueryName", "QueryNameTests.cs"));
        tests.ShouldContain("    public async Task Returns_404_when_it_computes_no_dto()");
        tests.ShouldContain("    public async Task Tells_each_client_whether_it_satisfies_the_policy_of_CanPropertyName()");
        tests.ShouldContain("        allowed.ShouldNotBeNull().CanPropertyName.ShouldBeTrue();\n        other.ShouldNotBeNull().CanPropertyName.ShouldBeFalse();");
        tests.ShouldContain("PostAsJsonAsync(Route, new QueryNameQuery(ParameterValues), TestContext.Current.CancellationToken)");
    }

    // PB-157: the type file of --parameters, such as Logo:file, the only field of the command: a byte[]? in the command, an IFormFile?
    // that the endpoint reads from a body in multipart/form-data up to one byte past the limit that the validator checks. Its tests send
    // a MultipartFormDataContent: 200, 400 beyond the limit, 400 without the file. Brenier 34.
    [Fact]
    public void Command_item_template_receives_a_file_in_multipart_form_data_up_to_the_limit_of_its_validator()
    {
        var root = CommandTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");
        var postActions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();

        symbols.GetProperty("Parameters").GetProperty("description").GetString()!.ShouldContain("or the type file for a file that the command receives as a byte[], such as Logo:file, its only field");
        Matches(symbols, "ParameterTypesAreKnown", "Logo:file").ShouldBeTrue();
        Matches(symbols, "ReceivesFile", "Logo:file?").ShouldBeTrue();
        Matches(symbols, "ReceivesFile", "Logo:file,Name:string").ShouldBeFalse();
        Matches(symbols, "ParametersHoldFile", "Name:string,Logo:file").ShouldBeTrue();
        var required = new Dictionary<string, string> { ["Parameters"] = "Logo:file", ["SliceRoute"] = "logo" };
        var optional = new Dictionary<string, string> { ["Parameters"] = "Logo:file?", ["SliceRoute"] = "logo" };
        Evaluated(symbols, "ParameterTypesAreKnown", required).ShouldBe("true");
        Evaluated(symbols, "ParameterDeclarations", required).ShouldBe("byte[]? Logo");
        Evaluated(symbols, "ParameterValues", required).ShouldBe("new byte[] { 1, 2, 3 }");
        Evaluated(symbols, "ParameterRules", required).ShouldContain("RuleFor(command => command.Logo).NotEmpty();");
        Evaluated(symbols, "ParameterRules", required)
            .ShouldContain("RuleFor(command => command.Logo).Must(file => file is null || file.Length <= MaxFileBytes)");
        Evaluated(symbols, "ParameterRules", optional).ShouldNotContain("NotEmpty");
        Evaluated(symbols, "FileFormName", required).ShouldBe("logo");
        Evaluated(symbols, "CommandBodyParameter", new Dictionary<string, string> { ["FileFormName"] = "logo", ["name"] = "ReplaceLogo" }).ShouldBe("IFormFile? logo");
        Evaluated(symbols, "CommandBodyParameter", new Dictionary<string, string> { ["FileFormName"] = "", ["name"] = "ReplaceLogo" }).ShouldBe("ReplaceLogoCommand command");
        Evaluated(symbols, "SentCommand", new Dictionary<string, string> { ["FileFormName"] = "logo", ["name"] = "ReplaceLogo" })
            .ShouldBe("new ReplaceLogoCommand(await ReadFileAsync(logo, cancellationToken))");
        Evaluated(symbols, "FileEndpointChain", new Dictionary<string, string> { ["FileFormName"] = "logo" }).ShouldBe("\n            .DisableAntiforgery()");
        Evaluated(symbols, "FileEndpointChain", new Dictionary<string, string> { ["FileFormName"] = "" }).ShouldBe("");
        symbols.GetProperty("FileIsNotAlone").GetProperty("value").GetString()!.ShouldContain("ParametersHoldFile && (!ReceivesFile || RouteHasParameters)");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("!FileIsNotAlone && !FileWithoutEndpoint");
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseFileWithOtherFields").GetProperty("manualInstructions")[0]
            .GetProperty("text").GetString()!.ShouldStartWith("error: --parameters 'ParametersText' gives a field the type file, which the command receives alone");
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseFileWithoutEndpoint").GetProperty("condition").GetString().ShouldBe("(FileWithoutEndpoint)");

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "CommandName", "CommandName.cs"));
        Regex.Matches(slice, @"\(CommandBodyParameter, IMediator mediator, CancellationToken cancellationToken\)").Count.ShouldBe(7);
        slice.ShouldContain("    internal const int MaxFileBytes = 1024 * 1024;");
        slice.ShouldContain("        var content = new byte[Math.Min(file.Length, CommandNameValidator.MaxFileBytes + 1L)];");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "CommandName", "CommandNameTests.cs"));
        tests.ShouldContain("    public async Task Rejects_a_file_beyond_its_limit_with_a_validation_problem_before_its_handler()");
        tests.ShouldContain("        var response = await app.CreateClient().PostAsync(Route, FormWith(null), TestContext.Current.CancellationToken);");
        tests.ShouldContain("    private static MultipartFormDataContent FormWith(byte[]? content)");
        File.ReadAllText(Path.Combine(root, "tests", "MyApp.Tests", "Features", "ModuleName", "CommandName", "CommandNameValidatorTests.cs"))
            .ShouldContain("    public async Task Refuses_a_file_beyond_its_limit()");
    }

    // Every handler reads the aggregate without tracking, and projects it to the DTO of the slice or, for a summary, its group (HS006).
    [Fact]
    public void Query_item_template_reads_its_aggregate_without_tracking_in_every_result()
    {
        var slice = File.ReadAllText(
            Path.Combine(QueryTemplateRoot(FindRepositoryRoot()), "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"));

        Regex.Matches(slice, @"db\.Set<AggregateName>\(\)\s+\.AsNoTracking\(\)").Count.ShouldBe(8);
        Regex.Matches(slice, @"\.Select\(aggregate => new ResultDtoName\(").Count.ShouldBe(5);
        Regex.Matches(slice, @"\.Select\(group => new ResultDtoName\(group\.Count\(\)\)\)").Count.ShouldBe(1);
        slice.ShouldNotContain("AsTracking()");
        slice.ShouldNotContain("SaveChanges");
    }

    // Every refusal fails the generation, after excluding every file, and says that nothing was created.
    [Fact]
    public void Query_item_template_refuses_with_an_error_that_creates_nothing()
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(QueryTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var postActions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        var refusals = postActions.Where(action => action.GetProperty("id").GetString()!.StartsWith("refuse", StringComparison.Ordinal)).ToArray();

        refusals.Length.ShouldBe(31);
        refusals.ShouldAllBe(action => !action.GetProperty("continueOnError").GetBoolean());
        refusals.Select(action => action.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!)
            .ShouldAllBe(text => text.StartsWith("error: ") && text.EndsWith(" Nothing was created."));
        template.RootElement.GetProperty("sources")[0].GetProperty("modifiers")[0].GetProperty("condition").GetString().ShouldBe("(!Accepted)");
        // The lines to add, then, with --require, what its policy asks (PB-081), and with --can, what it asks (PB-157): nothing else is
        // printed.
        postActions.Where(action => !action.GetProperty("id").GetString()!.StartsWith("refuse", StringComparison.Ordinal))
            .Select(action => action.GetProperty("condition").GetString())
            .ShouldBe(["(Accepted)", "(Accepted && SendsPolicyClient && ModuleHasPolicy)", "(Accepted && RequireIsGiven)", "(Accepted && CanIsGiven)"]);
    }

    // PB-106: --result summary computes one nullable DTO on the aggregates that the filters of --parameters select, read as those of
    // --result filtered with the same validator and tests, and answers null with 404. Its handler groups them on a constant, so that
    // PostgreSQL computes the values in one query and returns no row when the filters select none. Its tests of the DTO and of the 404
    // run on a database of their own. --parameters is required with it (exit 105).
    [Fact]
    public void Query_item_template_computes_a_summary_on_the_aggregates_that_its_filters_select_and_answers_404_when_they_select_none()
    {
        var root = QueryTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");

        foreach (var (symbol, value) in new[]
        {
            ("ResultIsSummary", "(Result == \"summary\")"),
            ("ResultTakesFilters", "(ResultIsFiltered || ResultIsPage || ResultIsSummary || ReadsByKey || ((ResultIsComputed || ResultIsStream) && ParametersIsGiven))"),
            ("SummaryWithoutParameters", "(ResultIsSummary && !ParametersIsGiven)"),
            ("ParametersIsUnused", "(!ResultTakesFilters && ParametersIsGiven)"),
            ("ParametersIsMalformed", "(ResultTakesFilters && ParametersIsGiven && !ParametersIsWellFormed)"),
        })
            symbols.GetProperty(symbol).GetProperty("value").GetString().ShouldBe(value);
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("!SummaryWithoutParameters");
        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        var refusal = postActions.Single(action => action.GetProperty("id").GetString() == "refuseSummaryWithoutParameters");
        refusal.GetProperty("condition").GetString().ShouldBe("(SummaryWithoutParameters)");
        refusal.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!
            .ShouldStartWith("error: --result summary needs --parameters <Name>:<Type>[,<Name>:<Type>...]");
        var registration = postActions.Single(action => action.GetProperty("id").GetString() == "registerSlice")
            .GetProperty("manualInstructions").EnumerateArray()
            .Single(instruction => instruction.GetProperty("condition").GetString() == "(ResultIsSummary || ReadsByKey || (ComputedNotFound && ResultTakesFilters))")
            .GetProperty("text").GetString()!;
        registration.ShouldContain("using FluentValidation;\n");
        registration.ShouldContain("            .AddScoped<IRequestHandler<QueryNameQuery, ResultDtoName?>, QueryNameHandler>()\n"
            + "            .AddScoped<IValidator<QueryNameQuery>, QueryNameValidator>()\n");

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"));
        slice.ShouldContain("#if (ResultTakesFilters)\nusing FluentValidation;");
        slice.ShouldContain("#if ((ResultIsSingle && !ReadsSingleton) || ResultIsSummary || ResultIsFile || ComputedNotFound)\nusing Microsoft.AspNetCore.Http.HttpResults;");
        slice.ShouldContain("#elif (ResultIsSummary)\n// Computes one ResultDtoName on the AggregateName that its filters select: none selected is a null response, answered with 404.\n");
        slice.ShouldContain("public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<ResultDtoName?>;");
        slice.ShouldContain("public sealed record ResultDtoName(int Count)CanDtoMembers\n");
        slice.ShouldContain("internal sealed class QueryNameHandler(AppDbContext db) : IRequestHandler<QueryNameQuery, ResultDtoName?>\n{\n"
            + "    public Task<ResultDtoName?> Handle(QueryNameQuery query, CancellationToken cancellationToken) =>\n"
            + "        db.Set<AggregateName>()\n            .AsNoTracking()\n            // TODO(hardslice): keep the AggregateName that the filters of the query select, ");
        slice.ShouldContain("            .GroupBy(aggregate => 1)\n            .Select(group => new ResultDtoName(group.Count()))\n            .SingleOrDefaultAsync(cancellationToken);\n");
        // The computed query that answers 404 reads its filters as the summary does (PB-157).
        Regex.Matches(slice, @"async Task<Results<Ok<ResultDtoName>, NotFound>> \(\[AsParameters\] QueryNameQuery query, ").Count.ShouldBe(4);
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "QueryName", "QueryNameTests.cs"));
        tests.ShouldContain("#elif (ResultTakesFilters)\n#if (ReadsByKey)\n");
        tests.ShouldContain("#elif (ResultIsSummary)\n    // The values of the DTO count every AggregateName that the filters select");
        tests.ShouldContain("    public async Task Computes_its_dto_on_the_stored_aggregates_that_its_filters_select()\n    {\n"
            + "        await using var isolated = await database.CreateIsolatedAsync();\n        await StoreAggregateName(isolated);\n        await using var app = new AppFactory(isolated);\n");
        tests.ShouldContain("    public async Task Returns_404_when_its_filters_select_no_aggregate()\n    {\n"
            + "        await using var isolated = await database.CreateIsolatedAsync();\n        await using var app = new AppFactory(isolated);\n");
        tests.ShouldContain("    private static async Task<Guid> StoreAggregateName(IsolatedDatabase isolated)\n    {\n        await using var db = isolated.CreateDbContext();\n");
    }

    // PB-116: --result computed computes one DTO from the services of the module and the domain, without stored aggregate: it refuses
    // --aggregate, which the other results require, takes --parameters as optional filters, read and tested as those of --result
    // filtered, and answers Ok only. Its handler throws with TODO(hardslice): until it receives the services that it reads.
    [Fact]
    public void Query_item_template_computes_a_dto_from_the_services_of_its_module_without_aggregate()
    {
        var root = QueryTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");

        foreach (var (symbol, value) in new[]
        {
            ("ResultIsComputed", "(Result == \"computed\" || Result == \"computed-many\")"),
            ("AggregateIsMissing", "(!ResultIsComputed && !AggregateIsGiven)"),
            ("AggregateIsUnused", "(ResultIsComputed && AggregateIsGiven)"),
            ("EndpointTakesQuery", "(ResultIsFiltered || ResultIsPage || (ResultIsComputed && ResultTakesFilters))"),
            ("ComputedWithoutFilters", "(ResultIsComputed && !ResultTakesFilters)"),
        })
            symbols.GetProperty(symbol).GetProperty("value").GetString().ShouldBe(value);
        Matches(symbols, "AggregateIsGiven", "").ShouldBeFalse();
        Matches(symbols, "AggregateIsGiven", "Booking").ShouldBeTrue();
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!
            .ShouldContain("!AggregateIsMissing && !AggregateIsUnused && (!AggregateIsGiven || AggregateIsPascalCase)");
        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        string Refusal(string id, string condition)
        {
            var action = postActions.Single(action => action.GetProperty("id").GetString() == id);
            action.GetProperty("condition").GetString().ShouldBe(condition);
            return action.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!;
        }
        Refusal("refuseMissingAggregate", "(AggregateIsMissing)").ShouldStartWith("error: --aggregate is required: ");
        Refusal("refuseAggregateOfComputed", "(AggregateIsUnused)").ShouldStartWith("error: --result computed reads no stored aggregate: ");
        Refusal("refuseInvalidAggregate", "(AggregateIsGiven && !AggregateIsPascalCase)").ShouldStartWith("error: --aggregate 'AggregateOrEmptyShown' is not PascalCase");
        var registrations = postActions.Single(action => action.GetProperty("id").GetString() == "registerSlice")
            .GetProperty("manualInstructions").EnumerateArray()
            .ToDictionary(instruction => instruction.GetProperty("condition").GetString()!, instruction => instruction.GetProperty("text").GetString()!);
        registrations["(ResultIsComputed && !ResultIsComputedMany && ResultTakesFilters && !NotFound)"].ShouldContain(
            "            .AddScoped<IRequestHandler<QueryNameQuery, ResultDtoName>, QueryNameHandler>()\n            .AddScoped<IValidator<QueryNameQuery>, QueryNameValidator>()\n");
        registrations["(ComputedWithoutFilters && !ResultIsComputedMany && !NotFound)"].ShouldContain("            .AddScoped<IRequestHandler<QueryNameQuery, ResultDtoName>, QueryNameHandler>()\n3.");
        registrations["(ComputedWithoutFilters && !ResultIsComputedMany && !NotFound)"].ShouldNotContain("FluentValidation");

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"));
        slice.ShouldContain("#if (!ResultIsComputed)\nusing Microsoft.EntityFrameworkCore;\n");
        slice.ShouldContain("public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<ResultDtoName>;");
        slice.ShouldContain("public sealed record QueryNameQuery : IQuery<ResultDtoName>;");
        slice.ShouldContain("internal sealed class QueryNameHandler : IRequestHandler<QueryNameQuery, ResultDtoName>\n{\n"
            + "    public Task<ResultDtoName> Handle(QueryNameQuery query, CancellationToken cancellationToken) =>\n"
            + "        throw new NotImplementedException(\n            \"TODO(hardslice): receive by the constructor of QueryNameHandler the services of module ModuleName");
        slice.ShouldContain("#elif (EndpointTakesQuery)\n        group.MapGet");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "QueryName", "QueryNameTests.cs"));
        tests.ShouldContain("#elif (ResultIsComputed)\n    [Fact]\n#if (ResultIsComputedMany)\n    public async Task Computes_its_dtos_from_its_filters()\n"
            + "#else\n    public async Task Computes_its_dto_from_its_filters()\n#endif\n");
        tests.ShouldContain("#elif (ResultIsComputed)\n    [Fact]\n#if (ResultIsComputedMany)\n    public async Task Computes_its_dtos()\n"
            + "#else\n    public async Task Computes_its_dto()\n#endif\n");
        tests.ShouldContain("#if (!ResultIsComputed)\n\n#if (ResultIsSummary || ResultIsPage || ReadsSingleton)\n    // Stores, outside the application,");
    }

    // PB-122: --result computed-many computes the list of the DTOs from the services of the module and the domain, without stored
    // aggregate, as --result computed computes one: it refuses --aggregate with a message of its own, takes --parameters as optional
    // filters, and its endpoint answers Ok<IReadOnlyList<Dto>> only, --dto naming each element. Its handler throws with
    // TODO(hardslice): until it receives the services that it reads, and its tests read the list.
    [Fact]
    public void Query_item_template_computes_a_list_of_dtos_from_the_services_of_its_module_without_aggregate()
    {
        var root = QueryTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");

        symbols.GetProperty("ResultIsComputedMany").GetProperty("value").GetString().ShouldBe("(Result == \"computed-many\")");
        symbols.GetProperty("ResultIsComputed").GetProperty("value").GetString()!.ShouldContain("Result == \"computed-many\"");
        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        var refusal = postActions.Single(action => action.GetProperty("id").GetString() == "refuseAggregateOfComputed");
        refusal.GetProperty("condition").GetString().ShouldBe("(AggregateIsUnused)");
        var messages = refusal.GetProperty("manualInstructions").EnumerateArray()
            .ToDictionary(instruction => instruction.GetProperty("condition").GetString()!, instruction => instruction.GetProperty("text").GetString()!);
        messages.Keys.ShouldBe(["(!ResultIsComputedMany)", "(ResultIsComputedMany)"]);
        messages["(!ResultIsComputedMany)"].ShouldStartWith("error: --result computed reads no stored aggregate: ");
        messages["(ResultIsComputedMany)"].ShouldStartWith("error: --result computed-many reads no stored aggregate: its handler computes the list of the DTOs");
        messages["(ResultIsComputedMany)"].ShouldEndWith(" Nothing was created.");
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseMissingAggregate")
            .GetProperty("manualInstructions")[0].GetProperty("text").GetString()!.ShouldContain("or --result computed-many for a list of DTOs");
        var registrations = postActions.Single(action => action.GetProperty("id").GetString() == "registerSlice")
            .GetProperty("manualInstructions").EnumerateArray()
            .ToDictionary(instruction => instruction.GetProperty("condition").GetString()!, instruction => instruction.GetProperty("text").GetString()!);
        registrations["(ResultIsComputedMany && ResultTakesFilters)"].ShouldContain(
            "            .AddScoped<IRequestHandler<QueryNameQuery, IReadOnlyList<ResultDtoName>>, QueryNameHandler>()\n            .AddScoped<IValidator<QueryNameQuery>, QueryNameValidator>()\n");
        registrations["(ComputedWithoutFilters && ResultIsComputedMany)"].ShouldContain(
            "            .AddScoped<IRequestHandler<QueryNameQuery, IReadOnlyList<ResultDtoName>>, QueryNameHandler>()\n3.");
        registrations["(ComputedWithoutFilters && ResultIsComputedMany)"].ShouldNotContain("FluentValidation");

        var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "QueryName", "QueryName.cs"));
        // The branches of the list come first: ResultIsComputed holds for both.
        slice.ShouldContain("#elif (ResultIsComputedMany && ResultTakesFilters)\n// Computes the list of the ResultDtoName from its filters, without stored aggregate.");
        slice.ShouldContain("public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<IReadOnlyList<ResultDtoName>>;\n#elif (ResultIsComputedMany)\n");
        slice.ShouldContain("public sealed record QueryNameQuery : IQuery<IReadOnlyList<ResultDtoName>>;\n#elif (ComputedNotFound && ResultTakesFilters)\n");
        slice.ShouldContain("#elif (ResultIsComputedMany)\n// One element of the list.");
        slice.ShouldContain("#if (ResultIsComputedMany)\n// Computes the list of the DTOs from the services of module ModuleName");
        slice.ShouldContain("internal sealed class QueryNameHandler : IRequestHandler<QueryNameQuery, IReadOnlyList<ResultDtoName>>\n{\n"
            + "    public Task<IReadOnlyList<ResultDtoName>> Handle(QueryNameQuery query, CancellationToken cancellationToken) =>\n"
            + "        throw new NotImplementedException(\n            \"TODO(hardslice): receive by the constructor of QueryNameHandler the services of module ModuleName");
        slice.ShouldNotContain("AppDbContext db) : IRequestHandler<QueryNameQuery, IReadOnlyList<ResultDtoName>>\n{\n    public Task<");
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", "QueryName", "QueryNameTests.cs"));
        Regex.Matches(tests, @"#if \(ResultIsComputedMany\)\n        var dtos = await response\.Content\.ReadFromJsonAsync<ResultDtoName\[\]>\(TestContext\.Current\.CancellationToken\);\n"
            + @"        dtos\.ShouldNotBeNull\(\);\n        Assert\.Fail\(""TODO\(hardslice\): assert each ResultDtoName of the list that the handler computes").Count.ShouldBe(2);
    }

    // PB-116: an empty --route is refused by both slice templates, where it fell back to the name of the slice: --route / maps the
    // group. --dto names the DTO of a query in PascalCase.
    [Fact]
    public void Slice_item_templates_refuse_an_empty_route_and_a_query_an_invalid_dto()
    {
        var repository = FindRepositoryRoot();
        foreach (var root in new[] { CommandTemplateRoot(repository), QueryTemplateRoot(repository) })
        {
            using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
            var symbols = template.RootElement.GetProperty("symbols");
            symbols.GetProperty("RouteIsEmpty").GetProperty("value").GetString().ShouldBe("(Route == \"\")");
            var refusal = template.RootElement.GetProperty("postActions").EnumerateArray()
                .Single(action => action.GetProperty("id").GetString() == "refuseEmptyRoute");
            refusal.GetProperty("condition").GetString().ShouldBe("(RouteIsEmpty)");
            refusal.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!.ShouldStartWith("error: --route is empty: pass / for the group of the module itself");
        }

        using var query = JsonDocument.Parse(File.ReadAllText(Path.Combine(QueryTemplateRoot(repository), ".template.config", "template.json")));
        var querySymbols = query.RootElement.GetProperty("symbols");
        foreach (var (value, accepted) in new[] { ("SourceDto", true), ("Source", true), ("source-dto", false), ("sourceDto", false) })
            Matches(querySymbols, "DtoIsPascalCase", value).ShouldBe(accepted);
        querySymbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("(!DtoIsGiven || DtoIsPascalCase)");
        query.RootElement.GetProperty("postActions").EnumerateArray()
            .Single(action => action.GetProperty("id").GetString() == "refuseInvalidDto")
            .GetProperty("condition").GetString().ShouldBe("(DtoIsGiven && !DtoIsPascalCase)");
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(QueryTemplateRoot(repository), ".template.config", "dotnetcli.host.json")));
        host.RootElement.GetProperty("symbolInfo").GetProperty("Dto").GetProperty("longName").GetString().ShouldBe("dto");
    }

    // hardslice-module generates the contract of the module alone. dotnet new creates no empty folder and never deletes a file: a
    // .gitkeep in the folder of its domain or in a test folder would stay next to the files of the templates that fill it (PB-073).
    [Fact]
    public void Module_item_template_generates_the_contract_of_the_module_only()
    {
        var root = ModuleTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;

        Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ShouldBe(ModuleTemplateFiles.Order(StringComparer.Ordinal));
        config.GetProperty("shortName").GetString().ShouldBe("hardslice-module");
        config.GetProperty("tags").GetProperty("type").GetString().ShouldBe("item");
        config.GetProperty("sourceName").GetString().ShouldBe("ModuleName");
        var symbols = config.GetProperty("symbols");
        var application = symbols.GetProperty("AppName");
        application.GetProperty("type").GetString().ShouldBe("bind");
        application.GetProperty("binding").GetString().ShouldBe("msbuild:RootNamespace");
        application.GetProperty("replaces").GetString().ShouldBe("MyApp");
        // The route of the group has no default value: the name of the module in kebab-case replaces it.
        symbols.GetProperty("Route").TryGetProperty("defaultValue", out _).ShouldBeFalse();
        // PB-152: the prefix of routes.prefix in hardslice.json, bound as the application, comes before the route of the group.
        symbols.GetProperty("RoutePrefix").GetProperty("binding").GetString().ShouldBe("msbuild:HardSliceRoutePrefix");
        symbols.GetProperty("FullRoute").GetProperty("replaces").GetString().ShouldBe("module-route");
        symbols.GetProperty("GroupRoute").TryGetProperty("replaces", out _).ShouldBeFalse();
    }

    // The contract has the shape of BookingsModule: registration and mapping on one group, which the lines of the slice templates complete.
    [Fact]
    public void Module_item_template_registers_and_maps_the_slices_on_one_group()
    {
        var contract = File.ReadAllLines(
            Path.Combine(ModuleTemplateRoot(FindRepositoryRoot()), "src", "MyApp", "Features", "ModuleName", "ModuleNameModule.cs"));

        contract.ShouldContain("namespace MyApp.Features.ModuleName;");
        contract.ShouldContain("public static class ModuleNameModule");
        contract.ShouldContain("    public static IServiceCollection AddModuleNameModule(this IServiceCollection services) =>");
        contract.ShouldContain("        services;");
        contract.ShouldContain("    public static IEndpointRouteBuilder MapModuleNameModule(this IEndpointRouteBuilder endpoints)");
        // PB-065: the route of the group is a constant of the contract, which the integration tests of the slice templates call under.
        contract.ShouldContain("    public const string Route = \"/module-route\";");
        contract.ShouldContain("        var group = endpoints.MapGroup(Route);");
        contract.ShouldContain("        return endpoints;");
        contract.ShouldNotContain(line => line.StartsWith("using ", StringComparison.Ordinal));
    }

    // Every refusal fails the generation, after excluding every file, and says that nothing was created.
    [Fact]
    public void Module_item_template_refuses_with_an_error_that_creates_nothing()
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(ModuleTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var postActions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        var refusals = postActions.Where(action => action.GetProperty("id").GetString()!.StartsWith("refuse", StringComparison.Ordinal)).ToArray();

        refusals.Length.ShouldBe(8);
        refusals.ShouldAllBe(action => !action.GetProperty("continueOnError").GetBoolean());
        refusals.Select(action => action.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!)
            .ShouldAllBe(text => text.StartsWith("error: ") && text.EndsWith(" Nothing was created."));
        template.RootElement.GetProperty("sources")[0].GetProperty("modifiers")[0].GetProperty("condition").GetString().ShouldBe("(!Accepted)");
        postActions.Single(action => action.GetProperty("id").GetString() == "registerModule").GetProperty("condition").GetString().ShouldBe("(Accepted)");
    }

    // hardslice-aggregate generates the root, its identifier, its mapping in the module and its unit tests, and nothing else: no migration.
    [Fact]
    public void Aggregate_item_template_generates_the_aggregate_its_identifier_its_mapping_and_its_unit_tests_only()
    {
        var root = AggregateTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;

        Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ShouldBe(AggregateTemplateFiles.Order(StringComparer.Ordinal));
        config.GetProperty("shortName").GetString().ShouldBe("hardslice-aggregate");
        config.GetProperty("tags").GetProperty("type").GetString().ShouldBe("item");
        config.GetProperty("sourceName").GetString().ShouldBe("AggregateName");
        var symbols = config.GetProperty("symbols");
        var application = symbols.GetProperty("AppName");
        application.GetProperty("type").GetString().ShouldBe("bind");
        application.GetProperty("binding").GetString().ShouldBe("msbuild:RootNamespace");
        application.GetProperty("replaces").GetString().ShouldBe("MyApp");
        symbols.GetProperty("Module").GetProperty("isRequired").GetBoolean().ShouldBeTrue();
        // The table has no default value: the name of the aggregate followed by s replaces it.
        symbols.GetProperty("Table").TryGetProperty("defaultValue", out _).ShouldBeFalse();
        symbols.GetProperty("TableOrDefault").GetProperty("replaces").GetString().ShouldBe("AggregateTable");
    }

    // The aggregate has the shape of Booking, which HS007, HS008, HS901 and HS902 accept, and its mapping the shape of BookingConfiguration.
    [Fact]
    public void Aggregate_item_template_encapsulates_its_state_and_maps_it_in_the_module()
    {
        var root = AggregateTemplateRoot(FindRepositoryRoot());
        var aggregate = File.ReadAllLines(Path.Combine(root, "src", "MyApp.Domain", "ModuleName", "AggregateName.cs"));
        var identifier = File.ReadAllLines(Path.Combine(root, "src", "MyApp.Domain", "ModuleName", "AggregateNameId.cs"));
        var configuration = File.ReadAllLines(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "AggregateNameConfiguration.cs"));

        aggregate.ShouldContain("namespace MyApp.Domain.ModuleName;");
        aggregate.ShouldContain("public sealed class AggregateName : IAggregateRoot");
        aggregate.ShouldContain("    private readonly List<IDomainEvent> _domainEvents = [];");
        aggregate.ShouldContain("    private AggregateName()");
        aggregate.ShouldContain("    public AggregateNameId Id { get; }");
        aggregate.ShouldContain("    public IReadOnlyList<IDomainEvent> DequeueDomainEvents()");
        aggregate.ShouldNotContain(line => line.Contains(" set;", StringComparison.Ordinal) || line.Contains(" init;", StringComparison.Ordinal));
        aggregate.ShouldNotContain(line => line.StartsWith("using ", StringComparison.Ordinal));
        identifier.ShouldContain("public readonly record struct AggregateNameId(Guid Value)");
        configuration.ShouldContain("namespace MyApp.Features.ModuleName;");
        configuration.ShouldContain("internal sealed class AggregateNameConfiguration : IEntityTypeConfiguration<AggregateName>");
        configuration.ShouldContain("        builder.ToTable(\"AggregateTable\");");
        configuration.ShouldContain("            .HasConversion(id => id.Value, value => new AggregateNameId(value))");
        configuration.ShouldContain("        builder.Ignore(aggregate => aggregate.DomainEvents);");
    }

    // Every refusal fails the generation, after excluding every file, and says that nothing was created; the last action prints the migration.
    [Fact]
    public void Aggregate_item_template_refuses_with_an_error_that_creates_nothing()
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AggregateTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var postActions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        var refusals = postActions.Where(action => action.GetProperty("id").GetString()!.StartsWith("refuse", StringComparison.Ordinal)).ToArray();

        refusals.Length.ShouldBe(8);
        refusals.ShouldAllBe(action => !action.GetProperty("continueOnError").GetBoolean());
        refusals.Select(action => action.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!)
            .ShouldAllBe(text => text.StartsWith("error: ") && text.EndsWith(" Nothing was created."));
        template.RootElement.GetProperty("sources")[0].GetProperty("modifiers")[0].GetProperty("condition").GetString().ShouldBe("(!Accepted)");
        postActions.Last().GetProperty("condition").GetString().ShouldBe("(Accepted)");
        postActions.Last().GetProperty("manualInstructions")[0].GetProperty("text").GetString()!
            .ShouldContain("dotnet ef migrations add AddAggregateTable --project src/MyApp --output-dir Shared/Persistence/Migrations");
    }

    // hardslice-event generates the event and, with --reaction, the reaction slice and its integration tests, at the paths of HS004 and HS018.
    [Fact]
    public void Event_item_template_generates_the_event_and_with_a_reaction_its_slice_and_its_integration_tests_only()
    {
        var root = EventTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;

        Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ShouldBe(EventTemplateFiles.Order(StringComparer.Ordinal));
        config.GetProperty("shortName").GetString().ShouldBe("hardslice-event");
        config.GetProperty("tags").GetProperty("type").GetString().ShouldBe("item");
        config.GetProperty("sourceName").GetString().ShouldBe("EventName");
        var symbols = config.GetProperty("symbols");
        var application = symbols.GetProperty("AppName");
        application.GetProperty("type").GetString().ShouldBe("bind");
        application.GetProperty("binding").GetString().ShouldBe("msbuild:RootNamespace");
        application.GetProperty("replaces").GetString().ShouldBe("MyApp");
        symbols.GetProperty("Module").GetProperty("isRequired").GetBoolean().ShouldBeTrue();
        // The reaction is optional: without it, only the event is created.
        symbols.GetProperty("Reaction").TryGetProperty("isRequired", out _).ShouldBeFalse();
        symbols.GetProperty("ReactionModuleName").GetProperty("replaces").GetString().ShouldBe("ReactionModule");
        symbols.GetProperty("ReactionSliceName").GetProperty("replaces").GetString().ShouldBe("ReactionSlice");
        var modifiers = config.GetProperty("sources")[0].GetProperty("modifiers");
        modifiers[1].GetProperty("condition").GetString().ShouldBe("(!HasReaction)");
        modifiers[1].GetProperty("exclude").EnumerateArray().Select(glob => glob.GetString()).ShouldBe(["src/MyApp/**/*", "tests/**/*"]);
    }

    // The event is a sealed record (HS009); the reaction holds its handler alone (HS004), internal (HS016), which reaches neither
    // IMediator nor SaveChanges, and its test calls it through the container that must register it.
    [Fact]
    public void Event_item_template_declares_a_record_and_a_reaction_that_stays_in_the_transaction()
    {
        var root = EventTemplateRoot(FindRepositoryRoot());
        var domainEvent = AfterCommitBranch(File.ReadAllText(Path.Combine(root, "src", "MyApp.Domain", "ModuleName", "Events", "EventName.cs")), afterCommit: false)
            .Split('\n');
        var reaction = AfterCommitBranch(
            File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ReactionModule", "ReactionSlice", "ReactionSlice.cs")), afterCommit: false).Split('\n');
        var test = AfterCommitBranch(File.ReadAllText(
            Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ReactionModule", "ReactionSlice", "ReactionSliceTests.cs")), afterCommit: false);

        domainEvent.ShouldContain("namespace MyApp.Domain.ModuleName.Events;");
        domainEvent.ShouldContain("public sealed record EventName(Guid Id) : IDomainEvent;");
        reaction.ShouldContain("namespace MyApp.Features.ReactionModule.ReactionSlice;");
        reaction.ShouldContain("internal sealed class ReactionSliceHandler : IDomainEventHandler<EventName>");
        reaction.Count(line => Regex.IsMatch(line, @"^(public|internal) ")).ShouldBe(1);
        reaction.ShouldNotContain(line => line.Contains("Endpoint", StringComparison.Ordinal) || line.Contains("IMediator ", StringComparison.Ordinal));
        string.Join('\n', reaction).ShouldContain("TODO(hardslice): implement ReactionSliceHandler through AppDbContext");
        test.ShouldContain("GetServices<IDomainEventHandler<EventName>>().OfType<ReactionSliceHandler>()");
        test.ShouldContain("Assert.Fail(\"TODO(hardslice): ");
    }

    // PB-143: with --after-commit, the event carries its stable name, the slice holds an after-commit handler alone (HS004),
    // internal (HS016), and its test replaces the port with a fake, sends the command, publishes the outbox, and reads the event
    // back from its message. Without --reaction, --after-commit is refused.
    [Fact]
    public void Event_item_template_generates_with_after_commit_an_effect_slice_and_its_test_and_refuses_it_without_a_reaction()
    {
        var root = EventTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var config = template.RootElement;
        var domainEvent = AfterCommitBranch(File.ReadAllText(Path.Combine(root, "src", "MyApp.Domain", "ModuleName", "Events", "EventName.cs")), afterCommit: true);
        var effect = Branch(AfterCommitBranch(
            File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ReactionModule", "ReactionSlice", "ReactionSlice.cs")), afterCommit: true), "PortIsNone", false);
        var test = Branch(AfterCommitBranch(File.ReadAllText(
            Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ReactionModule", "ReactionSlice", "ReactionSliceTests.cs")), afterCommit: true), "PortIsNone", false);

        host.RootElement.GetProperty("symbolInfo").GetProperty("AfterCommit").GetProperty("longName").GetString().ShouldBe("after-commit");
        var symbols = config.GetProperty("symbols");
        symbols.GetProperty("AfterCommit").GetProperty("datatype").GetString().ShouldBe("bool");
        symbols.GetProperty("AfterCommit").GetProperty("defaultValue").GetString().ShouldBe("false");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("(HasReaction || !AfterCommit)");
        symbols.GetProperty("EventStableName").GetProperty("replaces").GetString().ShouldBe("EventStableName");
        symbols.GetProperty("HandlerStableName").GetProperty("replaces").GetString().ShouldBe("HandlerStableName");
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
            File.ReadAllText(file).ShouldNotContain("DomainEventName", customMessage: file);
        // members.member-invited and members.send-invitation, once the casing generator lowers them.
        var inputs = new Dictionary<string, string> { ["name"] = "MemberInvited", ["Module"] = "MeetingRooms", ["Reaction"] = "Members/SendInvitation" };
        Evaluated(symbols, "EventStableWords", inputs).ShouldBe("Meeting-Rooms.Member-Invited");
        Evaluated(symbols, "HandlerStableWords", inputs).ShouldBe("Members.Send-Invitation");
        // The sourceName EventName would rewrite DomainEventName and AfterCommitRegistration.EventName: generated symbols write them.
        // Their fileRename lets applyFileRenamesToManualInstructions write them in the printed lines too, which replaces alone does not.
        Evaluated(symbols, "StableNameAttribute", inputs).ShouldBe("DomainEventName");
        Evaluated(symbols, "StableNameOfEvent", inputs).ShouldBe("EventName");
        foreach (var symbol in new[] { "StableNameAttribute", "StableNameOfEvent", "EventStableName", "HandlerStableName" })
            symbols.GetProperty(symbol).GetProperty("fileRename").GetString().ShouldBe(symbols.GetProperty(symbol).GetProperty("replaces").GetString());
        foreach (var stable in new[] { ("EventStableName", "EventStableWords"), ("HandlerStableName", "HandlerStableWords") })
        {
            symbols.GetProperty(stable.Item1).GetProperty("generator").GetString().ShouldBe("casing");
            symbols.GetProperty(stable.Item1).GetProperty("parameters").GetProperty("source").GetString().ShouldBe(stable.Item2);
            symbols.GetProperty(stable.Item1).GetProperty("parameters").GetProperty("toLower").GetBoolean().ShouldBeTrue();
        }

        domainEvent.ShouldContain("[DomainStableNameAttribute(\"EventStableName\")]\npublic sealed record EventName(Guid Id) : IDomainEvent;");
        AfterCommitBranch(File.ReadAllText(Path.Combine(root, "src", "MyApp.Domain", "ModuleName", "Events", "EventName.cs")), afterCommit: false)
            .ShouldNotContain("DomainStableNameAttribute");
        effect.ShouldContain("internal sealed class ReactionSliceHandler : IAfterCommitHandler<EventName>");
        effect.ShouldContain("public Task Handle(EventName domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken) =>");
        effect.Split('\n').Count(line => Regex.IsMatch(line, @"^(public|internal) ")).ShouldBe(1);
        effect.ShouldNotContain("IDomainEventHandler");
        effect.ShouldNotContain("IMediator ");
        effect.ShouldContain("TODO(hardslice): implement ReactionSliceHandler: inject the port of the effect");
        test.ShouldContain("ReplaceThePortOfTheEffect(services, effects)");
        test.ShouldContain("effects.Calls.ShouldBeEmpty(\"ReactionSliceHandler produced its effect before the publication of the outbox.\");");
        test.ShouldContain("await app.PublishOutboxAsync(TestContext.Current.CancellationToken)");
        test.ShouldContain("effect.Key.ShouldBe(published.Id, ");
        test.ShouldContain("published.HandlerName.ShouldBe(\"HandlerStableName\");");
        test.ShouldContain("registration.Read(registration.Write(domainEvent)).ShouldBe(domainEvent);");
        test.ShouldContain("Assert.Fail(\"TODO(hardslice): assert what the effect carries");
        test.ShouldNotContain("IDomainEventHandler");

        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        var refusal = postActions.Single(action => action.GetProperty("id").GetString() == "refuseAfterCommitWithoutReaction");
        refusal.GetProperty("condition").GetString().ShouldBe("(AfterCommit && !HasReaction)");
        refusal.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!.ShouldStartWith("error: --after-commit makes the slice of --reaction an effect slice");
        var instructions = postActions.Last().GetProperty("manualInstructions").EnumerateArray()
            .Where(instruction => instruction.GetProperty("condition").GetString()!.Contains("&& AfterCommit && !PortIsNone)", StringComparison.Ordinal))
            .Select(instruction => instruction.GetProperty("text").GetString()!)
            .ToArray();
        instructions.Length.ShouldBe(2);
        instructions.ShouldAllBe(text => text.Contains("\n            .AddAfterCommitHandler<EventName, ReactionSliceHandler>(\"HandlerStableName\")\n", StringComparison.Ordinal));
        instructions[0].ShouldContain("\n[DomainStableNameAttribute(\"EventStableName\")]\n");
        postActions.Last().GetProperty("manualInstructions").EnumerateArray()
            .Where(instruction => !instruction.GetProperty("condition").GetString()!.Contains("AfterCommit", StringComparison.Ordinal))
            .ShouldAllBe(instruction => instruction.GetProperty("condition").GetString() == "(!HasReaction)");
    }

    // The branch of a file of hardslice-event with or without --after-commit: the lines of the other branch of each '#if (AfterCommit)'
    // are dropped, the other directives are kept.
    private static string AfterCommitBranch(string source, bool afterCommit) => Branch(source, "AfterCommit", afterCommit);

    // The lines of <source> that the template keeps when the bool symbol <symbol> is <value>: those of each block #if (<symbol>), or
    // #if (!<symbol>), that it keeps, without its directives, and every line outside such a block.
    private static string Branch(string source, string symbol, bool value)
    {
        var kept = new List<string>();
        var depth = 0;
        int? branchDepth = null;
        var inBranch = false;
        foreach (var line in source.Split('\n'))
        {
            var directive = line.Trim();
            if ((directive == $"#if ({symbol})" || directive == $"#if (!{symbol})") && branchDepth is null)
            {
                depth++;
                branchDepth = depth;
                inBranch = directive == $"#if ({symbol})";
                continue;
            }

            if (directive.StartsWith("#if ", StringComparison.Ordinal))
                depth++;
            else if (directive == "#else" && depth == branchDepth)
            {
                inBranch = !inBranch;
                continue;
            }
            else if (directive == "#endif")
            {
                if (depth-- == branchDepth)
                {
                    branchDepth = null;
                    continue;
                }
            }

            if (branchDepth is null || inBranch == value)
                kept.Add(line);
        }

        return string.Join('\n', kept);
    }

    // PB-162: --after-commit --port none generates the effect slice of an effect idempotent by nature: its handler receives the
    // service of the effect as it is, and its test goes through the real effect and the outbox, without a fake port. Any other
    // value, or --port without --after-commit, is refused. Brenier 46.
    [Fact]
    public void Event_item_template_generates_with_port_none_an_effect_slice_tested_through_its_real_effect()
    {
        var root = EventTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var config = template.RootElement;
        var symbols = config.GetProperty("symbols");
        var effect = Branch(AfterCommitBranch(
            File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ReactionModule", "ReactionSlice", "ReactionSlice.cs")), afterCommit: true), "PortIsNone", true);
        var test = Branch(AfterCommitBranch(File.ReadAllText(
            Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ReactionModule", "ReactionSlice", "ReactionSliceTests.cs")), afterCommit: true), "PortIsNone", true);

        host.RootElement.GetProperty("symbolInfo").GetProperty("Port").GetProperty("longName").GetString().ShouldBe("port");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("(!HasPort || PortIsNone) && (AfterCommit || !HasPort)");
        foreach (var (port, none) in new[] { ("none", true), ("", false), ("None", false), ("IFileStore", false) })
            Matches(symbols, "PortIsNone", port).ShouldBe(none);

        effect.ShouldContain("internal sealed class ReactionSliceHandler : IAfterCommitHandler<EventName>");
        effect.Split('\n').Count(line => Regex.IsMatch(line, @"^(public|internal) ")).ShouldBe(1);
        effect.ShouldContain("The effect is idempotent by nature");
        effect.ShouldContain("TODO(hardslice): implement ReactionSliceHandler: inject the service of the effect");
        effect.ShouldNotContain("#if");
        test.ShouldNotContain("ReplaceThePortOfTheEffect");
        test.ShouldNotContain("RecordedEffects");
        test.ShouldNotContain("using System.Collections.Concurrent;");
        test.ShouldContain("(await HasTheEffectHappenedAsync(app)).ShouldBeFalse(\"ReactionSliceHandler produced its effect before the publication of the outbox.\");");
        test.ShouldContain("(await HasTheEffectHappenedAsync(app)).ShouldBeTrue(\"The publication of the outbox did not produce the effect of ReactionSliceHandler.\");");
        test.ShouldContain("(await app.PublishOutboxAsync(TestContext.Current.CancellationToken)).Published.ShouldBeEmpty();");
        test.ShouldContain("TODO(hardslice): read through the real service of the effect whether it happened");
        test.ShouldContain("registration.Read(registration.Write(domainEvent)).ShouldBe(domainEvent);");

        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseInvalidPort").GetProperty("condition").GetString().ShouldBe("(HasPort && !PortIsNone)");
        postActions.Single(action => action.GetProperty("id").GetString() == "refusePortWithoutAfterCommit").GetProperty("condition").GetString()
            .ShouldBe("(HasPort && PortIsNone && !AfterCommit)");
        var instructions = postActions.Last().GetProperty("manualInstructions").EnumerateArray()
            .Where(instruction => instruction.GetProperty("condition").GetString()!.Contains("&& AfterCommit && PortIsNone)", StringComparison.Ordinal))
            .Select(instruction => instruction.GetProperty("text").GetString()!)
            .ToArray();
        instructions.Length.ShouldBe(2);
        instructions.ShouldAllBe(text => text.Contains("The effect is idempotent by nature: inject the service of the effect in ReactionSliceHandler as it is", StringComparison.Ordinal)
            && !text.Contains("IExternalEffect", StringComparison.Ordinal));
    }

    // Every refusal fails the generation, after excluding every file, and says that nothing was created. A name that is not a past
    // fact only warns: HS019 is a suggestion. The last action prints the registration of the reaction, or how to raise the event.
    [Fact]
    public void Event_item_template_refuses_with_an_error_that_creates_nothing_and_warns_about_a_name_that_is_not_a_past_fact()
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(EventTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var postActions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        var refusals = postActions.Where(action => action.GetProperty("id").GetString()!.StartsWith("refuse", StringComparison.Ordinal)).ToArray();

        refusals.Length.ShouldBe(13);
        refusals.ShouldAllBe(action => !action.GetProperty("continueOnError").GetBoolean());
        refusals.Select(action => action.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!)
            .ShouldAllBe(text => text.StartsWith("error: ") && text.EndsWith(" Nothing was created."));
        template.RootElement.GetProperty("sources")[0].GetProperty("modifiers")[0].GetProperty("condition").GetString().ShouldBe("(!Accepted)");
        var warning = postActions.Single(action => action.GetProperty("id").GetString() == "warnNotPastFact");
        warning.GetProperty("condition").GetString().ShouldBe("(Accepted && !NameIsPastFact && !ReactionOnly)");
        warning.GetProperty("continueOnError").GetBoolean().ShouldBeTrue();
        warning.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!.ShouldStartWith("warning: EventName is not named as a past fact: HS019 ");
        postActions.Last().GetProperty("condition").GetString().ShouldBe("(Accepted)");
        postActions.Last().GetProperty("manualInstructions").EnumerateArray()
            .Select(instruction => instruction.GetProperty("text").GetString()!)
            .ShouldContain(text => text.Contains("\n            .AddScoped<IDomainEventHandler<EventName>, ReactionSliceHandler>()\n", StringComparison.Ordinal));
    }

    // PB-056: an aggregate named after its module, a namespace of the application or a type that its files import would not build
    // (CS0118, CS0104): the template refuses it. dotnet new evaluates regexMatch with System.Text.RegularExpressions, as here.
    [Theory]
    [InlineData("Rooms", "Acme.Booking", "/app/src/Acme.Booking/Features/Rooms/RoomsModule.cs", false)]
    [InlineData("Room", "Acme.Booking", "/app/src/Acme.Booking/Features/Rooms/RoomsModule.cs", true)]
    [InlineData("Domain", "Acme.Booking", "", false)]
    [InlineData("Shared", "Acme.Booking", "", false)]
    [InlineData("Acme", "Acme.Booking", "", false)]
    [InlineData("Booking", "Acme.Booking", "", false)]
    [InlineData("Task", "Acme.Booking", "", false)]
    [InlineData("Guid", "Acme.Booking", "", false)]
    [InlineData("WorkItem", "Acme.Booking", "", true)]
    [InlineData("Product", "Acme.Booking", "/app/src/Acme.Booking/Features/Catalog/CatalogModule.cs", true)]
    public void Aggregate_item_template_refuses_a_name_that_hides_a_module_a_namespace_or_an_imported_type(
        string name, string application, string moduleFiles, bool accepted)
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AggregateTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");

        var hidden = Matches(symbols, "NameIsModule", $"{name}|{moduleFiles}")
            || Matches(symbols, "NameIsNamespace", $"{name}|{application}")
            || Matches(symbols, "NameIsImportedType", name);

        hidden.ShouldBe(!accepted);
        symbols.GetProperty("NameIsFree").GetProperty("value").GetString().ShouldBe("(!NameIsModule && !NameIsNamespace && !NameIsImportedType)");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("NameIsFree");
    }

    // PB-066: hardslice-entity generates a child entity, its identifier, its mapping next to the mapping of its root, the converter
    // of the identifier of the root and its unit tests. It reads the mappings of the web project, and creates the converter only
    // while the module has none for that root.
    [Fact]
    public void Entity_item_template_generates_the_child_its_identifier_its_mapping_the_converter_of_its_root_and_its_unit_tests_only()
    {
        var root = EntityTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;

        Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ShouldBe(EntityTemplateFiles.Order(StringComparer.Ordinal));
        config.GetProperty("shortName").GetString().ShouldBe("hardslice-entity");
        config.GetProperty("tags").GetProperty("type").GetString().ShouldBe("item");
        config.GetProperty("sourceName").GetString().ShouldBe("EntityName");
        var symbols = config.GetProperty("symbols");
        symbols.GetProperty("AppName").GetProperty("binding").GetString().ShouldBe("msbuild:RootNamespace");
        symbols.GetProperty("MappingFiles").GetProperty("binding").GetString().ShouldBe("msbuild:HardSliceMappingFiles");
        symbols.GetProperty("Module").GetProperty("isRequired").GetBoolean().ShouldBeTrue();
        symbols.GetProperty("Aggregate").GetProperty("isRequired").GetBoolean().ShouldBeTrue();
        symbols.GetProperty("Aggregate").GetProperty("replaces").GetString().ShouldBe("AggregateName");
        var link = symbols.GetProperty("Link");
        link.GetProperty("defaultValue").GetString().ShouldBe("collection");
        link.GetProperty("choices").EnumerateArray().Select(choice => choice.GetProperty("choice").GetString()).ShouldBe(["collection", "id"]);
        symbols.GetProperty("TableOrDefault").GetProperty("replaces").GetString().ShouldBe("EntityTable");
        symbols.GetProperty("Collection").GetProperty("replaces").GetString().ShouldBe("EntityCollection");
        var modifiers = config.GetProperty("sources")[0].GetProperty("modifiers");
        modifiers[0].GetProperty("condition").GetString().ShouldBe("(!Accepted)");
        modifiers[1].GetProperty("condition").GetString().ShouldBe("(ConverterExists)");
        modifiers[1].GetProperty("exclude").EnumerateArray().Select(glob => glob.GetString())
            .ShouldBe(["src/MyApp/Features/ModuleName/AggregateNameIdConverter.cs"]);
        File.ReadAllText(Path.Combine(TemplateRoot(FindRepositoryRoot()), "Directory.Build.targets"))
            .ShouldContain("<HardSliceMappingFiles>");
    }

    // A child held by its root maps the collection of the root and the identifier of the root as a shadow property. A child of a
    // large collection holds that identifier, without navigation (HS008 knows no owner for it). Both store it with the converter.
    [Fact]
    public void Entity_item_template_maps_a_child_held_by_its_root_or_holding_the_identifier_of_its_root()
    {
        var root = EntityTemplateRoot(FindRepositoryRoot());
        var entity = File.ReadAllText(Path.Combine(root, "src", "MyApp.Domain", "ModuleName", "EntityName.cs"));
        var configuration = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "EntityNameConfiguration.cs"));
        var converter = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", "AggregateNameIdConverter.cs"));

        entity.ShouldContain("public sealed class EntityName : IEntity\n");
        entity.ShouldNotContain(" set;");
        entity.ShouldNotContain(" init;");
        entity.ShouldNotContain("AggregateName AggregateName");
        Branch(entity, linkIsId: true).ShouldContain("    public AggregateNameId AggregateNameId { get; }");
        Branch(entity, linkIsId: true).ShouldContain("    public static EntityName Create(AggregateNameId aggregateNameId) => new(EntityNameId.New(), aggregateNameId);");
        Branch(entity, linkIsId: false).ShouldContain("    public static EntityName Create() => new(EntityNameId.New());");
        Branch(entity, linkIsId: false).ShouldNotContain("AggregateNameId");
        configuration.ShouldContain("internal sealed class EntityNameConfiguration : IEntityTypeConfiguration<EntityName>");
        configuration.ShouldContain("        builder.ToTable(\"EntityTable\");");
        Branch(configuration, linkIsId: true).ShouldContain("builder.Property(entity => entity.AggregateNameId).HasConversion<AggregateNameIdConverter>();");
        Branch(configuration, linkIsId: true).ShouldContain("            .WithMany()\n            .HasForeignKey(entity => entity.AggregateNameId)");
        Branch(configuration, linkIsId: false).ShouldContain("builder.Property<AggregateNameId>(\"AggregateNameId\").HasConversion<AggregateNameIdConverter>();");
        Branch(configuration, linkIsId: false).ShouldContain("            .WithMany(\"EntityCollection\")\n            .HasForeignKey(\"AggregateNameId\")");
        converter.ShouldContain(
            "internal sealed class AggregateNameIdConverter() : ValueConverter<AggregateNameId, Guid>(id => id.Value, value => new AggregateNameId(value));");
    }

    // Every refusal fails the generation, after excluding every file, and says that nothing was created. The last two actions print
    // what to complete for each link, the collection to add to the root for a held child, and the migration.
    [Fact]
    public void Entity_item_template_refuses_with_an_error_that_creates_nothing()
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(EntityTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var postActions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        var refusals = postActions.Where(action => action.GetProperty("id").GetString()!.StartsWith("refuse", StringComparison.Ordinal)).ToArray();

        refusals.Length.ShouldBe(11);
        refusals.ShouldAllBe(action => !action.GetProperty("continueOnError").GetBoolean());
        refusals.Select(action => action.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!)
            .ShouldAllBe(text => text.StartsWith("error: ") && text.EndsWith(" Nothing was created."));
        var completions = postActions[^2..];
        completions.Select(action => action.GetProperty("condition").GetString()).ShouldBe(["(Accepted && !LinkIsId)", "(Accepted && LinkIsId)"]);
        var held = completions[0].GetProperty("manualInstructions")[0].GetProperty("text").GetString()!;
        held.ShouldContain("\nprivate readonly List<EntityName> _entityCollection = [];\npublic IReadOnlyList<EntityName> EntityCollection => _entityCollection.AsReadOnly();\n");
        completions[1].GetProperty("manualInstructions")[0].GetProperty("text").GetString()!.ShouldNotContain("_entityCollection");
        completions.ShouldAllBe(action => action.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!
            .Contains("dotnet ef migrations add AddEntityTable --project src/MyApp --output-dir Shared/Persistence/Migrations", StringComparison.Ordinal));
    }

    // The aggregate is known by its mapping in the folder of its module, a name already mapped there is refused, and the converter
    // of the root is created only while the module has none. dotnet new evaluates regexMatch with System.Text.RegularExpressions.
    [Theory]
    [InlineData("Schedule|ScheduleVersion|", false, false)]
    [InlineData("Schedule|ScheduleVersion|/app/src/A/Features/Schedule/ScheduleVersionConfiguration.cs;", true, false)]
    [InlineData("Schedule|ScheduleVersion|/app/src/A/Features/Schedule/StopConfiguration.cs;/app/src/A/Features/Schedule/ScheduleVersionConfiguration.cs;/app/src/A/Features/Schedule/ScheduleVersionIdConverter.cs", true, true)]
    [InlineData("Schedule|ScheduleVersion|C:\\app\\src\\A\\Features\\Schedule\\ScheduleVersionConfiguration.cs;C:\\app\\src\\A\\Features\\Schedule\\ScheduleVersionIdConverter.cs", true, true)]
    [InlineData("Schedule|ScheduleVersion|/app/src/A/Features/Realtime/ScheduleVersionConfiguration.cs;/app/src/A/Features/Realtime/ScheduleVersionIdConverter.cs", false, false)]
    [InlineData("Schedule|Version|/app/src/A/Features/Schedule/ScheduleVersionConfiguration.cs;/app/src/A/Features/Schedule/ScheduleVersionIdConverter.cs", false, false)]
    [InlineData("Schedule|ScheduleVersion|/app/src/A/Features/Schedule/Import/ScheduleVersionConfiguration.cs", false, false)]
    public void Entity_item_template_finds_the_aggregate_and_its_converter_in_the_mappings_of_its_module(string probe, bool aggregateExists, bool converterExists)
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(EntityTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var symbols = template.RootElement.GetProperty("symbols");

        Matches(symbols, "AggregateExists", probe).ShouldBe(aggregateExists);
        Matches(symbols, "ConverterExists", probe).ShouldBe(converterExists);
        Matches(symbols, "NameIsMapped", probe).ShouldBe(aggregateExists);
        symbols.GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("AggregateExists && TableIsValid && NameIsFree && !NameIsMapped");
    }

    // PB-107: hardslice-value-object generates a value object of the domain of a module and its unit tests, nothing else. It reads
    // the module files of the web project, and the source files of its domain and of its domain tests to refuse a name taken.
    [Fact]
    public void Value_object_item_template_generates_the_record_and_its_unit_tests_only()
    {
        var repositoryRoot = FindRepositoryRoot();
        var root = ValueObjectTemplateRoot(repositoryRoot);
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var config = template.RootElement;

        Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ShouldBe(ValueObjectTemplateFiles.Order(StringComparer.Ordinal));
        config.GetProperty("shortName").GetString().ShouldBe("hardslice-value-object");
        config.GetProperty("tags").GetProperty("type").GetString().ShouldBe("item");
        config.GetProperty("sourceName").GetString().ShouldBe("ValueObjectName");
        var symbols = config.GetProperty("symbols");
        symbols.GetProperty("AppName").GetProperty("binding").GetString().ShouldBe("msbuild:RootNamespace");
        symbols.GetProperty("ModuleFiles").GetProperty("binding").GetString().ShouldBe("msbuild:HardSliceModuleFiles");
        symbols.GetProperty("DomainFiles").GetProperty("binding").GetString().ShouldBe("msbuild:HardSliceDomainFiles");
        symbols.GetProperty("Module").GetProperty("isRequired").GetBoolean().ShouldBeTrue();
        symbols.GetProperty("Module").GetProperty("replaces").GetString().ShouldBe("ModuleName");
        symbols.GetProperty("Accepted").GetProperty("value").GetString()
            .ShouldBe("(AppIsKnown && NameIsGiven && NameIsPascalCase && ModuleIsPascalCase && ModuleExists && NameIsFree && !NameExists"
                + " && FieldsAreWellFormed && FieldTypesAreKnown && !FieldsHaveDuplicate && !FieldIsTheType && !FieldIsRecordMember && !FieldIsUndecided"
                + " && SamplesIsPascalCase && !SamplesIsTaken)");
        symbols.GetProperty("Fields").GetProperty("datatype").GetString().ShouldBe("text");
        var host = File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json"));
        host.ShouldContain("\"Fields\": {\n      \"longName\": \"fields\"");
        host.ShouldContain("\"Samples\": {\n      \"longName\": \"samples\"");
        var modifiers = config.GetProperty("sources").EnumerateArray().ShouldHaveSingleItem().GetProperty("modifiers").EnumerateArray().ToArray();
        modifiers.Select(modifier => modifier.GetProperty("condition").GetString()).ShouldBe(["(!Accepted)", "(!CreatesSamples)"]);
        // PB-133: the class of samples is created only when it does not exist, and never overwritten.
        modifiers[1].GetProperty("exclude").EnumerateArray().ShouldHaveSingleItem().GetString().ShouldBe("**/SamplesClassName.cs");
        var targets = File.ReadAllText(Path.Combine(TemplateRoot(repositoryRoot), "Directory.Build.targets"));
        targets.ShouldContain("'$(MSBuildProjectName).Domain'");
        targets.ShouldContain("'tests', '$(MSBuildProjectName).Tests', 'Domain'");
        targets.ShouldContain("<HardSliceDomainFiles Condition=\"Exists('$(_HardSliceDomainTestsFolder)')\">$(HardSliceDomainFiles);");
        // PB-133: every file of the domain tests, so that the class of samples of --samples is found.
        targets.ShouldContain("GetFiles('$(_HardSliceDomainTestsFolder)', '*.cs', 'System.IO.SearchOption.AllDirectories')");
    }

    // PB-114: the value object is a sealed record of the domain without setter, whose constructor takes the values of --fields and
    // holds each in a property, with a TODO(hardslice): marker for the rules that their types do not say. Without --fields, it holds
    // Value:decimal. Its tests build a valid value from a valid value of each field, and pass as generated: the marker fails the check.
    [Fact]
    public void Value_object_item_template_takes_its_fields_in_its_constructor_and_holds_them_in_properties()
    {
        var root = ValueObjectTemplateRoot(FindRepositoryRoot());
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = config.RootElement.GetProperty("symbols");
        var valueObject = File.ReadAllText(Path.Combine(root, "src", "MyApp.Domain", "ModuleName", "ValueObjectName.cs"));
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.Tests", "Domain", "ModuleName", "ValueObjectNameTests.cs"));
        var fields = new Dictionary<string, string> { ["Fields"] = "Level:InterpretationLevel, Justification:string,Note:string?,Event:Guid,URLCount:int" };
        var none = new Dictionary<string, string>();

        Evaluated(symbols, "FieldParameters", none).ShouldBe("decimal value");
        Evaluated(symbols, "FieldAssignments", none).ShouldBe("        Value = value;\n");
        Evaluated(symbols, "FieldProperties", none).ShouldBe("    public decimal Value { get; }");
        Evaluated(symbols, "FieldRules", none).ShouldBe("");
        Evaluated(symbols, "FieldParameters", fields)
            .ShouldBe("InterpretationLevel level, string justification, string? note, Guid @event, int urlCount");
        Evaluated(symbols, "FieldArguments", fields).ShouldBe("level, justification, note, @event, urlCount");
        Evaluated(symbols, "FieldAssignments", fields).ShouldBe(
            "        Level = level;\n        Justification = justification;\n        Note = note;\n        Event = @event;\n        URLCount = urlCount;\n");
        Evaluated(symbols, "FieldProperties", fields).ShouldBe(
            "    public InterpretationLevel Level { get; }\n    public string Justification { get; }\n    public string? Note { get; }\n"
            + "    public Guid Event { get; }\n    public int URLCount { get; }");
        Evaluated(symbols, "FieldRules", fields)
            .ShouldBe("        if (string.IsNullOrWhiteSpace(justification))\n            throw new DomainException(\"Justification cannot be blank.\");\n");
        Evaluated(symbols, "HasListField", fields).ShouldBe("false");
        Evaluated(symbols, "HasOtherModuleField", fields).ShouldBe("false");
        foreach (var token in new[] { "FieldParameters", "FieldArguments", "FieldAssignments", "FieldProperties", "FieldRules", "FieldValidNames", "FieldAssertions", "FieldSamples", "FieldRefusalTests", "FieldUsings", "FieldComparisons", "FieldHashes" })
            symbols.GetProperty(token).GetProperty("replaces").GetString().ShouldBe(token);

        valueObject.ShouldStartWith("#if (HasOtherModuleField)\nFieldUsings\n\n#endif\nnamespace MyApp.Domain.ModuleName;\n");
        valueObject.ShouldContain("\npublic sealed record ValueObjectName\n{\n#if (Stored)\n");
        valueObject.ShouldContain("\n#else\n    public ValueObjectName(FieldParameters)\n    {\nFieldRules        // TODO(hardslice): add the rules of the values of ValueObjectName");
        valueObject.ShouldContain("\nFieldAssignments    }\n\nFieldProperties\n#endif\n#if (HasListField)\n");
        valueObject.ShouldEndWith("        return hash.ToHashCode();\n    }\n#endif\n}\n");
        valueObject.ShouldNotContain(" set;");
        valueObject.ShouldNotContain(" init;");
        valueObject.ShouldNotContain("IEntity");
        tests.ShouldContain("public sealed class ValueObjectNameTests");
        tests.ShouldContain("        var value = Valid();\n\nFieldAssertions        value.ShouldBe(Valid());\n");
        tests.ShouldContain("    private static ValueObjectName Valid() => Create(FieldValidNames);\n");
        tests.ShouldContain("    private static ValueObjectName Create(FieldParameters) =>\n        new(FieldArguments);\n");
        tests.ShouldNotContain("TODO(hardslice)");
    }

    // PB-114: the tests hold a valid value of each field: a constant of each base type, the same at each call so that two values
    // built from them are equal, and for a type of the domain a TODO(hardslice): marker that throws until it returns a valid one. A
    // required string, the only field with a generated rule, gets the test of its refusal, with the valid value of every other field.
    [Fact]
    public void Value_object_item_template_tests_a_valid_value_of_each_field_and_the_refusal_of_a_blank_string()
    {
        using var config = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(ValueObjectTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var symbols = config.RootElement.GetProperty("symbols");
        var fields = new Dictionary<string, string> { ["Fields"] = "Label:string,Count:int?,Since:DateOnly,Rate:DeliveryRate,Code:string" };

        Evaluated(symbols, "FieldValidNames", fields).ShouldBe("ValidLabel, ValidCount, ValidSince, ValidRate, ValidCode");
        Evaluated(symbols, "FieldAssertions", fields).ShouldBe(
            "        value.Label.ShouldBe(ValidLabel);\n        value.Count.ShouldBe(ValidCount);\n        value.Since.ShouldBe(ValidSince);\n"
            + "        value.Rate.ShouldBe(ValidRate);\n        value.Code.ShouldBe(ValidCode);\n");
        Evaluated(symbols, "FieldSamples", fields).ShouldBe(
            "    private static string ValidLabel => \"value\";\n    private static int? ValidCount => 1;\n"
            + "    private static DateOnly ValidSince => new DateOnly(2026, 11, 24);\n"
            + "    private static DeliveryRate ValidRate =>\n        throw new NotImplementedException(\"TODO(hardslice): return a valid DeliveryRate for Rate.\");\n"
            + "    private static string ValidCode => \"value\";\n");
        Evaluated(symbols, "FieldRefusalTests", fields).ShouldBe(
            "    [Fact]\n    public void Refuses_a_blank_Label()\n    {\n"
            + "        Should.Throw<DomainException>(() => Create(\" \", ValidCount, ValidSince, ValidRate, ValidCode));\n    }\n\n"
            + "    [Fact]\n    public void Refuses_a_blank_Code()\n    {\n"
            + "        Should.Throw<DomainException>(() => Create(ValidLabel, ValidCount, ValidSince, ValidRate, \" \"));\n    }\n\n");
        Evaluated(symbols, "FieldRefusalTests", new Dictionary<string, string> { ["Fields"] = "Note:string?,Count:int" }).ShouldBe("");
        Evaluated(symbols, "FieldRefusalTests", new Dictionary<string, string>()).ShouldBe("");
    }

    // PB-114: --fields refuses a malformed list, an unknown type, a name given twice in any case, the name of the value object and
    // the name of a member of every record.
    [Theory]
    [InlineData("Level:Kind,Note:string?,Count:int,At:DateTimeOffset", "")]
    [InlineData("level", "FieldsAreWellFormed")]
    [InlineData("Level:", "FieldsAreWellFormed")]
    [InlineData("Level:float", "FieldTypesAreKnown")]
    [InlineData("Level:my.Kind", "FieldTypesAreKnown")]
    // PB-121: a list of a type, a type of another module, a list of it, with ? on the elements of a type of the domain only.
    [InlineData("Tiers:CreditRateTier[],Ceiling:Taxation.Money,Steps:Taxation.ComputationStep?[],Counts:int[],At:DateOnly[]", "")]
    [InlineData("Tiers:float[]", "FieldTypesAreKnown")]
    [InlineData("Tiers:CreditRateTier[]?", "FieldTypesAreKnown")]
    [InlineData("Counts:int?[]", "FieldTypesAreKnown")]
    [InlineData("Since:DateOnly?[]", "FieldTypesAreKnown")]
    [InlineData("Tiers:CreditRateTier[][]", "FieldTypesAreKnown")]
    [InlineData("Ceiling:taxation.Money", "FieldTypesAreKnown")]
    [InlineData("Ceiling:My.Taxation.Money", "FieldTypesAreKnown")]
    [InlineData("Ceiling:.Money", "FieldTypesAreKnown")]
    [InlineData("Level:int,LEVEL:string", "FieldsHaveDuplicate")]
    [InlineData("ValueObjectName:int", "FieldIsTheType")]
    [InlineData("Count:int,ToString:string", "FieldIsRecordMember")]
    public void Value_object_item_template_refuses_fields_that_the_record_cannot_hold(string list, string refusedBy)
    {
        using var config = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(ValueObjectTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var symbols = config.RootElement.GetProperty("symbols");
        var inputs = new Dictionary<string, string> { ["Fields"] = list, ["name"] = "ValueObjectName" };
        var expected = new Dictionary<string, string>
        {
            ["FieldsAreWellFormed"] = "true",
            ["FieldTypesAreKnown"] = "true",
            ["FieldsHaveDuplicate"] = "false",
            ["FieldIsTheType"] = "false",
            ["FieldIsRecordMember"] = "false",
        };
        if (refusedBy.Length > 0)
            expected[refusedBy] = expected[refusedBy] == "true" ? "false" : "true";

        foreach (var (symbol, value) in expected)
            if (symbol == refusedBy || refusedBy.Length == 0 || symbol == "FieldsAreWellFormed")
                Evaluated(symbols, symbol, inputs).ShouldBe(value, $"{symbol} of --fields {list}");
    }

    // PB-158, Brenier 33: --stored generates the form of a value object stored in the row of its entity, which add-aggregate
    // recommends: a private constructor that EF Core reads a stored row through without the rules, so that a rule hardened later never
    // refuses a row already stored, and a factory method Of that trims each text, reads a blank optional text as none and checks the
    // rules. Its tests build it through Of, and one test proves the trimming. Without --stored, the form does not change.
    [Fact]
    public void Value_object_item_template_generates_a_private_constructor_and_a_factory_method_Of_with_stored()
    {
        var root = ValueObjectTemplateRoot(FindRepositoryRoot());
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var symbols = config.RootElement.GetProperty("symbols");
        var valueObject = File.ReadAllText(Path.Combine(root, "src", "MyApp.Domain", "ModuleName", "ValueObjectName.cs"));
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.Tests", "Domain", "ModuleName", "ValueObjectNameTests.cs"));
        var inputs = new Dictionary<string, string> { ["Fields"] = "Name:string,Email:string?,Rate:decimal,Tags:string[],Ceiling:Taxation.Money?" };

        symbols.GetProperty("Stored").GetProperty("datatype").GetString().ShouldBe("bool");
        symbols.GetProperty("Stored").GetProperty("defaultValue").GetString().ShouldBe("false");
        host.RootElement.GetProperty("symbolInfo").GetProperty("Stored").GetProperty("longName").GetString().ShouldBe("stored");
        Evaluated(symbols, "FieldStoredArguments", inputs).ShouldBe("name.Trim(), string.IsNullOrWhiteSpace(email) ? null : email.Trim(), rate, tags, ceiling");
        Evaluated(symbols, "HasTextField", inputs).ShouldBe("true");
        Evaluated(symbols, "HasTextField", new Dictionary<string, string> { ["Fields"] = "Rate:decimal,Tags:string[]" }).ShouldBe("false");
        Evaluated(symbols, "FieldPaddedValues", inputs).ShouldBe("$\" {ValidName} \", \" \", ValidRate, ValidTags, ValidCeiling");
        Evaluated(symbols, "FieldTrimAssertions", inputs).ShouldBe("        value.Name.ShouldBe(ValidName);\n        value.Email.ShouldBeNull();\n");
        valueObject.ShouldContain("#if (Stored)\n    // The constructor of EF Core, which reads a stored row through it as it is, one parameter per property, named after it: a rule\n"
            + "    // hardened later never refuses a row already stored. The domain builds each ValueObjectName with Of.\n    private ValueObjectName(FieldParameters)\n    {\nFieldAssignments    }\n");
        valueObject.ShouldContain("    public static ValueObjectName Of(FieldParameters)\n    {\nFieldRules        // TODO(hardslice): ");
        valueObject.ShouldContain("        return new(FieldStoredArguments);\n    }\n#else\n    public ValueObjectName(FieldParameters)\n");
        tests.ShouldContain("#if (Stored && HasTextField)\n    // Of trims each text, and reads a blank optional text as none.\n    [Fact]\n"
            + "    public void Of_trims_each_text_and_reads_a_blank_optional_text_as_none()\n    {\n        var value = Create(FieldPaddedValues);\n\nFieldTrimAssertions    }\n");
        tests.ShouldContain("#if (Stored)\n    private static ValueObjectName Create(FieldParameters) =>\n        ValueObjectName.Of(FieldArguments);\n#else\n"
            + "    private static ValueObjectName Create(FieldParameters) =>\n        new(FieldArguments);\n#endif\n");
    }

    // PB-121: a field <Type>[] is taken as an IEnumerable<Type>, copied into a read-only list held as an IReadOnlyList<Type>, and
    // refused when missing or when it holds a missing value, unless its elements take ? or cannot be missing. The value object then
    // compares its lists element by element, in Equals and GetHashCode. A type <Module>.<Type> is written without its module, whose
    // using the value object and its tests take once, except for the module of the value object.
    [Fact]
    public void Value_object_item_template_holds_a_list_and_a_type_of_another_module()
    {
        using var config = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(ValueObjectTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var symbols = config.RootElement.GetProperty("symbols");
        var fields = new Dictionary<string, string>
        {
            ["Fields"] = "Tiers:CreditRateTier[], Ceiling:Taxation.Money,Counts:int[],Steps:Taxation.ComputationStep?[],Kind:Childcare.CareKind,Base:Benefits.Amount",
            ["Module"] = "Childcare",
            ["AppNameOrEmpty"] = "Acme.Rooms",
        };

        Evaluated(symbols, "HasListField", fields).ShouldBe("true");
        Evaluated(symbols, "HasOtherModuleField", fields).ShouldBe("true");
        Evaluated(symbols, "FieldUsings", fields).ShouldBe("using Acme.Rooms.Domain.Taxation;\nusing Acme.Rooms.Domain.Benefits;");
        Evaluated(symbols, "FieldParameters", fields).ShouldBe(
            "IEnumerable<CreditRateTier> tiers, Money ceiling, IEnumerable<int> counts, IEnumerable<ComputationStep?> steps, CareKind kind, Amount @base");
        Evaluated(symbols, "FieldArguments", fields).ShouldBe("tiers, ceiling, counts, steps, kind, @base");
        Evaluated(symbols, "FieldRules", fields).ShouldBe(
            "        if (tiers is null)\n            throw new DomainException(\"Tiers cannot be missing.\");\n"
            + "        if (tiers.Contains(default!))\n            throw new DomainException(\"Tiers cannot hold a missing value.\");\n"
            + "        if (counts is null)\n            throw new DomainException(\"Counts cannot be missing.\");\n"
            + "        if (steps is null)\n            throw new DomainException(\"Steps cannot be missing.\");\n");
        Evaluated(symbols, "FieldAssignments", fields).ShouldBe(
            "        Tiers = tiers.ToList().AsReadOnly();\n        Ceiling = ceiling;\n        Counts = counts.ToList().AsReadOnly();\n"
            + "        Steps = steps.ToList().AsReadOnly();\n        Kind = kind;\n        Base = @base;\n");
        Evaluated(symbols, "FieldProperties", fields).ShouldBe(
            "    public IReadOnlyList<CreditRateTier> Tiers { get; }\n    public Money Ceiling { get; }\n    public IReadOnlyList<int> Counts { get; }\n"
            + "    public IReadOnlyList<ComputationStep?> Steps { get; }\n    public CareKind Kind { get; }\n    public Amount Base { get; }");
        Evaluated(symbols, "FieldComparisons", fields).ShouldBe(
            "        && Tiers.SequenceEqual(other.Tiers)\n        && Equals(Ceiling, other.Ceiling)\n        && Counts.SequenceEqual(other.Counts)\n"
            + "        && Steps.SequenceEqual(other.Steps)\n        && Equals(Kind, other.Kind)\n        && Equals(Base, other.Base)");
        Evaluated(symbols, "FieldHashes", fields).ShouldBe(
            "        foreach (var item in Tiers)\n            hash.Add(item);\n        hash.Add(Ceiling);\n"
            + "        foreach (var item in Counts)\n            hash.Add(item);\n        foreach (var item in Steps)\n            hash.Add(item);\n"
            + "        hash.Add(Kind);\n        hash.Add(Base);\n");
        Evaluated(symbols, "FieldValidNames", fields).ShouldBe("ValidTiers, ValidCeiling, ValidCounts, ValidSteps, ValidKind, ValidBase");
        Evaluated(symbols, "FieldAssertions", fields).ShouldContain("        value.Tiers.ShouldBe(ValidTiers);\n        value.Ceiling.ShouldBe(ValidCeiling);\n");
        Evaluated(symbols, "FieldSamples", fields).ShouldBe(
            "    private static CreditRateTier[] ValidTiers =>\n        throw new NotImplementedException(\"TODO(hardslice): return a valid list of CreditRateTier for Tiers.\");\n"
            + "    private static Money ValidCeiling =>\n        throw new NotImplementedException(\"TODO(hardslice): return a valid Money for Ceiling.\");\n"
            + "    private static int[] ValidCounts => [1];\n"
            + "    private static ComputationStep?[] ValidSteps =>\n        throw new NotImplementedException(\"TODO(hardslice): return a valid list of ComputationStep? for Steps.\");\n"
            + "    private static CareKind ValidKind =>\n        throw new NotImplementedException(\"TODO(hardslice): return a valid CareKind for Kind.\");\n"
            + "    private static Amount ValidBase =>\n        throw new NotImplementedException(\"TODO(hardslice): return a valid Amount for Base.\");\n");
        Evaluated(symbols, "FieldRefusalTests", fields).ShouldBe(
            "    [Fact]\n    public void Refuses_a_missing_Tiers()\n    {\n"
            + "        Should.Throw<DomainException>(() => Create(null!, ValidCeiling, ValidCounts, ValidSteps, ValidKind, ValidBase));\n    }\n\n"
            + "    [Fact]\n    public void Refuses_a_missing_value_in_Tiers()\n    {\n"
            + "        Should.Throw<DomainException>(() => Create([default!], ValidCeiling, ValidCounts, ValidSteps, ValidKind, ValidBase));\n    }\n\n"
            + "    [Fact]\n    public void Refuses_a_missing_Counts()\n    {\n"
            + "        Should.Throw<DomainException>(() => Create(ValidTiers, ValidCeiling, null!, ValidSteps, ValidKind, ValidBase));\n    }\n\n"
            + "    [Fact]\n    public void Refuses_a_missing_Steps()\n    {\n"
            + "        Should.Throw<DomainException>(() => Create(ValidTiers, ValidCeiling, ValidCounts, null!, ValidKind, ValidBase));\n    }\n\n");

        // A list of strings cannot hold a missing string, and a list of a base type has its valid value.
        var labels = new Dictionary<string, string> { ["Fields"] = "Labels:string[],At:DateOnly[]" };
        Evaluated(symbols, "FieldRules", labels).ShouldContain("        if (labels.Contains(default!))\n");
        Evaluated(symbols, "FieldRules", labels).ShouldNotContain("at.Contains");
        Evaluated(symbols, "FieldSamples", labels).ShouldBe(
            "    private static string[] ValidLabels => [\"value\"];\n    private static DateOnly[] ValidAt => [new DateOnly(2026, 11, 24)];\n");

        // The module of the value object takes no using, nor a list without a type of another module.
        foreach (var own in new[] { "Kind:Childcare.CareKind,Tiers:CreditRateTier[]", "Value:decimal" })
        {
            var inputs = new Dictionary<string, string> { ["Fields"] = own, ["Module"] = "Childcare", ["AppNameOrEmpty"] = "Acme.Rooms" };
            Evaluated(symbols, "HasOtherModuleField", inputs).ShouldBe("false", own);
            Evaluated(symbols, "OtherModules", inputs).ShouldBe("", own);
        }
        Evaluated(symbols, "FieldParameters", new Dictionary<string, string> { ["Fields"] = "Kind:Childcare.CareKind" }).ShouldBe("CareKind kind");
        Evaluated(symbols, "HasListField", new Dictionary<string, string> { ["Fields"] = "Ceiling:Taxation.Money" }).ShouldBe("false");

        // add-aggregate names both forms, where the value object lists its fields, its equality and its place across modules.
        var addAggregate = SkillText(Path.Combine(TemplateRoot(FindRepositoryRoot()), ".claude", "skills", "add-aggregate"));
        addAggregate.ShouldContain("A type followed by `[]` is a list of it, such as `Tiers:CreditRateTier[]`, without `?` after it");
        addAggregate.ShouldContain("A type of the domain of another module is prefixed with that module, such as `Ceiling:Taxation.Money`");
        addAggregate.ShouldContain("for a field such as `Citations:Citation[]`, held as `IReadOnlyList<Citation> Citations`, the template writes the `Equals` and `GetHashCode`");
        addAggregate.ShouldContain("A list may be empty: a rule such as at least one element or their order goes where the marker is.");
        addAggregate.ShouldContain("names it with its module in `--fields`, such as `Ceiling:Taxation.Money`, and its file and its tests take `using MyApp.Domain.Taxation;`.");
    }

    // PB-132: the template reads the files of the domain to tell what each field of a type of the domain is. A type with its tests,
    // a value object, an aggregate or an entity, is refused with DomainException when it is required and missing. An identifier,
    // <Name>Id beside <Name>, is never missing. Any other type is an enumeration, refused when it does not define the value, even
    // optional, with Enum.IsDefined. Each refusal has its test, null! or an undefined value cast from -1. A type of another module is
    // read in the domain of that module, and lists, base types and an optional type with its tests have no rule of their own.
    [Fact]
    public void Value_object_item_template_refuses_a_missing_type_of_the_domain_and_a_value_that_an_enumeration_does_not_define()
    {
        using var config = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(ValueObjectTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var symbols = config.RootElement.GetProperty("symbols");
        var fields = new Dictionary<string, string>
        {
            ["Fields"] = "Ceiling:Taxation.Money,City:City,Label:string,Workplace:Comparison.Workplace?,Room:RoomId,Home:Room,Floor:Taxation.Money?,Tiers:Money[],Event:Guid",
            ["Module"] = "Housing",
            ["DomainFiles"] = "/app/src/A.Domain/Housing/City.cs;/app/src/A.Domain/Housing/Room.cs;/app/src/A.Domain/Housing/RoomId.cs;"
                + "/app/tests/A.Tests/Domain/Housing/RoomTests.cs;C:\\app\\src\\A.Domain\\Taxation\\Money.cs;C:\\app\\tests\\A.Tests\\Domain\\Taxation\\MoneyTests.cs;"
                + "/app/src/A.Domain/Comparison/Workplace.cs",
        };

        Evaluated(symbols, "FieldKinds", fields).ShouldBe(
            "Ceiling:Money:R,City:City:E,Label:string:B,Workplace:Workplace?:F,Room:RoomId:B,Home:Room:R,Floor:Money?:B,Tiers:Money[]:B,Event:Guid:B");
        Evaluated(symbols, "FieldIsUndecided", fields).ShouldBe("false");
        Evaluated(symbols, "FieldRules", fields).ShouldBe(
            "        if (ceiling is null)\n            throw new DomainException(\"Ceiling cannot be missing.\");\n"
            + "        if (!Enum.IsDefined(city))\n            throw new DomainException(\"City cannot be a value that City does not define.\");\n"
            + "        if (string.IsNullOrWhiteSpace(label))\n            throw new DomainException(\"Label cannot be blank.\");\n"
            + "        if (workplace.HasValue && !Enum.IsDefined(workplace.Value))\n"
            + "            throw new DomainException(\"Workplace cannot be a value that Workplace does not define.\");\n"
            + "        if (home is null)\n            throw new DomainException(\"Home cannot be missing.\");\n"
            + "        if (tiers is null)\n            throw new DomainException(\"Tiers cannot be missing.\");\n"
            + "        if (tiers.Contains(default!))\n            throw new DomainException(\"Tiers cannot hold a missing value.\");\n");
        var others = "ValidLabel, ValidWorkplace, ValidRoom, ValidHome, ValidFloor, ValidTiers, ValidEvent";
        var tests = Evaluated(symbols, "FieldRefusalTests", fields);
        tests.ShouldStartWith(
            "    [Fact]\n    public void Refuses_a_missing_Ceiling()\n    {\n"
            + $"        Should.Throw<DomainException>(() => Create(null!, ValidCity, {others}));\n    }}\n\n"
            + "    [Fact]\n    public void Refuses_an_undefined_City()\n    {\n"
            + $"        Should.Throw<DomainException>(() => Create(ValidCeiling, (City)(-1), {others}));\n    }}\n\n");
        tests.ShouldContain("    public void Refuses_an_undefined_Workplace()\n    {\n"
            + "        Should.Throw<DomainException>(() => Create(ValidCeiling, ValidCity, ValidLabel, (Workplace)(-1), ValidRoom, ValidHome, ValidFloor, ValidTiers, ValidEvent));\n");
        tests.ShouldContain("    public void Refuses_a_missing_Home()\n");
        foreach (var name in new[] { "Room", "Floor", "Event" })
            tests.ShouldNotContain($"_{name}()");
        // The valid value of an enumeration stays the marker that the test completes.
        Evaluated(symbols, "FieldSamples", fields).ShouldContain(
            "    private static City ValidCity =>\n        throw new NotImplementedException(\"TODO(hardslice): return a valid City for City.\");\n");
        // Without --fields, Value:decimal takes no rule.
        Evaluated(symbols, "FieldRules", new Dictionary<string, string> { ["Fields"] = "Value:decimal" }).ShouldBe("");
    }

    // PB-132: a field of a type of the domain whose file does not exist, in the module of the value object or in another, is refused
    // with the code 105, with the name of the field and the file that the template looked for. A list of it is not.
    [Theory]
    [InlineData("Count:int,Rate:DeliveryRate", "true", "Rate", "Reliability/DeliveryRate")]
    [InlineData("Ceiling:Taxation.Money?,Count:int", "true", "Ceiling", "Taxation/Money")]
    [InlineData("Level:Level,Kind:Taxation.Kind", "true", "Kind", "Taxation/Kind")]
    [InlineData("Rates:DeliveryRate[],Count:int,Since:DateOnly?", "false", "", "")]
    [InlineData("Level:Level,Id:TripId,Trip:Trip", "false", "", "")]
    public void Value_object_item_template_refuses_a_type_of_the_domain_whose_file_does_not_exist(string list, string undecided, string field, string file)
    {
        using var config = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(ValueObjectTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var symbols = config.RootElement.GetProperty("symbols");
        var inputs = new Dictionary<string, string>
        {
            ["Fields"] = list,
            ["Module"] = "Reliability",
            ["DomainFiles"] = "/app/src/A.Domain/Reliability/Level.cs;/app/src/A.Domain/Reliability/Trip.cs;/app/src/A.Domain/Reliability/TripId.cs;"
                + "/app/tests/A.Tests/Domain/Reliability/TripTests.cs;/app/src/A.Domain/Schedule/Kind.cs;/app/tests/A.Tests/Domain/Taxation/MoneyTests.cs",
        };

        Evaluated(symbols, "FieldIsUndecided", inputs).ShouldBe(undecided);
        if (undecided == "true")
        {
            Evaluated(symbols, "UndecidedFieldName", inputs).ShouldBe(field);
            Evaluated(symbols, "UndecidedFieldFile", inputs).ShouldBe(file);
        }
        symbols.GetProperty("UndecidedFieldName").GetProperty("fileRename").GetString().ShouldBe("UndecidedFieldName");
        symbols.GetProperty("UndecidedFieldFile").GetProperty("fileRename").GetString().ShouldBe("UndecidedFieldFile");
        var refusal = config.RootElement.GetProperty("postActions").EnumerateArray()
            .Single(action => action.GetProperty("id").GetString() == "refuseUndecidedField");
        refusal.GetProperty("condition").GetString().ShouldBe("(FieldsAreWellFormed && FieldTypesAreKnown && FieldIsUndecided)");
        refusal.GetProperty("manualInstructions")[0].GetProperty("text").GetString().ShouldStartWith(
            "error: field 'UndecidedFieldName' of --fields has a type of the domain whose file src/MyApp.Domain/UndecidedFieldFile.cs does not exist.");
    }

    // PB-133: with --samples, the valid value of each field of a type of the domain calls the method of the class of samples named
    // after its type, a list of it a list of that value, an optional one the same method, and the valid value of a base type does
    // not change. The class holds one method per type, once, of the module or of another, behind a TODO(hardslice): marker.
    [Fact]
    public void Value_object_item_template_takes_the_valid_value_of_a_type_of_the_domain_from_the_class_of_samples()
    {
        var root = ValueObjectTemplateRoot(FindRepositoryRoot());
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        var symbols = config.RootElement.GetProperty("symbols");
        var samples = File.ReadAllText(Path.Combine(root, "tests", "MyApp.Tests", "Domain", "ModuleName", "SamplesClassName.cs"));
        var tests = File.ReadAllText(Path.Combine(root, "tests", "MyApp.Tests", "Domain", "ModuleName", "ValueObjectNameTests.cs"));
        var inputs = new Dictionary<string, string>
        {
            ["Fields"] = "Index:PriceIndex,Spending:CategorySpending[],Basket:PriceIndex?,Ceiling:Taxation.Money,Steps:Taxation.Money?[],Year:int,City:City",
            ["Samples"] = "SalesTaxSamples",
        };

        Evaluated(symbols, "SampleTypes", inputs).ShouldBe("PriceIndex,CategorySpending,Money,City");
        Evaluated(symbols, "HasSamples", inputs).ShouldBe("true");
        Evaluated(symbols, "HasSampleType", inputs).ShouldBe("true");
        Evaluated(symbols, "FieldValuesFromSamples", inputs).ShouldBe(
            "    private static PriceIndex ValidIndex => SalesTaxSamples.PriceIndex();\n"
            + "    private static CategorySpending[] ValidSpending => [SalesTaxSamples.CategorySpending()];\n"
            + "    private static PriceIndex? ValidBasket => SalesTaxSamples.PriceIndex();\n"
            + "    private static Money ValidCeiling => SalesTaxSamples.Money();\n"
            + "    private static Money?[] ValidSteps => [SalesTaxSamples.Money()];\n"
            + "    private static int ValidYear => 1;\n"
            + "    private static City ValidCity => SalesTaxSamples.City();\n");
        Evaluated(symbols, "SampleMethods", inputs).ShouldBe(string.Join("\n", new[] { "PriceIndex", "CategorySpending", "Money", "City" }.Select(type =>
            $"    public static {type} {type}() =>\n        throw new NotImplementedException(\"TODO(hardslice): return a valid {type} that agrees with the other samples.\");\n")));
        Evaluated(symbols, "SampleSignatures", inputs).ShouldBe(
            "public static PriceIndex PriceIndex(), public static CategorySpending CategorySpending(), public static Money Money(), public static City City()");
        Evaluated(symbols, "SampleTypes", new Dictionary<string, string> { ["Fields"] = "A:Money,B:Money,C:MoneyRate,D:Rate,E:Money?,F:Rate[]" })
            .ShouldBe("Money,MoneyRate,Rate");
        // Without a field of a type of the domain, --samples changes nothing, and without --samples, nothing changes.
        Evaluated(symbols, "HasSampleType", new Dictionary<string, string> { ["Fields"] = "Year:int,At:DateOnly?,Labels:string[]", ["Samples"] = "SalesTaxSamples" })
            .ShouldBe("false");
        Evaluated(symbols, "HasSamples", new Dictionary<string, string> { ["Fields"] = "Index:PriceIndex" }).ShouldBe("false");
        foreach (var token in new[] { "FieldValuesFromSamples", "SampleMethods" })
            symbols.GetProperty(token).GetProperty("replaces").GetString().ShouldBe(token);
        symbols.GetProperty("SamplesClass").GetProperty("replaces").GetString().ShouldBe("SamplesClassName");
        symbols.GetProperty("SamplesClass").GetProperty("fileRename").GetString().ShouldBe("SamplesClassName");
        symbols.GetProperty("SampleSignatures").GetProperty("fileRename").GetString().ShouldBe("SampleSignatures");
        symbols.GetProperty("SamplesUsed").GetProperty("value").GetString().ShouldBe("(HasSamples && HasSampleType)");

        tests.ShouldEndWith("        new(FieldArguments);\n#endif\n\n#if (SamplesUsed)\nFieldValuesFromSamples}\n#else\nFieldSamples}\n#endif\n");
        samples.ShouldStartWith("using MyApp.Domain.ModuleName;\n#if (HasOtherModuleField)\nFieldUsings\n#endif\n\nnamespace MyApp.Tests.Domain.ModuleName;\n");
        samples.ShouldEndWith("\ninternal static class SamplesClassName\n{\nSampleMethods}\n");
        // The place of the class and the form of its samples, in add-aggregate.
        var addAggregate = SkillText(Path.Combine(TemplateRoot(FindRepositoryRoot()), ".claude", "skills", "add-aggregate"));
        addAggregate.ShouldContain("\n### Value objects that compose each other\n");
        addAggregate.ShouldContain("--fields Index:PriceIndex,Spending:CategorySpending[] --samples <Module>Samples\n");
        addAggregate.ShouldContain("The class is `tests/MyApp.Tests/Domain/<Module>/<Module>Samples.cs`, an `internal static class` beside the tests of the domain of the module");
        addAggregate.ShouldContain("or in the class of samples of the module with `--samples`, as [Value objects that compose each other](#value-objects-that-compose-each-other) says");
    }

    // PB-133: --samples is a class in PascalCase, never the value object, a type of the domain of its module nor a class of tests,
    // refused with the code 105. The class exists when the domain tests of the module hold its file, read in every file of them.
    [Theory]
    [InlineData("", true, false, false)]
    [InlineData("HousingSamples", true, false, true)]
    [InlineData("OtherSamples", true, false, false)]
    [InlineData("housing-samples", false, false, false)]
    [InlineData("Home", true, true, false)]
    [InlineData("City", true, true, false)]
    [InlineData("HomeTests", true, true, false)]
    [InlineData("CityTests", true, true, false)]
    [InlineData("Shared", true, false, false)]
    public void Value_object_item_template_refuses_a_class_of_samples_that_the_tests_cannot_name(string samples, bool pascalCase, bool taken, bool exists)
    {
        using var config = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(ValueObjectTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var symbols = config.RootElement.GetProperty("symbols");
        var inputs = new Dictionary<string, string>
        {
            ["Module"] = "Housing",
            ["name"] = "Home",
            ["Samples"] = samples,
            ["DomainFiles"] = "/app/src/A.Domain/Housing/City.cs;/app/tests/A.Tests/Domain/Housing/HousingSamples.cs;"
                + "C:\\app\\tests\\A.Tests\\Domain\\Other\\OtherSamples.cs;/app/tests/A.Tests/Domain/Housing/Shared/Shared.cs",
        };

        Evaluated(symbols, "SamplesIsPascalCase", inputs).ShouldBe(pascalCase ? "true" : "false");
        Evaluated(symbols, "SamplesIsTaken", inputs).ShouldBe(taken ? "true" : "false");
        Evaluated(symbols, "SamplesExist", inputs).ShouldBe(exists ? "true" : "false");
        var postActions = config.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseInvalidSamples")
            .GetProperty("manualInstructions")[0].GetProperty("text").GetString()
            .ShouldStartWith("error: --samples 'SamplesClassName' is not PascalCase: it names the class of the samples of the module");
        postActions.Single(action => action.GetProperty("id").GetString() == "refuseTakenSamples")
            .GetProperty("manualInstructions")[0].GetProperty("text").GetString()
            .ShouldStartWith("error: --samples 'SamplesClassName' is the name of the value object, of a type of module ModuleName or of a class of tests");
        // The completion names the class created, or the methods to add to the class that exists.
        postActions.Single(action => action.GetProperty("id").GetString() == "completeValueObjectWithNewSamples")
            .GetProperty("manualInstructions")[0].GetProperty("text").GetString()!
            .ShouldContain("calls the method named after its type in SamplesClassName, created in tests/MyApp.Tests/Domain/ModuleName/SamplesClassName.cs. Replace the TODO(hardslice): marker of each of its methods");
        postActions.Single(action => action.GetProperty("id").GetString() == "completeValueObjectWithSamples")
            .GetProperty("manualInstructions")[0].GetProperty("text").GetString()!
            .ShouldContain("Add to tests/MyApp.Tests/Domain/ModuleName/SamplesClassName.cs those that it lacks among SampleSignatures, each returning a valid value");
    }

    // PB-121: the refusal of an unknown type names the field and its type, and says the form of a list and of a type of another module.
    [Theory]
    [InlineData("Count:int,Tiers:CreditRateTier[]?", "Tiers", "CreditRateTier[]?")]
    [InlineData("Count:int?[]", "Count", "int?[]")]
    [InlineData("Ceiling:taxation.Money,Count:int", "Ceiling", "taxation.Money")]
    public void Value_object_item_template_names_the_forms_of_a_list_and_of_another_module_when_it_refuses_a_type(string list, string field, string type)
    {
        using var config = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(ValueObjectTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var symbols = config.RootElement.GetProperty("symbols");
        var inputs = new Dictionary<string, string> { ["Fields"] = list };

        Evaluated(symbols, "UnknownFieldName", inputs).ShouldBe(field);
        Evaluated(symbols, "UnknownFieldType", inputs).ShouldBe(type);
        var refusal = config.RootElement.GetProperty("postActions").EnumerateArray()
            .Single(action => action.GetProperty("id").GetString() == "refuseUnknownFieldType")
            .GetProperty("manualInstructions")[0].GetProperty("text").GetString()!;
        refusal.ShouldStartWith("error: field 'UnknownFieldName' of --fields has the type 'UnknownFieldType', which is neither one of ");
        refusal.ShouldContain("A list is its type followed by [], such as Tiers:CreditRateTier[], without ? after it");
        refusal.ShouldContain("A type of the domain of another module is prefixed with that module in PascalCase, such as Ceiling:Taxation.Money.");
    }

    // Every refusal fails the generation, after excluding every file, and says that nothing was created. The last action prints
    // what to complete.
    [Fact]
    public void Value_object_item_template_refuses_with_an_error_that_creates_nothing()
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(ValueObjectTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));
        var postActions = template.RootElement.GetProperty("postActions").EnumerateArray().ToArray();
        var refusals = postActions.Where(action => action.GetProperty("id").GetString()!.StartsWith("refuse", StringComparison.Ordinal)).ToArray();

        refusals.Length.ShouldBe(16);
        refusals.Length.ShouldBe(postActions.Length - 3);
        refusals.ShouldAllBe(action => !action.GetProperty("continueOnError").GetBoolean());
        refusals.Select(action => action.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!)
            .ShouldAllBe(text => text.StartsWith("error: ") && text.EndsWith(" Nothing was created."));
        // PB-133: one of the three completions, without --samples, with the class of samples created, or with the class that exists.
        postActions[^3..].Select(action => action.GetProperty("condition").GetString())
            .ShouldBe(["(Accepted && !SamplesUsed)", "(CreatesSamples)", "(CompletesSamples)"]);
        var completion = postActions[^3];
        completion.GetProperty("continueOnError").GetBoolean().ShouldBeTrue();
        var text = completion.GetProperty("manualInstructions")[0].GetProperty("text").GetString()!;
        text.ShouldStartWith("Complete the value object ValueObjectName of module ModuleName:\n");
        text.ShouldContain("Built by a slice from the fields of its request, a DomainException is answered with 400. Built when the "
            + "application starts, from its configuration or its reference data, it stops the application.");
        text.ShouldContain("src/MyApp.Domain/ModuleName/ValueObjectName.cs");
        text.ShouldContain("tests/MyApp.Tests/Domain/ModuleName/ValueObjectNameTests.cs");
        text.ShouldContain("A rule computed from them, such as a rate, a share or an order, is a property or a method of ValueObjectName");
    }

    // A name is taken when the domain of the module has its file, an aggregate, an entity, an identifier or a value object, or when
    // the domain tests of the module have its tests. A file of another module, of a subfolder or of the slices takes nothing.
    [Theory]
    [InlineData("Reliability|DeliveryRate|", false)]
    [InlineData("Reliability|DeliveryRate|/app/src/A.Domain/Reliability/DeliveryRate.cs", true)]
    [InlineData("Reliability|DeliveryRate|/app/src/A.Domain/Reliability/Trip.cs;/app/src/A/../A.Domain/Reliability/DeliveryRate.cs;/app/src/A.Domain/IEntity.cs", true)]
    [InlineData("Reliability|DeliveryRate|C:\\app\\src\\A.Domain\\Reliability\\DeliveryRate.cs", true)]
    [InlineData("Reliability|DeliveryRate|/app/tests/A.Tests/Domain/Reliability/DeliveryRateTests.cs", true)]
    [InlineData("Reliability|DeliveryRate|/app/src/A.Domain/Schedule/DeliveryRate.cs;/app/tests/A.Tests/Domain/Schedule/DeliveryRateTests.cs", false)]
    [InlineData("Reliability|DeliveryRate|/app/src/A.Domain/Reliability/Events/DeliveryRate.cs", false)]
    [InlineData("Reliability|Rate|/app/src/A.Domain/Reliability/DeliveryRate.cs;/app/tests/A.Tests/Domain/Reliability/DeliveryRateTests.cs", false)]
    [InlineData("Reliability|DeliveryRate|/app/src/A.Domain/Reliability/DeliveryRateTests.cs;/app/tests/A.Tests/Domain/Reliability/DeliveryRate.cs", false)]
    [InlineData("Reliability|DeliveryRate|/app/tests/A.Tests/Features/Reliability/DeliveryRateTests.cs", false)]
    public void Value_object_item_template_refuses_a_name_that_the_domain_of_its_module_or_its_tests_already_have(string probe, bool exists)
    {
        using var template = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(ValueObjectTemplateRoot(FindRepositoryRoot()), ".template.config", "template.json")));

        Matches(template.RootElement.GetProperty("symbols"), "NameExists", probe).ShouldBe(exists);
    }

    // PB-107: AGENTS.md says, in both variants, that a rule computed from values lives in a value object, and names its template.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_puts_a_rule_computed_from_values_in_a_value_object_that_its_template_generates(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample);
        var addAggregate = SkillText(Path.Combine(templateRoot, ".claude", "skills", "add-aggregate"));

        agents.Single(line => line.StartsWith("4. Business rules live in the domain", StringComparison.Ordinal))
            .ShouldContain("A rule computed from values, such as a rate, lives in a value object of the module, a `sealed record` that "
                + "`dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module <Module> --name <Name> --fields <Name>:<Type>[,...]` "
                + "generates with its values and their tests.");
        MarkdownLines(agents).ShouldBeLessThan(150);
        addAggregate.ShouldContain("\n## Value objects\n");
        addAggregate.ShouldContain("dotnet new hardslice-value-object --project src/MyApp/MyApp.csproj --module <Module> --name <Name> --fields <Name>:<Type>[,<Name>:<Type>...]\n");
        // PB-114: the rules that the types do not say and the equality of a list. PB-132: an enum checked with Enum.IsDefined by the template.
        addAggregate.ShouldContain("a field of an enumeration, optional or not, when it holds a value that the enumeration does not define (`Enum.IsDefined`)");
        addAggregate.ShouldContain("Citations.SequenceEqual(other.Citations)");
    }

    // PB-117: add-aggregate says the form of an enumeration of the domain, when a computation leaves the value objects for a domain
    // service, how two value objects share one and where a value object that several modules use goes. add-module says that a module
    // may start without aggregate and what its public contract holds, HS017 and AGENTS.md, in both variants, that a store of domain
    // types goes in that contract, and HS018 where a test of data that mirrors no code goes.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_says_where_an_enumeration_a_domain_service_a_contract_service_and_a_test_of_data_go(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample);
        var addAggregate = SkillText(Path.Combine(templateRoot, ".claude", "skills", "add-aggregate"));
        var addModule = SkillText(Path.Combine(templateRoot, ".claude", "skills", "add-module"));
        var sharedRule = File.ReadAllText(Path.Combine(templateRoot, "docs", "rules", "HS017.md"));
        var testRule = File.ReadAllText(Path.Combine(templateRoot, "docs", "rules", "HS018.md"));

        addAggregate.ShouldContain("\n## Enumerations of the domain\n");
        addAggregate.ShouldContain("Give each member an explicit value starting at 1, so that `default`, 0, is never a valid member");
        addAggregate.ShouldContain("with `Enum.IsDefined` and a `DomainException`");
        addAggregate.ShouldContain("\n## A computation that composes several value objects\n");
        addAggregate.ShouldContain("is a domain service: a `static class` of `src/MyApp.Domain/<Module>/`");
        addAggregate.ShouldContain("Never a base record that both derive from");
        addAggregate.ShouldContain("\n## A value object that several modules use\n");
        addModule.ShouldContain("A module may start without aggregate, with value objects and enumerations of its domain only");
        addModule.ShouldContain("\n## The public contract of a module\n");
        addModule.ShouldContain("No template generates a service of the contract: write it by hand, register it in `Add<Module>Module`");
        sharedRule.ShouldContain("a store that builds the types of the domain of a module, such as reference data read into its value objects, goes in the public contract of that module");
        testRule.ShouldContain("it goes in `tests/MyApp.Tests/Data/`, outside `Features/`, which this rule does not check");
        agents.Single(line => line.StartsWith("| `src/MyApp/Shared/Persistence/` |", StringComparison.Ordinal))
            .ShouldContain("a store that builds the domain types of a module goes in the contract of that module.");
        MarkdownLines(agents).ShouldBeLessThan(150);
    }

    // PB-115: AGENTS.md, in both variants, HS017.md and add-module name AddSingletonBuiltAtStart for a service built when the
    // application starts, such as reference data, and add-module forbids reading back the IServiceCollection of another module.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_builds_a_service_when_the_application_starts_with_AddSingletonBuiltAtStart(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample);
        var addModule = SkillText(Path.Combine(templateRoot, ".claude", "skills", "add-module"));
        var sharedRule = File.ReadAllText(Path.Combine(templateRoot, "docs", "rules", "HS017.md"));
        var extension = File.ReadAllText(Path.Combine(templateRoot, "src", "MyApp", "Shared", "Persistence", "BuiltAtStartServiceCollectionExtensions.cs"));

        agents.Single(line => line.StartsWith("| `src/MyApp/Shared/Persistence/` |", StringComparison.Ordinal))
            .ShouldContain("`AddSingletonBuiltAtStart` builds a service when the application starts, such as reference data read from files, whose exception stops it (`add-module`).");
        MarkdownLines(agents).ShouldBeLessThan(150);
        sharedRule.ShouldContain("`AddSingletonBuiltAtStart` registers a service that the host builds when it starts");
        addModule.ShouldContain("\n## Values built when the application starts\n");
        addModule.ShouldContain("services.AddSingletonBuiltAtStart(provider => TaxationReference.From(provider.GetRequiredService<ReferenceCatalog>()));");
        addModule.ShouldContain("- Build a store while the services are registered, or read back from the `IServiceCollection` an instance that another module registered");
        extension.ShouldContain("services.AddTransient<IStartupFilter, BuildAtStart<TService>>();");
    }

    // PB-123: a test reads the exception that stopped the start of the application through app.StartFailure<TException>(), on an
    // AppFactory or an instance derived from it, which reads it in the logs of the host. BuiltAtStartTests uses it and keeps no logger
    // of its own, and add-module says that a test that replaces a store rebuilds every service built at start from it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AppFactory_reads_the_exception_that_stopped_the_start_of_the_application(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var integrationTests = Path.Combine(templateRoot, "tests", "MyApp.IntegrationTests");
        var appFactory = File.ReadAllText(Path.Combine(integrationTests, "AppFactory.cs"));
        var builtAtStartTests = File.ReadAllText(Path.Combine(integrationTests, "Shared", "Persistence", "BuiltAtStartTests.cs"));
        var addModule = SkillText(Path.Combine(templateRoot, ".claude", "skills", "add-module"));
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample);

        appFactory.ShouldContain("public static TException StartFailure<TException>(this WebApplicationFactory<Program> app) where TException : Exception");
        appFactory.ShouldContain("using var instance = app.WithWebHostBuilder(builder => builder.ConfigureLogging(logging => logging.AddProvider(logs)));");
        appFactory.ShouldContain("$\"StartFailure: the application started, without {typeof(TException).Name}.");
        appFactory.ShouldContain("$\"StartFailure: the start of the application failed with no {typeof(TException).Name}, but with \"");
        builtAtStartTests.ShouldContain("app.StartFailure<InvalidDataException>().Message.ShouldBe(\"data/2026/rates.json: $.rate is missing.\");");
        builtAtStartTests.ShouldContain("public void Tells_a_test_of_a_failed_start_that_the_application_started()");
        builtAtStartTests.ShouldContain("public void Tells_a_test_of_a_failed_start_the_exceptions_of_another_type_that_stopped_it()");
        builtAtStartTests.ShouldNotContain("ILoggerProvider");
        addModule.ShouldContain("rebuilds every service built at start from it, in its module and in the others: give that store data that every one of their "
            + "factories accepts, or register those services too, built from it");
        addModule.ShouldContain("app.StartFailure<ReferenceDataException>().Message.ShouldBe(\"data/2026/rates.json: $.rate is missing.\");");
        agents.Single(line => line.StartsWith("| `tests/MyApp.IntegrationTests/` |", StringComparison.Ordinal))
            .ShouldContain("`app.StartFailure<TException>()` reads the exception that stopped its start (`add-module`).");
        MarkdownLines(agents).ShouldBeLessThan(150);
    }

    // PB-126: add-aggregate says the third form of a domain service, a stateless sealed class built once at start that holds one
    // value object of parameters per module, the private records of a domain service, a shared value object that carries the steps
    // of a trace and a field added to an existing value object. add-slice says a filter that needs another, a repeated filter and
    // the filter of an enumeration, add-module the class of the codes of a module, the reader shared by the modules of one store
    // and a module that takes the results of others as parameters, AGENTS.md under 150 lines in both variants.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_says_the_form_of_a_service_that_holds_its_parameters_and_what_the_phase_2_of_Ottawa_wrote_alone(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample);
        var skills = Path.Combine(templateRoot, ".claude", "skills");
        var addAggregate = SkillText(Path.Combine(skills, "add-aggregate"));
        var addSlice = SkillText(Path.Combine(skills, "add-slice"));
        var addModule = SkillText(Path.Combine(skills, "add-module"));

        var composition = Section(addAggregate, "## A computation that composes several value objects");
        composition.ShouldContain("are `private` records nested in the class that uses them");
        composition.ShouldContain("is a stateless service instead: a `sealed class` of `src/MyApp.Domain/<Module>/` with `readonly` fields only, "
            + "built once when the application starts by a service of the public contract of its module, registered with `AddSingletonBuiltAtStart` (`add-module`)");
        composition.ShouldContain("Its constructor takes one value object of parameters per module that it composes, such as `BenefitsParameters` "
            + "for the benefits of a year, generated with `--fields`, never the dozens of values that these parameters hold.");
        composition.ShouldContain("public HouseholdBudget(TaxationParameters taxation, ChildcareParameters childcare, BenefitsParameters benefits)");
        composition.ShouldContain("private sealed record AdultFigures(Money NetIncome, ComputationTrace Trace);");
        composition.ShouldContain("A value object that several computations hold may carry the steps of the trace that the response shows");
        var addedField = Section(addAggregate, "### A field added to an existing value object");
        addedField.ShouldContain("No template changes the fields of a value object that exists.");
        addedField.ShouldContain("an optional last parameter with its default, such as `Workplace? workplace = null`, when its callers must keep their call");
        addedField.ShouldContain("one test per value that the rule refuses, and one of the default when the parameter is optional");

        addSlice.ShouldContain("- optional filter that needs another, such as `secondWorkplace` that a request gives only with `secondIncome`");
        addSlice.ShouldContain("`RuleFor(query => query.SecondWorkplace).Cascade(CascadeMode.Stop).Must((query, _) => query.SecondIncome is not null)`, "
            + "so that the 400 names it, `secondWorkplace`");
        addSlice.ShouldContain("- repeated filter, such as one `child` per child of a household (`?child=4&child=9`): a `string[]?` property of the query");
        addSlice.ShouldContain("each element with `RuleForEach`, whose error FluentValidation names with the index of the element, `Child[1]`, written `child[1]` in the 400");
        addSlice.ShouldContain("- filter of an enumeration of the domain, such as a `workplace` among `ottawa` and `gatineau`: a `string?` of the query, never the enumeration itself");

        addModule.ShouldContain("A static class of the contract, named after the module, such as `ComparisonNames`, holds the code of each member");
        addModule.ShouldContain("It belongs to the public contract of the module that owns the store, next to the store, such as a `ReferenceReader` beside `ReferenceCatalog`");
        addModule.ShouldContain("A module whose computation needs the results of other modules, such as benefits computed on the net income that the taxes "
            + "of a household give, takes them as parameters of its domain, and the service that composes the modules chains them");
        MarkdownLines(agents).ShouldBeLessThan(150);
    }

    // PB-135: add-aggregate says where the values that a module gives beside its parameters go, such as the citations of each value
    // (one value object of the module that composes per module composed), the header of one parameter per line beyond 120
    // characters, and the values that change on a date within a year: a period of effect held by each element of a list, the rules of
    // the sequence on the list, the coverage of the year checked by whoever knows the year. add-module says that another module may
    // read the class of the codes of a contract. Both descriptions name it, AGENTS.md gains no line in either variant.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_says_where_the_values_beside_parameters_the_periods_of_effect_and_the_codes_read_by_another_module_go(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample);
        var skills = Path.Combine(templateRoot, ".claude", "skills");
        var addAggregate = SkillText(Path.Combine(skills, "add-aggregate"));
        var addModule = SkillText(Path.Combine(skills, "add-module"));

        var composition = Section(addAggregate, "## A computation that composes several value objects");
        composition.ShouldContain("A module may give values beside its parameters that only the service that composes needs, such as the citations of each value");
        composition.ShouldContain("they go in one value object of the module that composes per module composed, which holds the parameters of that module "
            + "and those values, such as `CitedTaxation` in `Comparison`");
        composition.ShouldContain("--module Comparison --name CitedTaxation --fields Parameters:Taxation.TaxationParameters,OntarioValues:Sources.CitedValue[]");
        composition.ShouldContain("A list of these values that the computation cannot read empty refuses its empty list where the marker is");
        composition.ShouldContain("When the header of a constructor or of a method passes 120 characters, such as a value object of a dozen fields or a service "
            + "that composes four modules, write one parameter per line");
        composition.ShouldContain("public HouseholdBudget(\n    CitedTaxation taxation,\n");
        composition.IndexOf("A module may give values beside its parameters", StringComparison.Ordinal)
            .ShouldBeGreaterThan(composition.IndexOf("public HouseholdBudget(TaxationParameters taxation", StringComparison.Ordinal));

        var periods = Section(addAggregate, "### Values that change on a date within a year");
        addAggregate.IndexOf("\n### Values that change on a date within a year\n", StringComparison.Ordinal)
            .ShouldBeInRange(addAggregate.IndexOf("\n## A computation that composes several value objects\n", StringComparison.Ordinal),
                addAggregate.IndexOf("\n## A value object that several modules use\n", StringComparison.Ordinal));
        periods.ShouldContain("is a list whose elements each hold their period of effect and their values");
        periods.ShouldContain("--name EffectivePeriod --fields From:DateOnly,Until:DateOnly");
        periods.ShouldContain("--name ElectricityTariff --fields Periods:ElectricityPeriod[]");
        periods.ShouldContain("- The period of effect is a value object of its own, held by each element");
        periods.ShouldContain("- The rules of the sequence belong to the list, checked in the constructor of the value object that holds it: "
            + "each period starts on the day after the end of the previous one");
        periods.ShouldContain("`EffectivePeriod.CheckSequence(periods.Select(element => element.Period))`");
        periods.ShouldContain("- The coverage of the year is checked by whoever knows the year, such as the parameters of a year that hold the tariff");
        periods.ShouldContain("Their tests refuse a period that ends before it starts, a gap and an overlap between two periods, and a year that the list leaves uncovered");

        addModule.ShouldContain("Another module may read that class too, to check and translate a parameter that names a code of this module");
        addModule.ShouldContain("the class belongs to the public contract, which HS012 lets every module use");
        addModule.IndexOf("Another module may read that class too", StringComparison.Ordinal)
            .ShouldBeLessThan(addModule.IndexOf("\n## Values built when the application starts\n", StringComparison.Ordinal));

        SkillDescription(addAggregate).ShouldEndWith("for an enum, a domain service or periods of effect.");
        SkillDescription(addModule).ShouldContain("for the codes that its API reads and writes or that another module reads");
        MarkdownLines(agents).ShouldBeLessThan(150);

        static string SkillDescription(string skill) =>
            skill.Split('\n').Single(line => line.StartsWith("description: ", StringComparison.Ordinal))["description: ".Length..];
    }

    // PB-136: AGENTS.md and add-slice say that --route is relative to the group of the module and that --route / serves the group
    // itself. add-slice says how to change the response of a published slice, where a response shape that two slices serve goes, a
    // creation whose duplicate answers like a creation with its lock keyed on the unique value, two exclusive groups of filters and a
    // rule shared by two fields, the link to the request of a slice, and the tests that read several slices, which HS018.md splits by
    // slice too. add-module says that the class of the codes builds the link. AGENTS.md gains no line in either variant.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_says_the_route_of_the_group_and_how_published_slices_evolve(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample);
        var skills = Path.Combine(templateRoot, ".claude", "skills");
        var addSlice = SkillText(Path.Combine(skills, "add-slice"));
        var addModule = SkillText(Path.Combine(skills, "add-module"));
        var hs018 = File.ReadAllText(Path.Combine(templateRoot, "docs", "rules", "HS018.md"));

        string.Join('\n', agents).ShouldContain("Always pass `--route`, relative to the group of the module and named after the resource rather than the use case "
            + "(`--route versions`, not `import-schedule`), `--route /` for the group itself (`POST /waitlist` in the module `Waitlist`, "
            + "where `--route waitlist` maps `/waitlist/waitlist`)");
        addSlice.ShouldContain("the route of the endpoint relative to the group of the module");
        addSlice.ShouldContain("`--route /` maps the group itself, for a slice on the resource that the module is named after, such as `JoinWaitlist` "
            + "in the module `Waitlist`, whose `--route /` answers `POST /waitlist`, while `--route waitlist` would answer `POST /waitlist/waitlist`");

        var published = Section(addSlice, "## Changing the response of a published slice");
        published.ShouldContain("- A field added is optional, and left out of the response when it has no value: a nullable parameter of the DTO with "
            + "`[property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`");
        published.ShouldContain("A part added, such as a nested DTO or a list, is the same");
        published.ShouldContain("- The OpenAPI document of the API, `GET /openapi/v1.json`, gives the field as optional");
        published.ShouldContain("- A test keeps the responses of before: an integration test sends a request of before");

        var shared = Section(addSlice, "## A response shape that two slices of a module serve");
        shared.ShouldContain("each declare it in their own slice, under names of their own");
        shared.ShouldContain("a slice never uses a type of another slice (HS016), and a DTO never goes in the public contract of the module");

        var duplicate = Section(addSlice, "## A creation whose duplicate answers like a creation");
        duplicate.ShouldContain("never answers the 409 of the unique index");
        duplicate.ShouldContain("`await db.Database.ExecuteSqlAsync($\"SELECT pg_advisory_xact_lock({LockClass}, hashtext({address}))\", cancellationToken);`");
        duplicate.ShouldContain("never a lock on a constant alone, which would serialize every run of the command");
        duplicate.ShouldContain("`using var hold = app.HoldBeforeCommit<<Slice>Command>();`");
        duplicate.ShouldContain("`await app.WaitUntilAdvisoryLockOfClassAwaitedAsync(<Slice>Handler.LockClass, TestContext.Current.CancellationToken)`");
        addSlice.ShouldContain("follows [A creation whose duplicate answers like a creation](#a-creation-whose-duplicate-answers-like-a-creation)");

        addSlice.ShouldContain("- two groups of optional filters exclusive of each other, such as the dwelling of a tenant");
        addSlice.ShouldContain("is refused under each field of the group that the slice gained second");
        addSlice.ShouldContain("The domain refuses the same combination too, in the value object that the handler builds");
        addSlice.ShouldContain("`private void HomePrice(Expression<Func<CompareHouseholdsQuery, int?>> price) => RuleFor(price).InclusiveBetween(50_000, 10_000_000);`");

        var link = Section(addSlice, "## A link to the request of a slice");
        link.ShouldContain("is written by a method of the class of the codes of the contract of its module, such as `ComparisonNames.QueryOf(household)`");
        link.ShouldContain("runs the validator of the slice on it, which must pass");
        addModule.ShouldContain("The same class builds a link to the request of a slice of the module when the domain gives its values");
        addModule.IndexOf("The same class builds a link", StringComparison.Ordinal)
            .ShouldBeGreaterThan(addModule.IndexOf("Another module may read that class too", StringComparison.Ordinal));
        addModule.IndexOf("The same class builds a link", StringComparison.Ordinal)
            .ShouldBeLessThan(addModule.IndexOf("\n## Values built when the application starts\n", StringComparison.Ordinal));

        var several = Section(addSlice, "## Tests that read several slices");
        several.ShouldContain("is split by slice, as `docs/rules/HS018.md` says: one class per slice in the test folder of that slice");
        addSlice.ShouldContain("A test that reads the responses of several slices follows [Tests that read several slices](#tests-that-read-several-slices).");
        hs018.ShouldContain("A test that reads several slices, such as a test of the contract of the API that compares the responses of each slice "
            + "with the ones it served before, is split by slice: one class per slice in the folder of that slice");
        hs018.IndexOf("A test that reads several slices", StringComparison.Ordinal)
            .ShouldBeLessThan(hs018.IndexOf("\n## How slices and test folders are identified\n", StringComparison.Ordinal));

        var description = SkillDescription(addSlice);
        description.ShouldContain("when two slices share a use case or a response");
        description.ShouldContain("a filter repeated, of an enumeration, that needs or excludes another, a creation that hides its duplicate, a link to a request, "
            + "and to change a published response.");
        description.Length.ShouldBeLessThanOrEqualTo(1024);
        SkillDescription(addModule).ShouldContain("for a link to the request of one of its slices");
        MarkdownLines(agents).ShouldBeLessThan(150);

        static string SkillDescription(string skill) =>
            skill.Split('\n').Single(line => line.StartsWith("description: ", StringComparison.Ordinal))["description: ".Length..];
    }

    // The text of <markdown> from the heading <heading> to the next heading of the same level or above.
    private static string Section(string markdown, string heading)
    {
        var start = markdown.IndexOf("\n" + heading + "\n", StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0, $"No heading {heading}.");
        var level = heading.IndexOf(' ', StringComparison.Ordinal);
        var end = markdown.Length;
        foreach (var candidate in new[] { "\n## ", "\n### " }.Where(prefix => prefix.Length - 2 <= level))
        {
            var next = markdown.IndexOf(candidate, start + heading.Length + 1, StringComparison.Ordinal);
            if (next >= 0)
                end = Math.Min(end, next);
        }

        return markdown[start..end];
    }

    // The lines of <source> that the template keeps for --link id (<linkIsId>) or --link collection, the only condition of its files.
    private static string Branch(string source, bool linkIsId)
    {
        var kept = new List<string>();
        bool? inIdBranch = null;
        foreach (var line in source.Split('\n'))
        {
            switch (line.Trim())
            {
                case "#if (LinkIsId)":
                    inIdBranch = true;
                    break;
                case "#else":
                    inIdBranch = false;
                    break;
                case "#endif":
                    inIdBranch = null;
                    break;
                default:
                    if (inIdBranch is null || inIdBranch == linkIsId)
                        kept.Add(line);
                    break;
            }
        }
        return string.Join('\n', kept);
    }

    // PB-056: --reaction-only adds the reaction slice of an event that exists, which --force would overwrite with a blank event.
    [Fact]
    public void Event_item_template_adds_a_reaction_alone_to_an_event_that_exists()
    {
        var root = EventTemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var config = template.RootElement;

        host.RootElement.GetProperty("symbolInfo").GetProperty("ReactionOnly").GetProperty("longName").GetString().ShouldBe("reaction-only");
        config.GetProperty("symbols").GetProperty("ReactionOnly").GetProperty("datatype").GetString().ShouldBe("bool");
        config.GetProperty("symbols").GetProperty("Accepted").GetProperty("value").GetString()!.ShouldContain("(HasReaction || !ReactionOnly)");
        var modifier = config.GetProperty("sources")[0].GetProperty("modifiers").EnumerateArray()
            .Single(candidate => candidate.GetProperty("condition").GetString() == "(ReactionOnly)");
        modifier.GetProperty("exclude").EnumerateArray().Select(glob => glob.GetString()).ShouldBe(["src/MyApp.Domain/**/*"]);
        var postActions = config.GetProperty("postActions").EnumerateArray().ToArray();
        postActions.ShouldContain(action => action.GetProperty("id").GetString() == "refuseReactionOnlyWithoutReaction");
        postActions.Single(action => action.GetProperty("id").GetString() == "warnNotPastFact")
            .GetProperty("condition").GetString()!.ShouldContain("!ReactionOnly");
        File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ReactionModule", "ReactionSlice", "ReactionSliceTests.cs"))
            .ShouldContain("#if (ReactionOnly)");
        SkillText(Path.Combine(TemplateRoot(FindRepositoryRoot()), ".claude", "skills", "add-domain-event"))
            .ShouldContain("--reaction-only");
    }

    private static bool Matches(JsonElement symbols, string symbol, string source) =>
        Regex.IsMatch(source, symbols.GetProperty(symbol).GetProperty("parameters").GetProperty("pattern").GetString()!);

    // In the repository, the template holds the token in place of the version, in its reference to the analyzers and in its tool entry only.
    [Fact]
    public void Template_holds_the_version_token_where_it_pins_the_analyzers_and_the_tool()
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var reference = File.ReadAllText(Path.Combine(templateRoot, "Directory.HardSlice.props"));
        var packages = File.ReadAllText(Path.Combine(templateRoot, "Directory.Packages.props"));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(templateRoot, ".config", "dotnet-tools.json")));

        AnalyzerReferenceVersion(reference).ShouldBe(VersionToken);
        Regex.Count(reference, VersionToken).ShouldBe(1);
        packages.ShouldNotContain(VersionToken);
        XDocument.Parse(packages).Descendants().Select(element => (string?)element.Attribute("Include")).ShouldNotContain("HardSlice.Analyzers");
        manifest.RootElement.GetProperty("tools").EnumerateObject()
            .Where(tool => tool.Value.GetProperty("version").GetString() == VersionToken)
            .Select(tool => tool.Name)
            .ShouldBe(["hardslice.tool"]);
    }

    // BookingsReferenceTests compiles the template against the repository's versions: they must not drift apart.
    [Fact]
    public void Packages_declared_by_both_the_repository_and_the_template_share_the_same_version()
    {
        var repositoryRoot = FindRepositoryRoot();
        var repositoryVersions = PackageVersions(Path.Combine(repositoryRoot, "Directory.Packages.props"));
        var templateVersions = PackageVersions(Path.Combine(TemplateRoot(repositoryRoot), "Directory.Packages.props"));

        repositoryVersions.Keys.Intersect(templateVersions.Keys).ShouldNotBeEmpty();
        repositoryVersions
            .Where(package => templateVersions.TryGetValue(package.Key, out var templateVersion) && templateVersion != package.Value)
            .Select(package => $"{package.Key}: repository {package.Value}, template {templateVersions[package.Key]}")
            .ShouldBeEmpty();
    }

    // PB-060: the application owns Directory.Packages.props, which brings HardSlice.Analyzers from the protected Directory.HardSlice.props
    // by an unconditional import, and the tests of a generated solution can set and advance a FakeTimeProvider (docs/rules/HS010.md).
    [Fact]
    public void Template_imports_the_analyzers_from_a_protected_file_and_gives_its_tests_a_fake_clock()
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var packages = XDocument.Load(Path.Combine(templateRoot, "Directory.Packages.props"));

        packages.Root!.Elements("Import").Select(import => ((string?)import.Attribute("Project"), (string?)import.Attribute("Condition")))
            .ShouldBe([("$(MSBuildThisFileDirectory)Directory.HardSlice.props", null)]);
        PackageVersions(Path.Combine(templateRoot, "Directory.Packages.props")).ShouldContainKey("Microsoft.Extensions.TimeProvider.Testing");
        foreach (var project in new[] { "MyApp.Tests", "MyApp.IntegrationTests" })
        {
            XDocument.Load(Path.Combine(templateRoot, "tests", project, $"{project}.csproj")).Descendants("PackageReference")
                .Select(reference => (string?)reference.Attribute("Include"))
                .ShouldContain("Microsoft.Extensions.TimeProvider.Testing", $"{project} does not reference the package of FakeTimeProvider.");
        }
    }

    // dotnet-ef must match the EF Core design-time and runtime packages it drives, or migrations may not load.
    [Fact]
    public void Template_dotnet_ef_tool_matches_its_EF_Core_packages()
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var templateVersions = PackageVersions(Path.Combine(templateRoot, "Directory.Packages.props"));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(templateRoot, ".config", "dotnet-tools.json")));
        var toolVersion = manifest.RootElement.GetProperty("tools").GetProperty("dotnet-ef").GetProperty("version").GetString();

        templateVersions["Microsoft.EntityFrameworkCore.Design"].ShouldBe(toolVersion);
        templateVersions["Microsoft.EntityFrameworkCore.Relational"].ShouldBe(toolVersion);
    }

    // PB-125: the paragraph of the protected files writes one sentence per line, rendered as one paragraph, so that a project that
    // changed one sentence meets at its upgrade a conflict of that sentence alone, never of the whole paragraph (Ottawa vs Gatineau,
    // 2.H: two versions of 900 characters). An agent runs the upgrade when its task asks for it, on the conditions of Ottawa, and
    // the help of the tool, Getting started and Agent loop say the same: none of them keeps "a maintainer runs it, never an agent".
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Protected_files_paragraph_holds_one_sentence_per_line_and_lets_an_agent_run_the_upgrade_its_task_asks_for(bool noSample)
    {
        var repositoryRoot = FindRepositoryRoot();
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(TemplateRoot(repositoryRoot), "AGENTS.md")), noSample);
        var paragraph = ProtectedFilesParagraph(agents);

        paragraph.Length.ShouldBe(8);
        foreach (var sentence in paragraph)
        {
            sentence.ShouldEndWith(".");
            Regex.IsMatch(sentence, @"\. [A-Z]").ShouldBeFalse($"'{sentence}' holds more than one sentence.");
        }

        paragraph[3..7].ShouldBe([
            "Run `dotnet hardslice upgrade`, which rewrites them from a newer template, only when the task asks for it, from a git tree without changes, then the `dotnet new install` of its last line.",
            "Resolve its conflicts in the files of the application alone, and never edit a protected file by hand.",
            "Commit its result alone, in a commit that lists every protected file it changed, for a maintainer to review.",
            "Never run it on your own initiative.",
        ]);
        MarkdownLines(paragraph).ShouldBe(1);
        MarkdownLines(agents).ShouldBe(agents.Length - paragraph.Length + 1);

        foreach (var page in new[] { "docs/getting-started.md", "docs/agent-loop.md", "src/HardSlice.Tool/README.md", "src/HardSlice.Templates/README.md" })
        {
            var text = File.ReadAllText(Path.Combine(repositoryRoot, page));
            text.ShouldNotContain("never an agent", Case.Sensitive, $"{page} still reserves the upgrade to a maintainer.");
            text.ShouldContain("only when its task asks for it", Case.Sensitive, $"{page} does not say when an agent runs the upgrade.");
        }

        string.Join('\n', agents).ShouldNotContain("a maintainer does");
    }

    // AGENTS.md as generated with and without --no-sample: test-template.sh checks the paths of each generated variant.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_is_short_and_every_path_it_cites_exists_in_the_template(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var lines = AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample);
        var agents = string.Join('\n', lines);

        MarkdownLines(lines).ShouldBeLessThan(150, "AGENTS.md must stay short enough for an agent to keep in context.");
        agents.ShouldNotContain("<!--#", customMessage: "AGENTS.md uses a template condition other than (NoSample) or (!NoSample).");
        if (noSample)
            agents.ShouldNotContain("Booking", Case.Insensitive, "AGENTS.md generated with --no-sample must not mention the Bookings sample.");

        // Placeholder paths such as 'src/MyApp/Features/<Module>/' are conventions, not files.
        var citedPaths = Regex.Matches(agents, @"`(?<path>(?:src|tests|docs|scripts)/[^`<>\s]*|[\w.]+\.props)`")
            .Select(match => match.Groups["path"].Value)
            .Distinct()
            .ToArray();

        citedPaths.ShouldContain("scripts/check.sh");
        citedPaths.ShouldContain("scripts/check.ps1");
        citedPaths.ShouldContain("docs/rules/HS016.md");
        // Forbidden names protected files that the template does not ship, so that an agent never creates one.
        citedPaths
            .Except(["Directory.Solution.props"])
            .Where(path => !File.Exists(Path.Combine(templateRoot, path)) && !Directory.Exists(Path.Combine(templateRoot, path)))
            .ShouldBeEmpty("AGENTS.md cites paths that the generated solution does not contain.");
    }

    // PB-178: the hooks cost 15.6 hours of waiting on three real projects and never caught a broken rule at the end of a turn that the build
    // had not shown: the template has none, for any CLI.
    [Fact]
    public void The_template_declares_no_hook_for_any_agent()
    {
        var root = TemplateRoot(FindRepositoryRoot());

        foreach (var file in HardSlice.Tool.RetiredHooks.Files)
            File.Exists(Path.Combine(root, file)).ShouldBeFalse(file);
    }

    // PB-173: every instruction that the generated solution gives an agent asks for the targeted check, once, never for the full
    // check, and AGENTS.md, under 150 lines in both variants, says where the full check runs.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AGENTS_asks_an_agent_for_the_check_of_what_changed_and_says_where_the_full_check_runs(bool noSample)
    {
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(TemplateRoot(FindRepositoryRoot()), "AGENTS.md")), noSample);
        var text = string.Join('\n', agents);

        MarkdownLines(agents).ShouldBeLessThan(150);
        text.ShouldContain("\nbash scripts/check.sh --changed     # macOS, Linux, Git Bash\npwsh scripts/check.ps1 --changed    # Windows, PowerShell\n");
        text.ShouldContain("**You are not done until the check script exits 0.**");
        text.ShouldContain("Run it once, when the whole task is done, before you commit or hand back, then again only after a fix.");
        text.ShouldNotContain("dotnet hardslice hook");
        text.ShouldContain("Do not run the full check, the same script without argument, on top of it: CI runs it, and the pre-commit hook where it is on.");
        text.ShouldContain("`.githooks/pre-commit` runs `scripts/check.sh --commit`, the full check unless it already passed on the same files");
        text.ShouldContain("CI, `.github/workflows/hardslice.yml`, runs the full check on every push to `main` and every pull request");
    }

    [Fact]
    public void Every_other_instruction_for_an_agent_asks_for_the_check_of_what_changed()
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var skills = Directory.GetFiles(Path.Combine(templateRoot, ".claude", "skills"), "SKILL.md", SearchOption.AllDirectories);
        var sheets = Directory.GetFiles(Path.Combine(templateRoot, "docs", "rules"), "HS*.md");
        string[] instructions = [.. new[] { ".claude/CLAUDE.md", ".github/copilot-instructions.md", "GEMINI.md" }.Select(file => Path.Combine(templateRoot, file)), .. skills];

        skills.Length.ShouldBe(6);
        foreach (var file in instructions)
        {
            var text = File.ReadAllText(file);
            text.ShouldContain("scripts/check.sh --changed", customMessage: file);
            Regex.Matches(text, @"scripts/check\.(?:sh|ps1)(?! --(?:changed|build))").ShouldBeEmpty($"{file} asks for the full check.");
        }

        foreach (var skill in skills)
            File.ReadAllText(skill).ShouldContain("(../../../AGENTS.md#verify) says", customMessage: skill);
        sheets.Length.ShouldBeGreaterThan(20);
        foreach (var sheet in sheets)
        {
            // The steps of the sheet, not the sentence that says what the skill does.
            var steps = File.ReadAllLines(sheet).Where(line => Regex.IsMatch(line, @"^(?:\d+\. |Then ).*\brun the check script\b", RegexOptions.IgnoreCase)).ToArray();
            steps.ShouldNotBeEmpty(sheet);
            steps.ShouldAllBe(line => line.Contains("`--changed`", StringComparison.Ordinal), sheet);
        }
    }

    // PB-048: the pre-commit hook and the CI of the generated solution run the check script, the CI without argument, always whole, and
    // the hook with --commit, which skips a check that already passed on the same files (PB-172), and the CI uses the
    // actions of the CI of this repository at the same pins, which its generated-workflow job reproduces on the generated solution.
    [Fact]
    public void Pre_commit_hook_and_CI_run_the_check_script_with_the_pinned_actions_of_the_repository()
    {
        var repositoryRoot = FindRepositoryRoot();
        var templateRoot = TemplateRoot(repositoryRoot);
        var preCommit = File.ReadAllText(Path.Combine(templateRoot, ".githooks", "pre-commit"));
        var workflow = File.ReadAllText(Path.Combine(templateRoot, ".github", "workflows", "hardslice.yml"));
        var repositoryPins = ActionPins(File.ReadAllText(Path.Combine(repositoryRoot, ".github", "workflows", "ci.yml")));

        preCommit.ShouldStartWith("#!/usr/bin/env bash\n");
        preCommit.ShouldContain("check=\"$(dirname \"${BASH_SOURCE[0]}\")/../scripts/check.sh\"");
        preCommit.ShouldContain("\nunset $(git rev-parse --local-env-vars)\n");
        preCommit.ShouldContain("if ! bash \"$check\" --commit; then");
        Regex.Matches(workflow, @"^\s+run: (?<command>.+)$", RegexOptions.Multiline).Select(match => match.Groups["command"].Value.TrimEnd())
            .ShouldBe(["|", "bash scripts/check.sh", "|"]);
        // PB-159, Brenier 2 and 20: no paths-ignore under on, which would leave a pull request waiting for a required check that never
        // starts. The job check reads ci.pathsIgnore of hardslice.json and skips the SDK and the check, never itself.
        Regex.IsMatch(workflow, @"^\s+paths(-ignore)?:", RegexOptions.Multiline).ShouldBeFalse();
        workflow.ShouldContain("jq --raw-output '.ci.pathsIgnore // [] | .[]' hardslice.json");
        Regex.Matches(workflow, @"^\s+if: steps\.changes\.outputs\.check != 'false'$", RegexOptions.Multiline).Count.ShouldBe(2);
        workflow.ShouldContain("        if: steps.changes.outputs.check != 'false'\n        run: bash scripts/check.sh\n");
        // PB-053: without shell: bash, a runner runs bash -e without pipefail, and a failing git diff would feed protected nothing.
        workflow.ShouldContain("\ndefaults:\n  run:\n    shell: bash\n");
        Regex.Matches(workflow, @"^\s+shell:", RegexOptions.Multiline).Count.ShouldBe(1, "Every run step of the CI of the template runs with shell: bash.");
        var templatePins = ActionPins(workflow);
        templatePins.Length.ShouldBe(Regex.Matches(workflow, "uses:").Count, "Every action of the CI of the template is pinned by its full commit SHA.");
        templatePins.Select(pin => pin.Action).Distinct().ShouldBe(["actions/checkout", "actions/setup-dotnet"]);
        templatePins.ShouldAllBe(pin => repositoryPins.Contains(pin), "The CI of the template must use the actions of the CI of the repository at the same pins.");
    }

    private static (string Action, string Sha, string Version)[] ActionPins(string workflow) =>
        Regex.Matches(workflow, @"uses: (?<action>[\w-]+/[\w-]+)@(?<sha>[0-9a-f]{40}) # (?<version>v[\d.]+)$", RegexOptions.Multiline)
            .Select(match => (match.Groups["action"].Value, match.Groups["sha"].Value, match.Groups["version"].Value))
            .ToArray();

    // docs/agents/support.md: Claude Code reads AGENTS.md only through an import once a CLAUDE.md exists, Gemini CLI through
    // @./AGENTS.md, Copilot reads it natively. CLAUDE.md lives in .claude/, which Copilot does not read: at the root, Copilot would
    // expand its import and load AGENTS.md twice. Copilot merges GEMINI.md too: each file names the CLI it is for before anything else.
    [Theory]
    [InlineData(".claude/CLAUDE.md", "For Claude Code only.", "@../AGENTS.md")]
    [InlineData("GEMINI.md", "For Gemini CLI only.", "@./AGENTS.md")]
    [InlineData(".github/copilot-instructions.md", "For GitHub Copilot only.", null)]
    public void Agent_instruction_file_names_its_CLI_first_and_imports_AGENTS_md_by_the_mechanism_of_that_CLI(
        string file, string firstSentence, string? import)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var lines = File.ReadAllLines(Path.Combine(templateRoot, file));
        var text = lines.Where(line => line.Length > 0 && !line.StartsWith('#')).ToArray();

        File.Exists(Path.Combine(templateRoot, "CLAUDE.md")).ShouldBeFalse("A CLAUDE.md at the root makes Copilot load AGENTS.md twice: it lives in .claude/.");

        text[0].ShouldStartWith(firstSentence);
        var imports = lines.Where(line => line.TrimStart().StartsWith('@')).ToArray();
        if (import is null)
            imports.ShouldBeEmpty($"{file} must not import AGENTS.md, which its CLI already reads.");
        else
            imports.ShouldBe([import]);
    }

    // The instruction files hold only what is specific to their CLI: a golden rule or a rule identifier belongs to AGENTS.md alone.
    [Theory]
    [MemberData(nameof(AgentInstructionFiles))]
    public void Agent_instruction_file_copies_no_golden_rule_of_AGENTS_md(string file)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var instructions = File.ReadAllText(Path.Combine(templateRoot, file));
        var goldenRules = File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md"))
            .SkipWhile(line => line != "## Golden rules")
            .Skip(1)
            .TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal) && !line.StartsWith("<!--#", StringComparison.Ordinal))
            .Where(line => Regex.IsMatch(line, @"^\d+\. "))
            .ToArray();

        goldenRules.Length.ShouldBeGreaterThan(5);
        Regex.Matches(instructions, @"HS\d{3}").Select(match => match.Value).ShouldBeEmpty($"{file} names a HardSlice rule: rules belong to AGENTS.md.");
        goldenRules
            .SelectMany(rule => Regex.Split(Regex.Replace(rule, @"^\d+\. ", ""), @"(?<=[.:;])\s+"))
            .Select(sentence => sentence.Trim().TrimEnd('.', ':', ';'))
            .Where(sentence => sentence.Length >= 20)
            .Where(sentence => instructions.Contains(sentence, StringComparison.OrdinalIgnoreCase))
            .ShouldBeEmpty($"{file} copies golden rules of AGENTS.md.");
    }

    // PB-056: the Agent kit of AGENTS.md lists the skills once; an instruction file links to it instead of keeping a copy that drifts.
    [Theory]
    [MemberData(nameof(AgentInstructionFiles))]
    public void Agent_instruction_file_links_to_the_agent_kit_instead_of_listing_the_skills(string file)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var instructions = File.ReadAllText(Path.Combine(templateRoot, file));

        instructions.ShouldContain("AGENTS.md#agent-kit)");
        SkillNames.Where(skill => instructions.Contains(skill, StringComparison.Ordinal))
            .ShouldBeEmpty($"{file} lists skills that the Agent kit of AGENTS.md already lists.");
    }

    // PB-065: the slice templates take the route of the slice from --route and call it under <Module>Module.Route, the group of a
    // module created with its own --route included: the agent kit asks for --route every time and no longer to change the tests.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_asks_for_the_route_of_every_slice_and_no_change_of_the_route_of_its_tests(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = string.Join('\n', AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample));
        var addSlice = SkillText(Path.Combine(templateRoot, ".claude", "skills", "add-slice"));
        var addModule = SkillText(Path.Combine(templateRoot, ".claude", "skills", "add-module"));

        agents.ShouldContain("Always pass `--route`, relative to the group of the module and named after the resource rather than the use case");
        addSlice.ShouldContain("Always pass `--route` to a slice with an endpoint, the route of the endpoint relative to the group of the module, named after the resource");
        addSlice.ShouldContain("--module <Module> --name <Slice> --route <route>");
        addSlice.ShouldContain("--aggregate <Aggregate> --route <route>");
        addSlice.ShouldContain("The generated tests call the route of the slice under `<Module>Module.Route`, the group of the module.");
        addModule.ShouldContain("The contract holds it in its constant `Route`");
        foreach (var text in new[] { agents, addSlice, addModule })
            text.ShouldNotContain("change `Route`");
    }

    // PB-073: no template ships a placeholder for an empty folder. The templates that fill a folder create it, and none deletes a
    // .gitkeep that an earlier template would have left there.
    [Fact]
    public void Templates_ship_no_placeholder_that_a_later_template_would_leave_behind()
    {
        var content = Path.Combine(FindRepositoryRoot(), "src", "HardSlice.Templates", "content");

        Directory.EnumerateFiles(content, ".gitkeep", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(content, file).Replace('\\', '/'))
            .ShouldBeEmpty();
    }

    // PB-134: no file that an item template generates starts with a blank line, whatever the options: a script anchored on the start
    // of a generated file, such as one that puts a using before the namespace of a contract, then finds its first line of code there.
    // A blank line is refused while no line of code may have come before it: a line between #if and #endif counts only for its branch,
    // and after #endif only when every branch of a chain that ends with #else wrote one.
    [Fact]
    public void Item_templates_generate_no_file_that_starts_with_a_blank_line()
    {
        var content = Path.Combine(FindRepositoryRoot(), "src", "HardSlice.Templates", "content");
        var files = Directory.EnumerateDirectories(content)
            .Where(template => Path.GetFileName(template) != "hardslice-api")
            .SelectMany(template => Directory.EnumerateFiles(template, "*", SearchOption.AllDirectories))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}.template.config{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToArray();

        files.Length.ShouldBeGreaterThan(20);
        files.Where(file => MayStartWithBlankLine(File.ReadAllLines(file)))
            .Select(file => Path.GetRelativePath(content, file).Replace('\\', '/'))
            .ShouldBeEmpty();
    }

    [Theory]
    [InlineData("namespace A;\n\nclass B;", false)]
    [InlineData("\nnamespace A;", true)]
    [InlineData("#if (X)\nusing B;\n#endif\n\nnamespace A;", true)]
    [InlineData("#if (X)\nusing B;\n\n#endif\nnamespace A;", false)]
    [InlineData("#if (X)\nusing B;\n#else\nusing C;\n#endif\n\nnamespace A;", false)]
    [InlineData("#if (X)\nusing B;\n#elif (Y)\nusing C;\n#endif\n\nnamespace A;", true)]
    [InlineData("#if (X)\n#if (Y)\nusing B;\n#endif\nusing C;\n#else\nusing D;\n#endif\n\nnamespace A;", false)]
    [InlineData("#if (X)\n\nusing B;\n#endif\nnamespace A;", true)]
    public void A_blank_line_that_may_come_first_is_found(string text, bool found) =>
        MayStartWithBlankLine(text.Split('\n')).ShouldBe(found);

    // Whether a blank line of the template may be the first line of the file that dotnet new writes.
    private static bool MayStartWithBlankLine(IEnumerable<string> lines)
    {
        // Per open #if: whether code came before it, whether every branch closed so far wrote code, and whether the chain has an #else.
        var chains = new Stack<(bool Before, bool EveryBranch, bool HasElse)>();
        var written = false;
        foreach (var line in lines.Select(line => line.Trim()))
        {
            if (line.StartsWith("#if", StringComparison.Ordinal))
            {
                chains.Push((written, true, false));
            }
            else if (line.StartsWith("#elif", StringComparison.Ordinal) || line.StartsWith("#else", StringComparison.Ordinal))
            {
                var chain = chains.Pop();
                chains.Push((chain.Before, chain.EveryBranch && written, chain.HasElse || line.StartsWith("#else", StringComparison.Ordinal)));
                written = chain.Before;
            }
            else if (line.StartsWith("#endif", StringComparison.Ordinal))
            {
                var chain = chains.Pop();
                written = chain.Before || (chain.HasElse && chain.EveryBranch && written);
            }
            else if (line.Length == 0)
            {
                if (!written)
                    return true;
            }
            else
            {
                written = true;
            }
        }

        return false;
    }

    // PB-073: the agent kit says that hardslice-module creates the contract alone, and that the templates of the aggregates and
    // slices create the other folders of the module: an agent never keeps an empty folder with a .gitkeep.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_says_that_the_templates_of_the_module_create_its_folders(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = string.Join('\n', AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample));
        var addModule = SkillText(Path.Combine(templateRoot, ".claude", "skills", "add-module"));

        if (noSample)
            agents.ShouldContain("the public contract `src/MyApp/Features/<Module>/<Module>Module.cs` alone: the templates below create the folder of its domain and its test folders.");
        addModule.ShouldContain("`hardslice-module` creates the contract alone, and the templates of its aggregates and slices create the folders of its domain and of its tests as they fill them");
        addModule.ShouldContain("create an empty folder of the module ahead of its files, with a `.gitkeep` or otherwise");
    }

    // PB-063: a command without parameters has no validator (HS013) nor invalid request, and a command handler may read from outside
    // through the services of its module, but an effect that a rollback must cancel has no mechanism in the solution yet.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_says_how_a_command_without_parameters_is_tested_and_what_a_command_handler_may_do_outside(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = string.Join('\n', AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample));
        var addSlice = SkillText(Path.Combine(templateRoot, ".claude", "skills", "add-slice"));

        agents.ShouldContain("an invalid request included for a command with parameters.");
        agents.ShouldContain("The tests of a command without parameters cover a failure of the domain, or its success, instead");
        agents.ShouldContain("`--parameters none` for a command without parameters");
        agents.ShouldContain("A command without parameters, an empty record, has none: never an empty validator;");
        agents.ShouldContain("A command handler may read from outside, such as a download or a file, through services its module registers, such as `IHttpClientFactory`");
        agents.ShouldContain("An effect it has outside survives a rollback, so it must stay harmless then");
        // PB-143: an effect that a rollback must cancel is produced after the commit, by an after-commit handler.
        agents.ShouldContain("never happens in a command, a query or a reaction (HS020): the aggregate raises a domain event, and an after-commit handler produces the effect once the command has committed (`add-domain-event`).");
        agents.ShouldNotContain("has no mechanism in this solution yet");
        addSlice.ShouldContain("- command without parameters, such as an import that reads its source from the configuration: generated with `--parameters none`, it is an empty record");
        addSlice.ShouldNotContain("delete the validator");
        addSlice.ShouldContain("A command without parameters has no invalid request: its integration tests assert its success, and a failure of the domain");
        addSlice.ShouldContain("- command that reads from outside, such as a download or a file: the handler injects what it needs, registered in `Add<Module>Module`");
        addSlice.ShouldContain("is never produced by the command: its aggregate raises a domain event, and an after-commit handler produces the effect once the command has committed, as [An external effect after the commit](../add-domain-event/SKILL.md#an-external-effect-after-the-commit)");
        addSlice.ShouldNotContain("has no mechanism in this solution yet: stop and tell the user instead of writing it;");
    }

    // PB-072: a command may save a root early to write its children in bulk after it, through the connection and the transaction of
    // AppDbContext, under immediate foreign keys and with a longer timeout for that command only. No bulk helper is generated.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_says_when_a_command_writes_children_in_bulk(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = string.Join('\n', AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample));
        var skills = Path.Combine(templateRoot, ".claude", "skills");
        var addAggregate = SkillText(Path.Combine(skills, "add-aggregate"));
        var addSlice = SkillText(Path.Combine(skills, "add-slice"));

        agents.ShouldContain("Save early only to translate a database error into a domain exception, or to save a root before a bulk write of its "
            + "children in the same transaction, as `add-aggregate` details.");
        agents.ShouldContain("A command handler never calls `SaveChangesAsync`: each command runs in one transaction that the pipeline saves and commits");
        addAggregate.ShouldContain("\n## Children written in bulk\n");
        addAggregate.ShouldContain("The solution generates no helper for it");
        addAggregate.ShouldContain("2. Add the root, then save it early, before the first child");
        addAggregate.ShouldContain("through the connection of `AppDbContext`, which already holds the transaction of the command");
        addAggregate.ShouldContain("Never open a connection or a transaction of your own");
        addAggregate.ShouldContain("4. Keep the foreign key to the root immediate");
        addAggregate.ShouldContain("Never make it `DEFERRABLE INITIALLY DEFERRED` nor remove it to write the children first");
        addAggregate.ShouldContain("gets a longer timeout in that command only: the `Timeout` of the importer for a `COPY`, `db.Database.SetCommandTimeout(...)`");
        addAggregate.ShouldContain("- Write children in bulk before their root, through a connection or a transaction of your own, or under a deferred or a missing foreign key.");
        addSlice.ShouldContain("It never calls `SaveChangesAsync`, except to save early as the cases below say");
        addSlice.ShouldContain("as [Children written in bulk](../add-aggregate/SKILL.md#children-written-in-bulk) of `add-aggregate` details;");
        Directory.EnumerateFiles(Path.Combine(templateRoot, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => File.ReadAllText(file).Contains("BeginBinaryImport", StringComparison.Ordinal))
            .ShouldBeEmpty("Bulk writes are documented in add-aggregate, never generated.");
    }

    // PB-085: a migration scaffolded on a table that holds rows loses them. add-aggregate says how to rewrite it as a conversion in
    // both directions, under a longer timeout for that run only and tried on a copy of the data, and how to map private fields
    // behind the read-only view that HS007 expects. AGENTS.md sends there from "Changing the database". The pack copies the skill
    // into .agents/skills/ as is, which the test of the pack checks.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_says_how_to_change_the_shape_of_stored_rows_and_to_map_private_fields(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample);
        var addAggregate = SkillText(Path.Combine(templateRoot, ".claude", "skills", "add-aggregate"));

        var database = agents.SkipWhile(line => line != "## Changing the database").TakeWhile(line => line != "## Running the API").ToArray();
        database.Single(line => line.StartsWith("2. After any mapping change, add a migration.", StringComparison.Ordinal))
            .ShouldContain("Read the migration before applying it: the change of a table that holds rows comes as drops and adds that lose them, "
                + "to rewrite as a conversion in both directions, and a state stored in another shape than the one the entity shows maps "
                + "private fields, as `add-aggregate` details.");
        MarkdownLines(agents).ShouldBeLessThan(150);

        addAggregate.ShouldContain("Also use when a mapping changes a table that already holds rows, when an entity stores its state in another shape");
        addAggregate.ShouldContain("A change of a table that already holds rows follows [Changing the shape of stored rows](#changing-the-shape-of-stored-rows).");
        addAggregate.ShouldContain("lives in private fields, as [Mapping private fields](#mapping-private-fields) says.");

        var reshape = Section(addAggregate, "## Changing the shape of stored rows");
        reshape.ShouldContain("1. Read `Up` and `Down` of the generated migration before applying it anywhere.");
        reshape.ShouldContain("An operation was scaffolded that may result in the loss of data.");
        reshape.ShouldContain("2. Rewrite the loss as a conversion, in SQL through `migrationBuilder.Sql`:");
        reshape.ShouldContain("fill it from the old one with `INSERT INTO ... SELECT ...`");
        reshape.ShouldContain("3. Write the `Down` that converts back");
        reshape.ShouldContain("the loss is a decision: ask the user before writing it");
        reshape.ShouldContain("Apply it with a longer timeout for that run only, in the connection string that `dotnet ef database update` receives: "
            + "`dotnet ef database update --project src/MyApp --connection \"<connection string>;Command Timeout=600\"`. Never raise it in "
            + "the configuration nor in the code of the application");
        reshape.ShouldContain("5. Try it on a copy of the data, in both directions, before a database that matters.");
        reshape.ShouldContain("which runs `Down`");

        var privateFields = Section(addAggregate, "## Mapping private fields");
        privateFields.ShouldContain("HS007 accepts private fields, and EF Core reads and writes them by their names.");
        privateFields.ShouldContain("builder.PrimitiveCollection<string[]>(\"_stopIds\").HasColumnName(\"StopIds\").IsRequired();");
        privateFields.ShouldContain("builder.Property<DateTimeOffset?>(\"_plannedAt\").HasColumnName(\"PlannedAt\");");
        privateFields.ShouldContain("public IReadOnlyList<TripStop> Stops => [..");
        privateFields.ShouldContain("builder.Ignore(trip => trip.Stops);");
        privateFields.ShouldContain("never the array itself, which a caller could change: HS007 forbids a public mutable object.");

        addAggregate.ShouldContain("- Apply a migration that drops or changes a table holding rows without converting them, in both directions, or raise the "
            + "command timeout in the connection string of the application.");
        addAggregate.ShouldContain("- Make a mapped private field public, or show the array it holds, so that a slice or a test reaches it.");
        addAggregate.IndexOf("\n## Changing the shape of stored rows\n", StringComparison.Ordinal)
            .ShouldBeLessThan(addAggregate.IndexOf("\n## Never\n", StringComparison.Ordinal));
        addAggregate.IndexOf("\n## Mapping private fields\n", StringComparison.Ordinal)
            .ShouldBeLessThan(addAggregate.IndexOf("\n## Never\n", StringComparison.Ordinal));

        static string Section(string markdown, string heading)
        {
            var start = markdown.IndexOf($"\n{heading}\n", StringComparison.Ordinal);
            start.ShouldBeGreaterThan(0, $"add-aggregate has no section '{heading}'.");
            var end = markdown.IndexOf("\n## ", start + heading.Length + 1, StringComparison.Ordinal);
            return markdown[start..(end < 0 ? markdown.Length : end)];
        }
    }

    // PB-101: add-aggregate documents an aggregate written once, a value object stored in the row of its entity and rows deleted in
    // bulk, without any template option nor diagnostic. AGENTS.md sends there from "Changing the database", and HS012 from its
    // sentence on ExecuteDelete. The pack copies add-aggregate into .agents/skills/ as is, which the test of the pack checks.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_says_how_to_keep_an_aggregate_written_once_map_a_value_object_in_its_row_and_delete_rows_in_bulk(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample);
        var addAggregate = SkillText(Path.Combine(templateRoot, ".claude", "skills", "add-aggregate"));
        var hs012 = File.ReadAllText(Path.Combine(templateRoot, "docs", "rules", "HS012.md"));

        string[] headings = ["## An aggregate that never changes", "## A value object stored in the row of its entity", "## Rows deleted in bulk"];
        foreach (var heading in headings)
            addAggregate.IndexOf($"\n{heading}\n", StringComparison.Ordinal)
                .ShouldBeInRange(0, addAggregate.IndexOf("\n## Never\n", StringComparison.Ordinal), $"add-aggregate has no section '{heading}' before Never.");

        var database = agents.SkipWhile(line => line != "## Changing the database").TakeWhile(line => line != "## Running the API").ToArray();
        database.Single(line => line.StartsWith("1. Map a new aggregate", StringComparison.Ordinal))
            .ShouldEndWith("An aggregate that never changes, a value object stored in the row of its entity and rows deleted in bulk, such as a purge, "
                + "follow `add-aggregate`.");
        MarkdownLines(agents).ShouldBeLessThan(150);

        var neverChanges = Section(addAggregate, headings[0]);
        neverChanges.ShouldContain("- Keep the line `builder.Property<uint>(\"RowVersion\").IsRowVersion();` of its mapping and `<Aggregate>ConfigurationTests` as generated.");
        neverChanges.ShouldContain("The token and its test of the model cover the first method that changes the aggregate later");
        neverChanges.ShouldContain("- The integration test of the 409 waits for that first method");

        var valueObject = Section(addAggregate, headings[1]);
        valueObject.ShouldContain("builder.ComplexProperty(reading => reading.Temperature, MapMeasure);");
        valueObject.ShouldContain("- Each property of the value object becomes a column named `<Property>_<Field>`, such as `Temperature_Value`.");
        valueObject.ShouldContain("private Measure(decimal value, string unit)");
        valueObject.ShouldContain("- Prefer [Mapping private fields](#mapping-private-fields) when the row stores the state in another shape than the value object");

        var bulkDelete = Section(addAggregate, headings[2]);
        bulkDelete.ShouldContain("`ExecuteDeleteAsync` deletes rows, not aggregates: no method of the aggregate runs, nor its rules, nor a domain event, "
            + "and no concurrency token is checked.");
        bulkDelete.ShouldContain("1. Put the rule that decides what is purged in the domain");
        bulkDelete.ShouldContain("2. Delete in the transaction of the command, through `AppDbContext`");
        bulkDelete.ShouldContain("3. Delete in batches whose size is a constant of the handler");
        bulkDelete.ShouldContain("4. Delete the children of a batch first, then its roots.");
        bulkDelete.ShouldContain("5. Delete only aggregates of the module of the command.");
        bulkDelete.ShouldContain("throws a `DomainException` when they differ: the whole command rolls back, every deletion with it.");
        addAggregate.ShouldContain("- Delete in bulk the rows of another module, through a connection or a transaction of your own, or without the domain "
            + "checking the counts deleted.");

        hs012.ShouldContain("A command deletes rows of its own module in bulk, such as a purge, with `ExecuteDeleteAsync` in its transaction, as the "
            + "section \"Rows deleted in bulk\" of the `add-aggregate` skill says.");

        Directory.EnumerateFiles(Path.Combine(templateRoot, "..", "hardslice-aggregate"), "*", SearchOption.AllDirectories)
            .Where(file => File.ReadAllText(file).Contains("immutable", StringComparison.OrdinalIgnoreCase))
            .ShouldBeEmpty("An aggregate written once is documented in add-aggregate, never generated (arbitrage 17).");

        static string Section(string markdown, string heading)
        {
            var start = markdown.IndexOf($"\n{heading}\n", StringComparison.Ordinal);
            start.ShouldBeGreaterThan(0, $"add-aggregate has no section '{heading}'.");
            var end = markdown.IndexOf("\n## ", start + heading.Length + 1, StringComparison.Ordinal);
            return markdown[start..(end < 0 ? markdown.Length : end)];
        }
    }

    // PB-103: add-slice says where the cases that Ghostline met in its phases 2.5 to 2.8 go: several aggregates of the module in one
    // command, a service of the module contract for one use case behind two triggers, the test data shared by the slices of a module
    // and the isolated database of the tests of a job over every row that matches a rule (PB-102). The project map, HS017 and the
    // comment of AppFactory place a store outside the database in Shared/Persistence, without any new folder in hardslice.json. The
    // pack copies add-slice into .agents/skills/ as is, which the test of the pack checks.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_guidance_says_where_a_second_aggregate_a_shared_use_case_shared_test_data_and_a_store_outside_the_database_go(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample);
        var addSlice = SkillText(Path.Combine(templateRoot, ".claude", "skills", "add-slice"));
        var hs017 = File.ReadAllText(Path.Combine(templateRoot, "docs", "rules", "HS017.md"));
        var appFactory = File.ReadAllText(Path.Combine(templateRoot, "tests", "MyApp.IntegrationTests", "AppFactory.cs"));

        string[] headings =
        [
            "## Several aggregates in one command",
            "## One use case behind two triggers",
            "## Test data shared by the slices of a module",
            "## The tests of a job over every row that matches a rule",
        ];
        foreach (var heading in headings)
        {
            addSlice.IndexOf($"\n{heading}\n", StringComparison.Ordinal)
                .ShouldBeInRange(0, addSlice.IndexOf("\n## Protected endpoints\n", StringComparison.Ordinal), $"add-slice has no section '{heading}' before Protected endpoints.");
            var anchor = heading[3..].ToLowerInvariant().Replace(' ', '-');
            addSlice.ShouldContain($"](#{anchor})", customMessage: $"The steps of add-slice never send to '{heading}'.");
        }

        var aggregates = Section(addSlice, headings[0]);
        aggregates.ShouldContain("A command may create or change several aggregates of its own module in its transaction when they must commit together or not at all");
        aggregates.ShouldContain("Prefer a domain event and its reaction when the second change is a consequence that another use case owns");
        aggregates.ShouldContain("The reaction still runs in the transaction of the command, before its commit, so its failure rolls the command back too.");
        aggregates.ShouldContain("An aggregate of another module is never written by the command, neither added nor changed: its module writes it");
        aggregates.ShouldContain("`docs/rules/HS012.md`");

        var twoTriggers = Section(addSlice, headings[1]);
        twoTriggers.ShouldContain("never share it through a type of one slice (HS016), nor by sending one request from the other handler through `IMediator`.");
        twoTriggers.ShouldContain("- an `internal sealed` class directly in `src/MyApp/Features/<Module>/`, named after the use case");
        twoTriggers.ShouldContain("- registered by the module in `Add<Module>Module`, as a scoped service");
        twoTriggers.ShouldContain("- with a comment that names the slices that use it");
        twoTriggers.ShouldContain("No rule checks the code of such a service as it checks a handler: read with `AsNoTracking()` on each query that loads an entity "
            + "you do not change, as in a handler (HS006)");

        var testData = Section(addSlice, headings[2]);
        testData.ShouldContain("`tests/MyApp.IntegrationTests/Features/<Module>/<Name>Scenario.cs`");
        testData.ShouldContain("It builds the aggregates of another module through their own factories and methods");

        var everyRow = Section(addSlice, headings[3]);
        everyRow.ShouldContain("`await using var isolated = await database.CreateIsolatedAsync();`, then `await using var app = new AppFactory(isolated);`");
        everyRow.ShouldContain("Never reserve a span of dates or of keys for these tests, nor put them in one class to run them one after the other");

        var golden = agents.SkipWhile(line => line != "## Golden rules").ToArray();
        golden.Single(line => line.StartsWith("2. A slice never uses", StringComparison.Ordinal)).ShouldEndWith(
            "Share through the domain, a domain event or the module public contract, which also holds a service for one use case run by two "
            + "slices, such as a job and its administration endpoint (`add-slice`).");
        agents.Single(line => line.StartsWith("| `src/MyApp/Shared/Persistence/` |", StringComparison.Ordinal)).ShouldBe(
            "| `src/MyApp/Shared/Persistence/` | `AppDbContext`, its registration and the migrations, and the stores outside the database that "
            + "several modules use, such as a file or object store. It declares no module type, and a store that builds the domain types of a module goes in the contract of that module. "
                + "`AddSingletonBuiltAtStart` builds a service when the application starts, such as reference data read from files, whose exception stops it (`add-module`). |");
        MarkdownLines(agents).ShouldBeLessThan(150);

        hs017.ShouldContain("| `Persistence` | `AppDbContext`, its registration and the migrations, and the stores outside the database that several "
            + "modules use, such as a file or object store, with their options and their registration.");
        hs017.ShouldContain("`Persistence` for the database and the stores outside it");
        appFactory.ShouldContain("// A store outside the database that the application registers in Shared/Persistence, such as a file or object store, gets a copy of\n"
            + "// its own for each host");

        var hardsliceJson = File.ReadAllText(Path.Combine(templateRoot, "hardslice.json"));
        hardsliceJson.ShouldContain("\"allowedFolders\": [\"Messaging\", \"Persistence\", \"Behaviors\", \"Http\", \"Monitoring\"]",
            customMessage: "A store outside the database goes in Shared/Persistence: hardslice.json gains no folder for it (arbitrage 19), Monitoring alone for the supervision (arbitrage 34).");

        static string Section(string markdown, string heading)
        {
            var start = markdown.IndexOf($"\n{heading}\n", StringComparison.Ordinal);
            start.ShouldBeGreaterThan(0, $"add-slice has no section '{heading}'.");
            var end = markdown.IndexOf("\n## ", start + heading.Length + 1, StringComparison.Ordinal);
            return markdown[start..(end < 0 ? markdown.Length : end)];
        }
    }

    // PB-063: outside the code blocks that quote a diagnostic, every instruction of the agent kit that asks for an invalid request or
    // for validator tests says which commands it concerns. HS013 is about commands with parameters only, and says so once.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Agent_kit_never_asks_a_command_without_parameters_for_a_validator_or_an_invalid_request(bool noSample)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var request = new Regex(@"invalid (request|command|one)|validator tests|tests of its validator", RegexOptions.IgnoreCase);
        var guidance = new List<(string File, string[] Lines)>
        {
            ("AGENTS.md", AgentGuidance(File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md")), noSample)),
            ("docs/rules/HS014.md", File.ReadAllLines(Path.Combine(templateRoot, "docs", "rules", "HS014.md"))),
            ("docs/rules/HS018.md", File.ReadAllLines(Path.Combine(templateRoot, "docs", "rules", "HS018.md"))),
        };
        guidance.AddRange(Directory.EnumerateFiles(Path.Combine(templateRoot, ".claude", "skills"), "SKILL.md", SearchOption.AllDirectories)
            .Select(skill => (Path.GetRelativePath(templateRoot, skill), File.ReadAllLines(skill))));

        guidance
            .SelectMany(file => OutsideCodeBlocks(file.Lines).Where(line => request.IsMatch(line) && !line.Contains("parameters", StringComparison.Ordinal))
                .Select(line => $"{file.File}: {line.Trim()}"))
            .ShouldBeEmpty("These instructions ask every command for a validator or an invalid request, which a command without parameters has not.");

        var hs013 = File.ReadAllText(Path.Combine(templateRoot, "docs", "rules", "HS013.md"));
        hs013.ShouldContain("has no input to check and needs no validator: an empty one is a forbidden workaround. "
            + "Its tests cover a failure of the domain, or its success, instead of an invalid request.");
        hs013.ShouldNotContain("required by the slice tests");
    }

    private static IEnumerable<string> OutsideCodeBlocks(IEnumerable<string> lines)
    {
        var inBlock = false;
        foreach (var line in lines)
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
                inBlock = !inBlock;
            else if (!inBlock)
                yield return line;
        }
    }

    // PB-056: dotnet new does not keep the executable bit of a packed file: the template sets it back on the scripts it ships,
    // except on Windows, where Git for Windows runs the hook without it.
    [Fact]
    public void Api_template_makes_the_pre_commit_hook_and_the_check_script_executable()
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(templateRoot, ".template.config", "template.json")));
        var action = template.RootElement.GetProperty("postActions").EnumerateArray()
            .Single(candidate => candidate.GetProperty("id").GetString() == "makeScriptsExecutable");

        action.GetProperty("actionId").GetString()!.ToLowerInvariant().ShouldBe("cb9a6cf3-4f5c-4860-b9d2-03a574959774");
        action.GetProperty("condition").GetString().ShouldBe("(HostOS != \"Windows_NT\")");
        action.GetProperty("continueOnError").GetBoolean().ShouldBeTrue();
        var scripts = action.GetProperty("args").GetProperty("+x").EnumerateArray().Select(script => script.GetString()!).ToArray();
        scripts.ShouldBe([".githooks/pre-commit", "scripts/check.sh"]);
        scripts.ShouldAllBe(script => File.Exists(Path.Combine(templateRoot, script)));
        template.RootElement.GetProperty("symbols").GetProperty("HostOS").GetProperty("binding").GetString().ShouldBe("env:OS");
    }

    // PB-056: --no-sample leaves out the Bookings module only; the tests of the foundation (transaction, domain events) stay.
    // PB-142: and the migrations of Bookings only, in both sources: the migration AddOutbox, and the snapshot, stay, their model of
    // Bookings behind NoSample.
    [Fact]
    public void Api_template_without_the_sample_leaves_out_the_Bookings_module_and_its_migrations_only()
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(templateRoot, ".template.config", "template.json")));
        var migrations = Path.Combine(templateRoot, "src", "MyApp", "Shared", "Persistence", "Migrations");
        foreach (var source in template.RootElement.GetProperty("sources").EnumerateArray())
        {
            var modifier = source.GetProperty("modifiers").EnumerateArray()
                .Single(candidate => candidate.GetProperty("condition").GetString() == "(NoSample)");
            var globs = modifier.GetProperty("exclude").EnumerateArray().Select(glob => glob.GetString()!).ToList();

            globs.ShouldAllBe(glob => glob.EndsWith("/Bookings/**", StringComparison.Ordinal) || glob.StartsWith("src/MyApp/Shared/Persistence/Migrations/", StringComparison.Ordinal));
            var excluded = globs.Where(glob => glob.StartsWith("src/MyApp/Shared/Persistence/Migrations/", StringComparison.Ordinal))
                .SelectMany(glob => Directory.EnumerateFiles(migrations, Path.GetFileName(glob)))
                .Select(Path.GetFileName)
                .Order()
                .ToList();
            excluded.ShouldBe(Directory.EnumerateFiles(migrations)
                .Select(Path.GetFileName)
                .Where(file => file!.Contains("_InitialCreate", StringComparison.Ordinal) || file.Contains("_AddBooking", StringComparison.Ordinal))
                .Order()
                .ToList());
            excluded.ShouldNotContain(file => file!.Contains("AddOutbox", StringComparison.Ordinal) || file.StartsWith("AppDbContextModelSnapshot", StringComparison.Ordinal));
        }

        foreach (var model in Directory.EnumerateFiles(migrations, "*_AddOutbox.Designer.cs").Append(Path.Combine(migrations, "AppDbContextModelSnapshot.cs")))
        {
            var withoutSample = Regex.Replace(File.ReadAllText(model), @"#if \(!NoSample\)[\s\S]*?#endif\n", "");
            withoutSample.ShouldNotContain("Booking", Case.Insensitive, $"{Path.GetFileName(model)} keeps a model of Bookings outside #if (!NoSample).");
            withoutSample.ShouldContain("modelBuilder.Entity(\"MyApp.Shared.Persistence.OutboxMessage\"");
        }
        foreach (var test in new[] { "TransactionBehaviorTests.cs", "DomainEventPublisherTests.cs" })
        {
            var text = File.ReadAllText(Path.Combine(templateRoot, "tests", "MyApp.IntegrationTests", "Shared", "Behaviors", test));
            Regex.Split(text, @"#if \(!NoSample\)[\s\S]*?#endif").ShouldContain(
                part => part.Contains("[Fact]", StringComparison.Ordinal), $"{test} keeps no test of the foundation without the sample.");
        }
    }

    // PB-142: docs/deploying.md of the solution requeues a message failed for good with the instruction that the integration tests run.
    [Fact]
    public void Deployment_sheet_requeues_a_failed_outbox_message_with_the_instruction_that_the_tests_run()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var tests = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "Shared", "Messaging", "OutboxPublisherTests.cs"));
        var deploying = File.ReadAllText(Path.Combine(template, "docs", "deploying.md"));

        var requeue = Regex.Match(tests, "internal const string RequeueSql =\\s*\"(?<sql>[^\"]+)\";").Groups["sql"].Value;
        requeue.ShouldStartWith("UPDATE outbox_messages SET failed_at = NULL");
        deploying.ShouldContain("\n" + requeue + "\n");
        deploying.ShouldContain("## The outbox");
        deploying.ShouldContain("`GET /health/outbox`");
        foreach (var setting in new[] { "PollInterval", "Lease", "RetryDelay", "MaxRetryDelay", "MaxAttempts", "Retention", "MaxPendingAge" })
            deploying.ShouldContain($"| `Outbox__{setting}` |");
    }

    // PB-142: every instant of the outbox is a parameter, from the TimeProvider of the application: no SQL of the code that the template
    // ships reads the clock of the database, so a test on a FakeTimeProvider moves its attempts, its leases and its purge.
    [Fact]
    public void Api_template_sends_no_SQL_that_reads_the_clock_of_the_database()
    {
        var source = Path.Combine(TemplateRoot(FindRepositoryRoot()), "src");

        var offenders = Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(file => Regex.IsMatch(File.ReadAllText(file), @"\bnow\(\)|CURRENT_TIMESTAMP|SYSUTCDATETIME|clock_timestamp|transaction_timestamp", RegexOptions.IgnoreCase))
            .ToList();

        offenders.ShouldBeEmpty();
        File.ReadAllText(Path.Combine(source, "MyApp", "Shared", "Persistence", "OutboxClaims.cs")).ShouldContain("FOR UPDATE SKIP LOCKED");
    }

    // PB-056: a rule sheet may illustrate a rule with the sample, but never sends the reader to one of its files, which --no-sample removes.
    [Fact]
    public void Rule_sheets_send_the_reader_to_what_the_templates_generate_not_to_the_files_of_the_sample()
    {
        var rules = Path.Combine(TemplateRoot(FindRepositoryRoot()), "docs", "rules");
        var reference = new Regex(
            @"[Ff]ollow `[^`]*Booking[^`]*`|as `[^`]*Booking[^`]*` does|`Booking(Configuration|sModule|ConfigurationTests)`|`(Confirm|Cancel|Get)Booking(Validator)?Tests`");

        Directory.EnumerateFiles(rules, "*.md")
            .Where(sheet => reference.IsMatch(File.ReadAllText(sheet)))
            .Select(Path.GetFileName)
            .ShouldBeEmpty("These rule sheets send the reader to a file of the Bookings sample.");
    }

    // Every Markdown link of the agent guidance resolves to a file of the template, and its anchor to a heading of that file.
    [Theory]
    [InlineData("AGENTS.md")]
    [MemberData(nameof(AgentInstructionFiles))]
    [MemberData(nameof(SkillPages))]
    public void Agent_guidance_links_resolve_to_files_and_headings_of_the_template(string file)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var source = Path.Combine(templateRoot, file);
        var links = Regex.Matches(File.ReadAllText(source), @"\]\((?<target>[^)\s]+)\)")
            .Select(match => match.Groups["target"].Value)
            .ToArray();

        if (!file.Contains("/references/", StringComparison.Ordinal))
            links.ShouldNotBeEmpty();
        var broken = new List<string>();
        foreach (var link in links)
        {
            var parts = link.Split('#', 2);
            var target = parts[0].Length == 0 ? source : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, parts[0]));
            if (!target.StartsWith(templateRoot, StringComparison.Ordinal) || !File.Exists(target))
                broken.Add($"{link}: no such file in the template");
            else if (parts.Length == 2 && !Headings(target).Contains(parts[1]))
                broken.Add($"{link}: no such heading");
        }

        broken.ShouldBeEmpty($"{file} has links that resolve to nothing the generated solution contains.");
    }

    public static TheoryData<string> AgentInstructionFiles() => new() { ".claude/CLAUDE.md", "GEMINI.md", ".github/copilot-instructions.md" };

    // The skills of the template: four generate their element with the item template they name (PB-043), two fix the code that a
    // HardSlice failure names after Skill: (PB-044).
    private static readonly string[] GeneratingSkills = ["add-aggregate", "add-domain-event", "add-module", "add-slice"];
    private static readonly string[] FixingSkills = ["extract-to-domain", "fix-architecture-violation"];
    private static readonly string[] SkillNames = [.. GeneratingSkills.Concat(FixingSkills).Order(StringComparer.Ordinal)];

    // PB-180: a skill holds the steps in SKILL.md, which an agent loads whole, and each rare case in a file of references/, which it
    // reads when the task has the case. This is the skill as one page, for the tests of what it says wherever it says it: the cases
    // come before Never, in the order of the links of SKILL.md, one heading level deeper, and a link to a case is an anchor.
    private static string SkillText(string skillFolder)
    {
        var skill = File.ReadAllText(Path.Combine(skillFolder, "SKILL.md"));
        var cases = Regex.Matches(skill, @"^- \[[^\]]+\]\((?<file>references/[^)]+)\)$", RegexOptions.Multiline)
            .Select(match => Path.Combine(skillFolder, match.Groups["file"].Value))
            .ToArray();
        if (cases.Length == 0)
            return skill;

        var never = skill.IndexOf("\n## Never\n", StringComparison.Ordinal);
        never.ShouldBeGreaterThan(0, skillFolder);
        var page = skill[..never] + "\n" + string.Join('\n', cases.Select(OneLevelDeeper)) + skill[never..];
        var skillsRoot = Path.GetDirectoryName(skillFolder)!;
        return Regex.Replace(page, @"\]\((?:(?:\.\./)+(?<skill>[a-z-]+)/)?(?:references/)?(?<page>[a-z-]+)\.md(?:#(?<anchor>[a-z0-9-]+))?\)", link =>
        {
            var other = link.Groups["skill"].Success ? link.Groups["skill"].Value : null;
            var file = Path.Combine(other is null ? skillFolder : Path.Combine(skillsRoot, other), "references", link.Groups["page"].Value + ".md");
            if (!File.Exists(file))
                return link.Value;
            var title = File.ReadLines(file).First()[2..].ToLowerInvariant();
            var anchor = link.Groups["anchor"].Success ? link.Groups["anchor"].Value : Regex.Replace(title, @"[^\w\- ]", "").Replace(' ', '-');
            return other is null ? $"](#{anchor})" : $"](../{other}/SKILL.md#{anchor})";
        });
    }

    private static string OneLevelDeeper(string file)
    {
        var fenced = false;
        return string.Join('\n', File.ReadAllLines(file).Select(line =>
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
                fenced = !fenced;
            return !fenced && line.StartsWith('#') ? "#" + line : line;
        })) + "\n";
    }

    private static IEnumerable<string> SkillFilesOf(string skillFolder) =>
        Directory.EnumerateFiles(skillFolder, "*.md", SearchOption.AllDirectories)
            .OrderBy(file => Path.GetFileName(file) != "SKILL.md")
            .ThenBy(file => file, StringComparer.Ordinal);

    // Every file of the skills, SKILL.md and references/.
    public static TheoryData<string> SkillPages()
    {
        var root = TemplateRoot(FindRepositoryRoot());
        var files = new TheoryData<string>();
        foreach (var skill in SkillNames)
        {
            foreach (var file in SkillFilesOf(Path.Combine(root, ".claude", "skills", skill)))
                files.Add(Path.GetRelativePath(root, file).Replace('\\', '/'));
        }

        return files;
    }

    public static TheoryData<string> SkillFiles()
    {
        var files = new TheoryData<string>();
        foreach (var skill in SkillNames)
            files.Add($".claude/skills/{skill}/SKILL.md");
        return files;
    }

    // The files that an agent never edits (PB-046, PB-048, PB-053), as the list of "Forbidden" in AGENTS.md names them, the only
    // one written for agents: ProtectedCommandTests of HardSlice.Tool checks that it is exactly what the CI protects.
    private static string[] ProtectedPaths()
    {
        var agents = File.ReadAllLines(Path.Combine(TemplateRoot(FindRepositoryRoot()), "AGENTS.md"));
        var list = agents.Where(line => line.StartsWith("Protected files: ", StringComparison.Ordinal)).ShouldHaveSingleItem();
        return [.. Regex.Matches(list.Split(". ")[0], "`(?<path>[^`]+)`").Select(match => match.Groups["path"].Value)];
    }

    // PB-180: an agent loads the whole of SKILL.md for each use of the skill. The four long ones held up to 11 650 words: a case that most
    // tasks do not have goes to references/, and SKILL.md links to each of its files, or no agent would ever read it.
    [Fact]
    public void A_skill_stays_short_and_links_to_each_of_its_references()
    {
        var skillsRoot = Path.Combine(TemplateRoot(FindRepositoryRoot()), ".claude", "skills");

        foreach (var skill in SkillNames)
        {
            var text = File.ReadAllText(Path.Combine(skillsRoot, skill, "SKILL.md"));
            text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length.ShouldBeLessThan(5000, $"{skill} is long again: move its rare cases to references/.");
            foreach (var reference in SkillFilesOf(Path.Combine(skillsRoot, skill)).Skip(1))
                text.ShouldContain($"](references/{Path.GetFileName(reference)})", Case.Sensitive, $"{skill} never sends an agent to {Path.GetFileName(reference)}.");
        }
    }

    // The Agent Skills format: a header with the name of the folder (lowercase words and hyphens, at most 64 characters) and a
    // description of at most 1024 characters, which says what the skill does and when to use it. The template holds the source
    // only: the pack writes .agents/skills/.
    [Fact]
    public void Template_ships_each_skill_once_with_a_header_named_after_its_folder()
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var skillsRoot = Path.Combine(templateRoot, ".claude", "skills");

        Directory.Exists(Path.Combine(templateRoot, ".agents")).ShouldBeFalse(".agents/skills/ is written by the pack from .claude/skills/, never by hand.");
        Directory.EnumerateFiles(skillsRoot, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(skillsRoot, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .Where(file => !file.Contains("/references/", StringComparison.Ordinal))
            .ShouldBe(SkillNames.Select(skill => $"{skill}/SKILL.md"));

        foreach (var skill in SkillNames)
        {
            var lines = File.ReadAllLines(Path.Combine(skillsRoot, skill, "SKILL.md"));
            lines[0].ShouldBe("---", $"{skill} does not start with its header.");
            var end = Array.IndexOf(lines, "---", 1);
            end.ShouldBeGreaterThan(0, $"{skill} has no end to its header.");
            var header = lines[1..end]
                .Select(line => line.Split(':', 2))
                .ToDictionary(field => field[0], field => field[1].Trim(), StringComparer.Ordinal);

            header.Keys.Order(StringComparer.Ordinal).ShouldBe(["description", "name"]);
            header["name"].ShouldBe(skill);
            header["name"].ShouldMatch("^[a-z0-9]+(-[a-z0-9]+)*$");
            header["name"].Length.ShouldBeLessThanOrEqualTo(64);
            header["description"].Length.ShouldBeInRange(100, 1024);
            header["description"].ShouldContain("Use when", Case.Sensitive, $"The description of {skill} does not say when to use it.");
            if (GeneratingSkills.Contains(skill))
                header["description"].ShouldContain("dotnet new hardslice-", Case.Sensitive, $"The description of {skill} does not name its template.");
            else
                header["description"].ShouldContain($"`Skill: {skill}`", Case.Sensitive, $"The description of {skill} does not quote the words of the messages that name it.");
            lines.Skip(end + 1).ShouldContain(line => line.StartsWith("# ", StringComparison.Ordinal));
        }
    }

    // Each dotnet new command of a skill names an item template of the package, options that the template declares, and a
    // value among its choices. The skill generates its element with its own template and runs the check after.
    [Theory]
    [InlineData("add-module", "hardslice-module")]
    [InlineData("add-aggregate", "hardslice-aggregate")]
    [InlineData("add-aggregate", "hardslice-entity")]
    [InlineData("add-aggregate", "hardslice-value-object")]
    [InlineData("add-slice", "hardslice-command")]
    [InlineData("add-slice", "hardslice-query")]
    [InlineData("add-slice", "hardslice-condition")]
    [InlineData("add-domain-event", "hardslice-event")]
    public void Skill_generates_its_element_with_dotnet_new_commands_that_exist_in_the_package(string skill, string template)
    {
        var repositoryRoot = FindRepositoryRoot();
        var text = SkillText(Path.Combine(TemplateRoot(repositoryRoot), ".claude", "skills", skill));
        var commands = Regex.Matches(text, @"dotnet new (?<template>[\w-]+)(?<arguments>(?:[ ]+(?:--[a-z-]+|[^\s`'""-][^\s`'""]*))*)")
            .Select(match => (Template: match.Groups["template"].Value, Arguments: match.Groups["arguments"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)))
            .ToArray();

        commands.ShouldContain(command => command.Template == template && command.Arguments.Contains("--project"), $"{skill} does not run {template} on the web project.");
        commands.SelectMany(command => command.Arguments.SkipWhile(argument => argument != "--project").Skip(1).Take(1))
            .ShouldAllBe(project => project == "src/MyApp/MyApp.csproj" && File.Exists(Path.Combine(TemplateRoot(repositoryRoot), project)));
        foreach (var (name, arguments) in commands)
        {
            var options = TemplateOptions(repositoryRoot, name, skill);
            for (var index = 0; index < arguments.Length; index++)
            {
                if (arguments[index].StartsWith("--", StringComparison.Ordinal))
                    AcceptsOption(options, arguments[index], index + 1 < arguments.Length ? arguments[index + 1] : null)
                        .ShouldBeTrue($"{skill} runs dotnet new {name} with {arguments[index]} {(index + 1 < arguments.Length ? arguments[index + 1] : "")}, which it does not declare among its options and choices.");
            }
        }

        // The options that the text quotes, such as `--result many`, belong to one of the templates the skill runs.
        var templates = commands.Select(command => command.Template).Distinct().Select(name => TemplateOptions(repositoryRoot, name, skill)).ToArray();
        foreach (Match quoted in Regex.Matches(text, @"`(?<option>--[a-z-]+)(?: (?<value>[^`\s]+))?`"))
        {
            var value = quoted.Groups["value"].Success ? quoted.Groups["value"].Value : null;
            templates.Any(options => AcceptsOption(options, quoted.Groups["option"].Value, value))
                .ShouldBeTrue($"{skill} quotes {quoted.Value}, which no template it runs declares among its options and choices.");
        }

        text.ShouldContain("bash scripts/check.sh");
        text.ShouldContain("pwsh scripts/check.ps1");
    }

    // A fixing skill starts from the message, follows the sheet of its rule, stops on a conflict, and runs the check after (PB-044).
    [Theory]
    [InlineData("extract-to-domain")]
    [InlineData("fix-architecture-violation")]
    public void Fixing_skill_reads_the_message_and_runs_the_check(string skill)
    {
        var text = SkillText(Path.Combine(TemplateRoot(FindRepositoryRoot()), ".claude", "skills", skill));

        Regex.Matches(text, @"dotnet new ").ShouldBeEmpty($"{skill} generates no element: the skills that do are named instead.");
        text.ShouldContain("Read the message");
        text.ShouldContain("bash scripts/check.sh");
        text.ShouldContain("pwsh scripts/check.ps1");
        if (skill == "fix-architecture-violation")
        {
            text.ShouldContain("dotnet hardslice explain <rule>");
            // The skills that the messages of the other rules name (RuleSkillTests).
            foreach (var other in new[] { "add-slice", "extract-to-domain", "add-aggregate", "add-domain-event" })
                text.ShouldContain($"`{other}`", Case.Sensitive, $"{skill} does not hand the rules of {other} over to it.");
        }
    }

    // The options of an item template, by long name, with the values of a choice: those of dotnet new itself that a skill may use
    // accept any value.
    private static Dictionary<string, string[]?> TemplateOptions(string repositoryRoot, string template, string skill)
    {
        var root = Path.Combine(repositoryRoot, "src", "HardSlice.Templates", "content", template);
        Directory.Exists(root).ShouldBeTrue($"{skill} runs dotnet new {template}, which the package does not ship.");
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "template.json")));
        using var host = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, ".template.config", "dotnetcli.host.json")));
        var symbols = config.RootElement.GetProperty("symbols");
        var options = host.RootElement.GetProperty("symbolInfo").EnumerateObject().ToDictionary(
            symbol => $"--{symbol.Value.GetProperty("longName").GetString()}",
            symbol => symbols.GetProperty(symbol.Name).GetProperty("datatype").GetString() == "choice"
                ? symbols.GetProperty(symbol.Name).GetProperty("choices").EnumerateArray().Select(choice => choice.GetProperty("choice").GetString()!).ToArray()
                : null,
            StringComparer.Ordinal);
        options["--project"] = null;
        options["--name"] = null;
        options["--force"] = null;
        return options;
    }

    // A placeholder such as <Dto>, or no value, stands for any value.
    private static bool AcceptsOption(Dictionary<string, string[]?> options, string option, string? value) =>
        options.TryGetValue(option, out var choices)
        && (choices is null || value is null || value.StartsWith('<') || value.StartsWith("--", StringComparison.Ordinal) || choices.Contains(value));

    // A skill cites only paths of a solution generated with or without --no-sample: never the Bookings sample.
    [Theory]
    [MemberData(nameof(SkillPages))]
    public void Every_path_a_skill_cites_exists_in_a_solution_generated_without_the_sample(string file)
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        var text = File.ReadAllText(Path.Combine(templateRoot, file));
        using var template = JsonDocument.Parse(File.ReadAllText(Path.Combine(templateRoot, ".template.config", "template.json")));
        var sampleOnly = template.RootElement.GetProperty("sources")[0].GetProperty("modifiers")[0].GetProperty("exclude").EnumerateArray()
            .Select(exclude => exclude.GetString()!.Replace("/**", "/", StringComparison.Ordinal))
            .ToArray();

        text.ShouldNotContain("Booking", Case.Insensitive, $"{file} mentions the Bookings sample, which --no-sample leaves out.");
        text.ShouldNotContain("<!--#", customMessage: $"{file} holds a template condition: both variants share the same skill.");
        var citedPaths = Regex.Matches(text, @"`(?<path>(?:src|tests|docs|scripts)/[^`<>\s]*|[\w.]+\.(?:md|slnx|json))`")
            .Select(match => match.Groups["path"].Value)
            .Distinct()
            .ToArray();

        if (file.EndsWith("/SKILL.md", StringComparison.Ordinal))
            citedPaths.ShouldContain("AGENTS.md");
        citedPaths
            .Where(path => !File.Exists(Path.Combine(templateRoot, path)) && !Directory.Exists(Path.Combine(templateRoot, path)))
            .ShouldBeEmpty($"{file} cites paths that the generated solution does not contain.");
        citedPaths
            .Where(path => sampleOnly.Any(excluded => path.StartsWith(excluded, StringComparison.Ordinal)))
            .ShouldBeEmpty($"{file} cites paths that only the Bookings sample holds.");
    }

    // A skill recalls the forbidden workarounds in its own Never section, which links to Forbidden for the list of the protected
    // files instead of copying it (PB-053: six copies had drifted from what the CI protects). It never names a protected file,
    // except to run the check scripts.
    [Theory]
    [MemberData(nameof(SkillFiles))]
    public void Skill_recalls_the_forbidden_workarounds_and_never_proposes_to_edit_a_protected_file(string file)
    {
        var lines = File.ReadAllLines(Path.Combine(TemplateRoot(FindRepositoryRoot()), file));
        var never = lines.SkipWhile(line => line != "## Never").ToArray();
        var steps = string.Join('\n', lines)
            .Replace("bash scripts/check.sh", "", StringComparison.Ordinal)
            .Replace("pwsh scripts/check.ps1", "", StringComparison.Ordinal);
        var neverText = string.Join('\n', never);

        never.ShouldNotBeEmpty($"{file} has no Never section.");
        neverText.ShouldContain("](../../../AGENTS.md#forbidden)");
        neverText.ShouldContain("stop and explain the conflict");
        neverText.ShouldContain("- Create, edit or delete a protected file: the list of [Forbidden](../../../AGENTS.md#forbidden) names them all.");
        var protectedPaths = ProtectedPaths();
        protectedPaths.ShouldContain(".agents/skills/");
        foreach (var path in protectedPaths)
            steps.ShouldNotContain($"`{path}", Case.Sensitive, $"{file} names the protected {path}: link to the list of Forbidden instead.");
    }

    // GitHub anchors of the headings of a Markdown file: lowercase, punctuation removed, spaces as hyphens.
    private static HashSet<string> Headings(string markdown) =>
        File.ReadAllLines(markdown)
            .Where(line => Regex.IsMatch(line, @"^#{1,6} "))
            .Select(line => Regex.Replace(line.TrimStart('#').Trim().ToLowerInvariant(), @"[^\w\- ]", "").Replace(' ', '-'))
            .ToHashSet(StringComparer.Ordinal);

    // The analysis mode turns the rules on: .editorconfig keeps the HS016 line and the reminder that lowering it is a bypass.
    [Fact]
    public void Template_editorconfig_declares_only_HS016_as_an_error()
    {
        var editorConfig = File.ReadAllLines(Path.Combine(TemplateRoot(FindRepositoryRoot()), ".editorconfig"));

        editorConfig.ShouldContain("root = true");
        editorConfig.ShouldContain("# Lowering a severity is a bypass: see AGENTS.md.");
        editorConfig
            .Where(line => line.Contains("dotnet_diagnostic.HS", StringComparison.Ordinal))
            .ShouldBe(["dotnet_diagnostic.HS016.severity = error"]);
    }

    [Fact]
    public void Template_turns_every_HardSlice_rule_on_with_the_All_analysis_mode()
    {
        XDocument.Load(Path.Combine(TemplateRoot(FindRepositoryRoot()), "Directory.Build.props"))
            .Descendants()
            .Where(element => element.Name.LocalName == "HardSliceAnalysisMode")
            .Select(element => element.Value)
            .ShouldBe(["All"]);
    }

    [Fact]
    public void Template_hardslice_json_allows_the_default_Shared_folders_in_the_slices_style()
    {
        using var configuration = JsonDocument.Parse(File.ReadAllText(Path.Combine(TemplateRoot(FindRepositoryRoot()), "hardslice.json")));

        configuration.RootElement.GetProperty("style").GetString().ShouldBe("slices");
        configuration.RootElement.GetProperty("contracts").GetProperty("systemCommand").GetString().ShouldBe("MyApp.Shared.Messaging.ISystemCommand`1, MyApp");
        configuration.RootElement.GetProperty("shared").GetProperty("allowedFolders").EnumerateArray()
            .Select(folder => folder.GetString())
            .ShouldBe(["Messaging", "Persistence", "Behaviors", "Http", "Monitoring"]);
        // PB-152: the prefix of the routes of the modules, none by default, which dotnet new hardslice-module reads.
        configuration.RootElement.GetProperty("routes").GetProperty("prefix").GetString().ShouldBe("");
        // PB-159: a push or a pull request that changes docs/ alone passes the job check of the CI without the check.
        configuration.RootElement.GetProperty("ci").GetProperty("pathsIgnore").EnumerateArray().Select(path => path.GetString()).ShouldBe(["docs/**"]);
    }

    // PB-159, Brenier 19: the solution ships a .github/dependabot.yml, which it owns, that proposes only what passes the check and
    // the job protected-files without a maintainer: no major version, never HardSlice, dotnet-ef, Microsoft.CodeAnalysis*, nor
    // a protected file that an ecosystem of Dependabot would change, each said in its comment.
    [Fact]
    public void Generated_dependabot_configuration_leaves_out_HardSlice_its_protected_files_dotnet_ef_and_major_versions()
    {
        var template = TemplateRoot(FindRepositoryRoot());
        var dependabot = File.ReadAllText(Path.Combine(template, ".github", "dependabot.yml"));
        using var templateConfig = JsonDocument.Parse(File.ReadAllText(Path.Combine(template, ".template.config", "template.json")));
        var generationExcludes = templateConfig.RootElement.GetProperty("sources")[1].GetProperty("exclude").EnumerateArray()
            .Select(exclude => exclude.GetString()).ToArray();

        generationExcludes.ShouldNotContain(".github/dependabot.yml", "The application owns its dependabot.yml: the upgrade merges it in three ways.");
        dependabot.ShouldContain("\nversion: 2\nupdates:\n");
        dependabot.ShouldContain("  - package-ecosystem: nuget\n    directory: /\n");
        dependabot.ShouldContain("  - package-ecosystem: github-actions\n    directory: /\n");
        Regex.Matches(dependabot, "      - dependency-name: \"\\*\"\n        update-types: \\[\"version-update:semver-major\"\\]\n").Count.ShouldBe(2);
        foreach (var ignored in new[] { "HardSlice*", "hardslice.tool", "dotnet-ef", "Microsoft.CodeAnalysis*" })
            dependabot.ShouldContain($"      - dependency-name: \"{ignored}\"\n");
        // The protected files that NuGet or the actions of Dependabot would change: those that hold a version of a package or an action.
        foreach (var protectedFile in new[] { ".config/dotnet-tools.json", "Directory.HardSlice.props", ".github/workflows/hardslice.yml" })
        {
            HardSlice.Tool.ProtectedFiles.Match(protectedFile, "MyApp").ShouldNotBeNull();
            dependabot.ShouldContain($"      - \"{protectedFile}\"\n");
        }
        dependabot.ShouldContain("dotnet hardslice upgrade");
        dependabot.ShouldContain("Microsoft.EntityFrameworkCore.Design");
    }

    // PB-079: each folder that hardslice.json allows is in Shared, with its role in HS017.md and its row in AGENTS.md, with and without
    // the sample. Behaviors keeps the mediator pipeline only: the answers of the HTTP pipeline live in Http.
    [Fact]
    public void Template_Shared_holds_the_allowed_folders_each_described_by_HS017_and_AGENTS_md()
    {
        var templateRoot = TemplateRoot(FindRepositoryRoot());
        using var configuration = JsonDocument.Parse(File.ReadAllText(Path.Combine(templateRoot, "hardslice.json")));
        var folders = configuration.RootElement.GetProperty("shared").GetProperty("allowedFolders").EnumerateArray()
            .Select(folder => folder.GetString()!)
            .ToArray();
        var shared = Path.Combine(templateRoot, "src", "MyApp", "Shared");
        var sheet = File.ReadAllText(Path.Combine(templateRoot, "docs", "rules", "HS017.md"));
        var agents = File.ReadAllLines(Path.Combine(templateRoot, "AGENTS.md"));

        // PB-152: Monitoring, for the supervision of the application, has no file in the template, and git keeps no empty folder.
        Directory.GetDirectories(shared).Select(Path.GetFileName).Order().ShouldBe(folders.Where(folder => folder != "Monitoring").Order());
        sheet.ShouldContain($"by default {string.Join(", ", folders[..^1].Select(folder => $"`{folder}`"))} and `{folders[^1]}`.");
        sheet.ShouldContain($"\"allowedFolders\": [{string.Join(", ", folders.Select(folder => $"\"{folder}\""))}]");
        sheet.ShouldContain($"in the folders allowed by hardslice.json: {string.Join(", ", folders)}. Fix:");
        foreach (var noSample in new[] { false, true })
            AgentGuidance(agents, noSample).ShouldContain(
                line => line.StartsWith("| `src/MyApp/Shared/Http/` | ", StringComparison.Ordinal)
                    && line.Contains("goes in the folder `Monitoring` of `Shared`, which `hardslice.json` allows and the template leaves empty."),
                $"AGENTS.md (noSample: {noSample}) says nowhere where the supervision goes.");
        foreach (var folder in folders)
        {
            sheet.ShouldContain($"| `{folder}` | ", customMessage: $"HS017.md gives no role to Shared/{folder}.");
            if (folder == "Monitoring")
                continue;
            foreach (var noSample in new[] { false, true })
                AgentGuidance(agents, noSample).ShouldContain(
                    line => line.StartsWith($"| `src/MyApp/Shared/{folder}/` | ", StringComparison.Ordinal),
                    $"AGENTS.md (noSample: {noSample}) maps no Shared/{folder}.");
        }

        sheet.ShouldContain("An authentication scheme that protects the endpoints of several modules, its options, its policy and the extension that registers them go in `Http`");
        Directory.GetFiles(Path.Combine(shared, "Http")).Select(Path.GetFileName).Order()
            .ShouldBe([
                "ApiDocumentEnvironment.cs", "ApiDocumentServiceCollectionExtensions.cs", "ApiHealthCheckServiceCollectionExtensions.cs", "BadRequestExceptionHandler.cs",
                "DomainExceptionHandler.cs", "ExplicitOffsetJsonConverter.cs", "ForwardedHeadersServiceCollectionExtensions.cs", "OutboxHealthCheck.cs",
                "RateLimitingServiceCollectionExtensions.cs", "ValidationExceptionHandler.cs", "ValidationFieldNames.cs"]);
        Directory.GetFiles(Path.Combine(shared, "Behaviors")).Select(File.ReadAllText)
            .ShouldAllBe(text => !text.Contains("IExceptionHandler") && !text.Contains("JsonConverter<"), "Behaviors holds an answer of the HTTP pipeline.");
    }

    // PB-079: a 401, a 403 or a 429 is written by the middleware before the delegate of the endpoint runs. HS015.md says that it is
    // not in the signature, where the policy goes and which test covers it, instead of claiming that the signature holds every response.
    [Fact]
    public void HS015_sheet_says_what_it_expects_of_the_responses_of_the_middleware()
    {
        var sheet = File.ReadAllText(Path.Combine(TemplateRoot(FindRepositoryRoot()), "docs", "rules", "HS015.md"));
        var section = sheet.Split("## Responses of the middleware\n")[1].Split("\n## ")[0];

        sheet.ShouldNotContain("`TypedResults` put every response of the endpoint in its signature");
        sheet.ShouldContain("`TypedResults` put every response that the delegate of the endpoint returns in its signature");
        foreach (var expected in new[]
        {
            "the 401 or the 403 of an authorization policy or the 429 of rate limiting, is not in the signature of the endpoint",
            "`src/MyApp/Shared/Http/` (HS017)",
            "goes on its group, in `<Module>Module.cs`",
            "goes on the endpoint, in its slice",
            "`FallbackPolicy`",
            "`AllowAnonymous`",
            "An integration test of the 401 stands for the signature",
        })
            section.ShouldContain(expected);
    }

    // PB-129: the generated API limits the requests of the API, the counterpart of the FallbackPolicy, reads the address of a client
    // behind a proxy from the forwarded headers of the proxies that the configuration names only, in that order in Program.cs, and marks
    // the place of CORS without generating a policy. AppFactory lifts the limits, keeps them for a test and gives a request its remote
    // address. HS015.md, add-slice, AGENTS.md and the getting started say where each goes. PB-167: the limit counts the requests under
    // RateLimiting:PathPrefix only, per signed-in user beside the window of an address, and marks the place of the authentication before
    // the rate limiter.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Generated_API_limits_requests_by_address_behind_the_proxies_that_its_configuration_names(bool noSample)
    {
        var repository = FindRepositoryRoot();
        var template = TemplateRoot(repository);
        var program = File.ReadAllText(Path.Combine(template, "src", "MyApp", "Program.cs"));
        var http = Path.Combine(template, "src", "MyApp", "Shared", "Http");
        var rateLimiting = File.ReadAllText(Path.Combine(http, "RateLimitingServiceCollectionExtensions.cs"));
        var forwardedHeaders = File.ReadAllText(Path.Combine(http, "ForwardedHeadersServiceCollectionExtensions.cs"));
        var appFactory = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "AppFactory.cs"));
        var sheet = File.ReadAllText(Path.Combine(template, "docs", "rules", "HS015.md"));
        var addSlice = SkillText(Path.Combine(template, ".claude", "skills", "add-slice"));
        var gettingStarted = File.ReadAllText(Path.Combine(repository, "docs", "getting-started.md"));
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(template, "AGENTS.md")), noSample);
        using var settings = JsonDocument.Parse(File.ReadAllText(Path.Combine(template, "src", "MyApp", "appsettings.json")));

        program.ShouldContain("builder.Services.AddRateLimitingOfTheApi();");
        program.ShouldNotContain("AddRateLimitingPerAddress");
        program.ShouldContain("builder.Services.AddForwardedHeadersOfKnownProxies();");
        var pipeline = new[] { "app.UseForwardedHeadersOfKnownProxies();", "app.UseExceptionHandler();", "app.UseCors()", "app.UseAuthentication()", "app.UseRateLimiter();" }
            .Select(line => program.IndexOf(line, StringComparison.Ordinal))
            .ToArray();
        pipeline.ShouldAllBe(index => index >= 0);
        pipeline.ShouldBeInOrder();
        program.ShouldNotContain("AddCors");

        rateLimiting.ShouldContain("limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(");
        rateLimiting.ShouldContain("httpContext.Connection.RemoteIpAddress?.ToString() ?? UnknownAddress");
        rateLimiting.ShouldContain("if (!httpContext.Request.Path.StartsWithSegments(options.PathPrefix))");
        rateLimiting.ShouldContain(": FixedWindow($\"user:{user}\", options.UserPermitLimit, options);");
        rateLimiting.ShouldContain("limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;");
        rateLimiting.ShouldContain("public const string Section = \"RateLimiting\";");
        forwardedHeaders.ShouldContain("public const string Section = \"ForwardedHeaders\";");
        forwardedHeaders.ShouldContain("return settings.NamesAProxy ? app.UseForwardedHeaders() : app;");
        settings.RootElement.GetProperty("RateLimiting").GetProperty("PathPrefix").GetString().ShouldBe("");
        settings.RootElement.GetProperty("RateLimiting").GetProperty("PermitLimit").GetInt32().ShouldBe(100);
        settings.RootElement.GetProperty("RateLimiting").GetProperty("UserPermitLimit").GetInt32().ShouldBe(300);
        settings.RootElement.GetProperty("RateLimiting").GetProperty("WindowSeconds").GetInt32().ShouldBe(60);
        settings.RootElement.GetProperty("ForwardedHeaders").GetProperty("KnownProxies").GetArrayLength().ShouldBe(0);
        settings.RootElement.GetProperty("ForwardedHeaders").GetProperty("KnownNetworks").GetArrayLength().ShouldBe(0);

        appFactory.ShouldContain("public AppFactory KeepRateLimits()");
        appFactory.ShouldContain("services.PostConfigure<RateLimitingOptions>(options => options.PermitLimit = options.UserPermitLimit = int.MaxValue);");
        appFactory.ShouldContain("public static HttpClient CreateClientFrom(this WebApplicationFactory<Program> app, IPAddress remoteAddress)");

        var section = sheet.Split("## Responses of the middleware\n")[1].Split("\n## ")[0];
        foreach (var expected in new[]
        {
            "The limit of requests of the API is global, the counterpart of the `FallbackPolicy`",
            "sets `PathPrefix` to the prefix of `routes.prefix` in `hardslice.json`",
            "`app.UseAuthentication()`, once the application has a scheme, goes before `app.UseRateLimiter()`",
            "A module, the next one generated included, is covered without a line on its group.",
            "`RequireRateLimiting`",
            "`DisableRateLimiting()` takes an endpoint out of the global limit too",
            "`app.UseForwardedHeadersOfKnownProxies()` runs first in `Program.cs`, before the rate limiter",
            "never clear `KnownProxies` and `KnownIPNetworks` without naming one",
            "applied by `app.UseCors()` in `Program.cs`, after `app.UseExceptionHandler()` and before `app.UseRateLimiter()`",
            "The solution generates no policy.",
            "`new AppFactory(database).KeepRateLimits()`",
            "`app.CreateClientFrom(address)`",
        })
            section.ShouldContain(expected);
        addSlice.ShouldContain("## Limits of requests of a module or an endpoint");
        addSlice.ShouldContain("`.RequireRateLimiting(<name>)`");
        agents.ShouldContain(line => line.StartsWith("| `src/MyApp/Shared/Http/` | ", StringComparison.Ordinal)
            && line.Contains("The limit of requests of the API, per signed-in user or per address (section `RateLimiting` of `src/MyApp/appsettings.json`)")
            && line.Contains("where CORS goes"));
        agents.ShouldContain(line => line.Contains("Behind a proxy, name it in `ForwardedHeaders:KnownProxies`"));
        agents.ShouldContain(line => line.Contains("`KeepRateLimits()`") && line.Contains("`app.CreateClientFrom(address)`"));
        MarkdownLines(agents).ShouldBeLessThan(150);
        gettingStarted.ShouldContain("100 requests per address and per minute, 300 per signed-in user once the API signs its users in, set in the section `RateLimiting` of `src/Rooms/appsettings.json`");
        gettingStarted.ShouldContain("Name the proxy in `ForwardedHeaders:KnownProxies`, or the network of the platform in `ForwardedHeaders:KnownNetworks`");
    }

    // PB-130: a generated solution goes to production. Its Dockerfile and .dockerignore, files of the application in both variants,
    // publish the web project in Release from the whole solution, the analyzers on, run it on the runtime of ASP.NET Core, with its
    // time zones and ICU, under its user without privileges, on the port of PORT. Shared/Http maps the health check GET /health, open
    // and out of the description of the API, with its integration tests. docs/deploying.md of the solution, which AGENTS.md names,
    // applies the migrations of production before the deployment with /app/migrate, the bundle of EF Core of the image, as the
    // pre-deploy command of the host (PB-159), and the getting started has a section Deploying.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Generated_solution_builds_its_image_answers_its_health_check_and_migrates_production_before_it_deploys(bool noSample)
    {
        var repository = FindRepositoryRoot();
        var template = TemplateRoot(repository);
        var dockerfile = File.ReadAllText(Path.Combine(template, "Dockerfile"));
        var dockerignore = File.ReadAllLines(Path.Combine(template, ".dockerignore"));
        var program = File.ReadAllText(Path.Combine(template, "src", "MyApp", "Program.cs"));
        var healthCheck = File.ReadAllText(Path.Combine(template, "src", "MyApp", "Shared", "Http", "ApiHealthCheckServiceCollectionExtensions.cs"));
        var healthCheckTests = File.ReadAllText(
            Path.Combine(template, "tests", "MyApp.IntegrationTests", "Shared", "Http", "ApiHealthCheckTests.cs"));
        var deploying = File.ReadAllText(Path.Combine(template, "docs", "deploying.md"));
        var sheet = File.ReadAllText(Path.Combine(template, "docs", "rules", "HS015.md"));
        var gettingStarted = File.ReadAllText(Path.Combine(repository, "docs", "getting-started.md"));
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(template, "AGENTS.md")), noSample);
        using var templateConfig = JsonDocument.Parse(File.ReadAllText(Path.Combine(template, ".template.config", "template.json")));

        // Files of the application, recorded in .hardslice/generation/ for the three-way upgrade, never protected nor left out by --no-sample.
        var generationExcludes = templateConfig.RootElement.GetProperty("sources")[1].GetProperty("exclude").EnumerateArray()
            .Select(exclude => exclude.GetString()).ToArray();
        foreach (var file in new[] { "Dockerfile", ".dockerignore", "docs/deploying.md" })
        {
            generationExcludes.ShouldNotContain(file);
            ProtectedFilesParagraph(agents).ShouldNotContain(file);
        }

        dockerfile.ShouldContain("FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build");
        dockerfile.ShouldContain("RUN dotnet tool restore \\\n    && dotnet publish src/MyApp/MyApp.csproj --configuration Release --output /app");
        dockerfile.ShouldContain("FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime");
        dockerfile.ShouldContain("USER $APP_UID");
        // PB-159, Brenier 6: a host replaces the command of the image, so that its pre-deploy command runs /app/migrate alone.
        dockerfile.ShouldContain("CMD [\"/bin/sh\", \"-c\", \"ASPNETCORE_HTTP_PORTS=\\\"${PORT:-8080}\\\" exec dotnet MyApp.dll\"]");
        dockerfile.ShouldNotContain("\nENTRYPOINT");
        dockerfile.ShouldContain("&& dotnet ef migrations bundle --project src/MyApp --configuration Release --no-build --output /app/migrate");
        dockerignore.ShouldNotContain(".config/");
        dockerfile.ShouldNotContain("InvariantGlobalization true");
        dockerfile.ShouldNotContain("RunAnalyzers");
        dockerignore.ShouldContain("tests/");
        dockerignore.ShouldContain(".hardslice/");
        dockerignore.ShouldContain("**/appsettings.Development.json");
        foreach (var readByTheBuild in new[] { "global.json", "nuget.config", "Directory.Build.props", "Directory.Build.targets", "Directory.HardSlice.props",
            "Directory.Packages.props", "hardslice.json", ".editorconfig", "src/" })
            dockerignore.ShouldNotContain(readByTheBuild);

        program.ShouldContain("builder.Services.AddHealthCheckOfTheApi();");
        program.IndexOf("app.UseRateLimiter();", StringComparison.Ordinal)
            .ShouldBeLessThan(program.IndexOf("app.MapHealthCheckOfTheApi();", StringComparison.Ordinal));
        healthCheck.ShouldContain("public const string HealthPath = \"/health\";");
        healthCheck.ShouldContain(".AllowAnonymous()");
        healthCheck.ShouldContain(".ExcludeFromDescription()");
        healthCheck.ShouldNotContain("AddDbContextCheck");
        healthCheckTests.ShouldContain("Answers_healthy_without_a_reachable_database");
        healthCheckTests.ShouldContain("Stays_open_to_every_caller_and_out_of_the_description_of_the_API");
        healthCheckTests.ShouldContain("Keeps_the_publisher_of_the_health_checks_that_AddHealthChecks_registers");
        File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "AppFactory.cs"))
            .ShouldContain(".Where(service => service.Type.FullName != HealthCheckPublisherHostedService)");

        deploying.ShouldContain("docker run --rm --env ConnectionStrings__Database='<connection string of production>' myapp /app/migrate");
        deploying.ShouldContain("On Railway, the pre-deploy command of the service:\n\n```text\n/app/migrate\n```");
        deploying.ShouldContain("1. Apply the migrations of the commit to deploy, with `/app/migrate` of its image.");
        deploying.ShouldContain("never turn on `InvariantGlobalization`");
        deploying.ShouldContain("| `PORT` | The port on which the API listens, 8080 without it. |");
        deploying.ShouldNotContain("Booking", Case.Insensitive);
        sheet.ShouldContain("The health check `GET /health`");
        agents.ShouldContain(line => line.Contains("the image that `Dockerfile` builds, with `.dockerignore`, on the port of `PORT`: `docs/deploying.md` says"));
        agents.ShouldContain(line => line.StartsWith("| `src/MyApp/Shared/Http/` | ", StringComparison.Ordinal) && line.Contains("`GET /health`"));
        agents.ShouldContain(line => line.Contains("In production, apply them before you deploy the API that needs them, as `docs/deploying.md` says."));
        MarkdownLines(agents).ShouldBeLessThan(150);
        gettingStarted.ShouldContain("\n## Deploying\n");
        gettingStarted.ShouldContain("docker run --rm --env ConnectionStrings__Database='<connection string of production>' rooms /app/migrate");
    }

    // PB-140: outside Development, the generated API wrote the SQL of every command of EF Core at the level Information, and Npgsql
    // could not load libgssapi_krb5.so.2 in its image. appsettings.json, read in every environment, sets the levels of Logging, which
    // appsettings.Development.json does not change, and the runtime stage of the Dockerfile installs the library before USER, without
    // the lists of apt. docs/deploying.md says both.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Generated_API_keeps_the_SQL_of_EF_Core_out_of_its_logs_and_its_image_holds_the_library_that_Npgsql_loads(bool noSample)
    {
        var repository = FindRepositoryRoot();
        var template = TemplateRoot(repository);
        var dockerfile = File.ReadAllText(Path.Combine(template, "Dockerfile"));
        var deploying = File.ReadAllText(Path.Combine(template, "docs", "deploying.md"));
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(template, "AGENTS.md")), noSample);
        using var settings = JsonDocument.Parse(File.ReadAllText(Path.Combine(template, "src", "MyApp", "appsettings.json")));
        using var developmentSettings = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(template, "src", "MyApp", "appsettings.Development.json")));

        var levels = settings.RootElement.GetProperty("Logging").GetProperty("LogLevel");
        levels.GetProperty("Default").GetString().ShouldBe("Information");
        levels.GetProperty("Microsoft.AspNetCore").GetString().ShouldBe("Warning");
        levels.GetProperty("Microsoft.EntityFrameworkCore.Database.Command").GetString().ShouldBe("Warning");
        developmentSettings.RootElement.TryGetProperty("Logging", out _).ShouldBeFalse();

        var runtime = dockerfile.Split("FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime\n")[1];
        var install = runtime.IndexOf("apt-get install --yes --no-install-recommends libgssapi-krb5-2", StringComparison.Ordinal);
        install.ShouldBeGreaterThan(0);
        install.ShouldBeLessThan(runtime.IndexOf("USER $APP_UID", StringComparison.Ordinal));
        runtime.ShouldContain("RUN apt-get update \\\n    && apt-get install --yes --no-install-recommends libgssapi-krb5-2 \\\n    && rm -rf /var/lib/apt/lists/*\n");
        runtime.ShouldContain("# libgssapi-krb5-2: Npgsql loads it to try the GSS encryption of each connection to PostgreSQL");
        dockerfile.Split("FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime\n")[0].ShouldNotContain("libgssapi");

        deploying.ShouldContain("\n## The logs\n");
        deploying.ShouldContain("`Warning` for `Microsoft.AspNetCore`");
        deploying.ShouldContain("`Microsoft.EntityFrameworkCore.Database.Command`, which would write the SQL of every command sent to the database");
        deploying.ShouldContain("It adds `libgssapi-krb5-2`, which Npgsql loads");
        MarkdownLines(agents).ShouldBeLessThan(150);
    }

    // PB-131: a generated solution serves an OpenAPI document that says what the API reads and writes. Shared/Http registers it with
    // Microsoft.AspNetCore.OpenApi, a package of the application at the version of ASP.NET Core, and three transformers: a parameter
    // bound by [AsParameters] named in camelCase, each number typed without string, a field that JSON omits when it is null left optional.
    // The endpoint of a request that has a validator declares its 400 with ProducesValidationProblem(), in the sample and in what
    // hardslice-command and hardslice-query generate, and the 400 names each field in camelCase, in its key and in its message.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Generated_solution_serves_its_OpenAPI_document_and_names_the_fields_of_its_400_as_the_client_writes_them(bool noSample)
    {
        var repository = FindRepositoryRoot();
        var template = TemplateRoot(repository);
        var app = Path.Combine(template, "src", "MyApp");
        var program = File.ReadAllText(Path.Combine(app, "Program.cs"));
        var document = File.ReadAllText(Path.Combine(app, "Shared", "Http", "ApiDocumentServiceCollectionExtensions.cs"));
        var fieldNames = File.ReadAllText(Path.Combine(app, "Shared", "Http", "ValidationFieldNames.cs"));
        var handler = File.ReadAllText(Path.Combine(app, "Shared", "Http", "ValidationExceptionHandler.cs"));
        var documentTests = File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "Shared", "Http", "ApiDocumentTests.cs"));
        var transformerTests = File.ReadAllText(Path.Combine(template, "tests", "MyApp.Tests", "Shared", "Http", "ApiDocumentServiceCollectionExtensionsTests.cs"));
        var fieldNameTests = File.ReadAllText(Path.Combine(template, "tests", "MyApp.Tests", "Shared", "Http", "ValidationFieldNamesTests.cs"));
        var sheet = File.ReadAllText(Path.Combine(template, "docs", "rules", "HS015.md"));
        var addSlice = SkillText(Path.Combine(template, ".claude", "skills", "add-slice"));
        var agents = AgentGuidance(File.ReadAllLines(Path.Combine(template, "AGENTS.md")), noSample);

        // The package of the application, at the version that the repository compiles the reference against.
        var version = Regex.Match(File.ReadAllText(Path.Combine(repository, "Directory.Packages.props")),
            "<PackageVersion Include=\"Microsoft.AspNetCore.OpenApi\" Version=\"([^\"]+)\" />").Groups[1].Value;
        version.ShouldNotBeEmpty();
        File.ReadAllText(Path.Combine(template, "Directory.Packages.props"))
            .ShouldContain($"<PackageVersion Include=\"Microsoft.AspNetCore.OpenApi\" Version=\"{version}\" />");
        File.ReadAllText(Path.Combine(app, "MyApp.csproj")).ShouldContain("<PackageReference Include=\"Microsoft.AspNetCore.OpenApi\" />");

        program.ShouldContain("builder.Services.AddApiDocument();");
        program.IndexOf("app.UseRateLimiter();", StringComparison.Ordinal)
            .ShouldBeLessThan(program.IndexOf("app.MapApiDocument();", StringComparison.Ordinal));
        program.ShouldNotContain("IsDevelopment");
        document.ShouldContain("public const string DocumentPath = \"/openapi/v1.json\";");
        document.ShouldContain("endpoints.MapOpenApi(DocumentPath)");
        document.ShouldContain("NameQueryParametersInCamelCase(operation);");
        document.ShouldContain("TypeNumbersAsNumbers(schema);");
        document.ShouldContain("LeaveOutOfRequiredWhatJsonOmits(schema, context.JsonTypeInfo);");
        document.ShouldNotContain("JsonNumberHandling.Strict");
        fieldNames.ShouldContain("[ModuleInitializer]");
        fieldNames.ShouldContain("ValidatorOptions.Global.DisplayNameResolver");
        handler.ShouldContain("ValidationFieldNames.OfPath(failure.Field, naming)");
        handler.ShouldContain("FieldException field => [(field.Field, field.Message)],");
        foreach (var test in new[] { "Describes_every_endpoint_of_the_modules", "Names_each_parameter_of_the_query_string_in_camel_case",
            "Types_each_number_of_a_request_and_of_a_response_as_a_number", "Leaves_optional_a_field_that_a_response_omits_when_it_is_null" })
            documentTests.ShouldContain($"public async Task {test}()");
        documentTests.ShouldContain("#if (!NoSample)");
        transformerTests.ShouldContain("Types_a_number_without_string_and_keeps_null_and_the_other_types");
        fieldNameTests.ShouldContain("ShouldBe(\"children[1].age\")");
        fieldNameTests.ShouldContain("ShouldBe(\"'secondTransitTeleworkDays' must not be empty.\")");

        // The sample declares the 400 of its two commands, never that of GetBooking, which has no validator.
        var features = Path.Combine(app, "Features", "Bookings");
        File.ReadAllText(Path.Combine(features, "ConfirmBooking", "ConfirmBooking.cs")).ShouldContain("            .ProducesValidationProblem();");
        File.ReadAllText(Path.Combine(features, "CancelBooking", "CancelBooking.cs")).ShouldContain("            .ProducesValidationProblem();");
        File.ReadAllText(Path.Combine(features, "GetBooking", "GetBooking.cs")).ShouldNotContain("ProducesValidationProblem");
        File.ReadAllText(Path.Combine(template, "tests", "MyApp.IntegrationTests", "Features", "Bookings", "ConfirmBooking", "ConfirmBookingTests.cs"))
            .ShouldContain("errors[\"roomId\"].ShouldBe([\"'roomId' must not be empty.\"]);");

        // Every endpoint branch of an item template whose request has a validator, and those alone, chain ProducesValidationProblem().
        foreach (var (root, name, withValidator, withoutValidator) in new[]
            {
                (CommandTemplateRoot(repository), "CommandName", 22, 3),
                (QueryTemplateRoot(repository), "QueryName", 12, 10)
            })
        {
            var slice = File.ReadAllText(Path.Combine(root, "src", "MyApp", "Features", "ModuleName", name, $"{name}.cs"));
            var endpoint = slice[slice.IndexOf($"internal static class {name}Endpoint", StringComparison.Ordinal)..];
            var branches = Regex.Split(endpoint, "\n#(?:if|elif|else)[^\n]*\n").Skip(1).Where(branch => branch.Contains("group.Map")).ToArray();
            branches.Count(branch => branch.Contains(".ProducesValidationProblem()")).ShouldBe(withValidator);
            branches.Count(branch => !branch.Contains(".ProducesValidationProblem()")).ShouldBe(withoutValidator);
            Regex.Matches(slice, "\n            \\.ProducesValidationProblem\\(\\)(?:FileEndpointChain)?(?:[;\n]|RequireAuthorizationChain;)").Count.ShouldBe(withValidator);
            endpoint.ShouldContain($"    // {name}Validator answers 400 before the handler, through the pipeline: ProducesValidationProblem() declares it in the OpenAPI");
            File.ReadAllText(Path.Combine(root, "tests", "MyApp.IntegrationTests", "Features", "ModuleName", name, $"{name}Tests.cs"))
                .ShouldContain("problem.Errors.ShouldAllBe(error => error.Value.All(message => message.Contains($\"'{error.Key}'\")));");
        }

        sheet.ShouldContain("`.ProducesValidationProblem()` on the endpoint of a request that has a validator declares it in the OpenAPI document");
        sheet.ShouldContain("such as `year` or `children[1].age`, in its key and in its message");
        addSlice.ShouldContain("\n## The OpenAPI document\n");
        addSlice.ShouldContain("Keep the `.ProducesValidationProblem()` that the template chains on the endpoint of a request that has a validator");
        agents.ShouldContain(line => line.StartsWith("| `src/MyApp/Shared/Http/` | ", StringComparison.Ordinal) && line.Contains("`GET /openapi/v1.json`"));
        agents.ShouldContain(line => line.Contains("naming the fields as the client writes them, such as `year`, before the handler runs, and the endpoint declares it with `.ProducesValidationProblem()`"));
        MarkdownLines(agents).ShouldBeLessThan(150);
    }

    // Keeps the lines dotnet new keeps for the given --no-sample value: AGENTS.md branches only on NoSample, without nesting.
    private static string[] AgentGuidance(string[] lines, bool noSample)
    {
        var kept = new List<string>();
        bool? branch = null;
        foreach (var line in lines)
        {
            switch (line)
            {
                case "<!--#if (!NoSample) -->":
                    branch = !noSample;
                    break;
                case "<!--#if (NoSample) -->":
                    branch = noSample;
                    break;
                case "<!--#else -->" when branch is not null:
                    branch = !branch;
                    break;
                case "<!--#endif -->" when branch is not null:
                    branch = null;
                    break;
                default:
                    if (branch is not false)
                        kept.Add(line);
                    break;
            }
        }

        branch.ShouldBeNull("AGENTS.md has a template condition without its <!--#endif -->.");
        return [.. kept];
    }

    // PB-125: the paragraph of the protected files in "Forbidden" of AGENTS.md, one sentence per line, from its list to the blank
    // line that ends it.
    private static string[] ProtectedFilesParagraph(string[] lines) =>
        [.. lines.SkipWhile(line => !line.StartsWith("Protected files: ", StringComparison.Ordinal)).TakeWhile(line => line.Length > 0)];

    // The lines of a Markdown file as it renders them: a line that continues a paragraph, written one sentence per line so that a
    // three-way merge sees each sentence alone (PB-125), counts with the line it continues. A heading, a table row, a list item, a
    // template condition, an indented line and each line of a code block count alone.
    private static int MarkdownLines(string[] lines)
    {
        var count = 0;
        var inParagraph = false;
        var inCode = false;
        foreach (var line in lines)
        {
            if (line.StartsWith("```", StringComparison.Ordinal))
                inCode = !inCode;
            var paragraph = !inCode && !line.StartsWith("```", StringComparison.Ordinal) && line.Length > 0
                && !Regex.IsMatch(line, @"^(#{1,6} |\||[-*] |\d+\. |<!--|\s)");
            if (!(paragraph && inParagraph))
                count++;
            inParagraph = paragraph;
        }

        return count;
    }

    private static string PackageVersion(string repositoryRoot) =>
        XDocument.Load(Path.Combine(repositoryRoot, "Directory.Build.props"))
            .Descendants()
            .Single(element => element.Name.LocalName == "HardSliceVersion")
            .Value;

    // The template keeps the reference in a comment that dotnet new uncomments: the repository builds the template content without the package.
    private static string AnalyzerReferenceVersion(string packagesProps)
    {
        var reference = Regex.Match(
            packagesProps,
            """<GlobalPackageReference\s+Include="HardSlice\.Analyzers"\s+Version="(?<version>[^"]+)"\s*/>""");
        reference.Success.ShouldBeTrue("The template no longer references HardSlice.Analyzers.");
        return reference.Groups["version"].Value;
    }

    private static string TemplateEntry(ZipArchive archive, string path)
    {
        var entry = archive.Entries.Single(candidate => candidate.FullName.Replace('\\', '/').EndsWith($"/hardslice-api/{path}", StringComparison.Ordinal));
        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
    }

    private static readonly string[] CommandTemplateFiles =
    [
        ".template.config/dotnetcli.host.json",
        ".template.config/template.json",
        "src/MyApp/Features/ModuleName/CommandName/CommandName.cs",
        "tests/MyApp.IntegrationTests/Features/ModuleName/CommandName/CommandNameTests.cs",
        "tests/MyApp.Tests/Features/ModuleName/CommandName/CommandNameValidatorTests.cs"
    ];

    private static readonly string[] QueryTemplateFiles =
    [
        ".template.config/dotnetcli.host.json",
        ".template.config/template.json",
        "src/MyApp/Features/ModuleName/QueryName/QueryName.cs",
        "tests/MyApp.IntegrationTests/Features/ModuleName/QueryName/QueryNameTests.cs",
        "tests/MyApp.Tests/Features/ModuleName/QueryName/QueryNameValidatorTests.cs"
    ];

    private static readonly string[] ModuleTemplateFiles =
    [
        ".template.config/dotnetcli.host.json",
        ".template.config/template.json",
        "src/MyApp/Features/ModuleName/ModuleNameModule.cs",
        "src/MyApp/Features/ModuleName/ModuleNameModule.Policy.cs",
        "src/MyApp/Features/ModuleName/ModuleNameModule.Environment.cs"
    ];

    private static readonly string[] AggregateTemplateFiles =
    [
        ".template.config/dotnetcli.host.json",
        ".template.config/template.json",
        "src/MyApp.Domain/ModuleName/AggregateName.cs",
        "src/MyApp.Domain/ModuleName/AggregateName.Singleton.cs",
        "src/MyApp.Domain/ModuleName/AggregateNameId.cs",
        "src/MyApp/Features/ModuleName/AggregateNameConfiguration.cs",
        "tests/MyApp.IntegrationTests/Features/ModuleName/AggregateNameConfigurationTests.cs",
        "tests/MyApp.Tests/Domain/ModuleName/AggregateNameTests.cs"
    ];

    private static readonly string[] EntityTemplateFiles =
    [
        ".template.config/dotnetcli.host.json",
        ".template.config/template.json",
        "src/MyApp.Domain/ModuleName/EntityName.cs",
        "src/MyApp.Domain/ModuleName/EntityNameId.cs",
        "src/MyApp/Features/ModuleName/AggregateNameIdConverter.cs",
        "src/MyApp/Features/ModuleName/EntityNameConfiguration.cs",
        "tests/MyApp.Tests/Domain/ModuleName/EntityNameTests.cs"
    ];

    private static readonly string[] ValueObjectTemplateFiles =
    [
        ".template.config/dotnetcli.host.json",
        ".template.config/template.json",
        "src/MyApp.Domain/ModuleName/ValueObjectName.cs",
        "tests/MyApp.Tests/Domain/ModuleName/SamplesClassName.cs",
        "tests/MyApp.Tests/Domain/ModuleName/ValueObjectNameTests.cs"
    ];

    private static readonly string[] EventTemplateFiles =
    [
        ".template.config/dotnetcli.host.json",
        ".template.config/template.json",
        "src/MyApp.Domain/ModuleName/Events/EventName.cs",
        "src/MyApp/Features/ReactionModule/ReactionSlice/ReactionSlice.cs",
        "tests/MyApp.IntegrationTests/Features/ReactionModule/ReactionSlice/ReactionSliceTests.cs"
    ];

    private static readonly string[] ConditionTemplateFiles =
    [
        ".template.config/dotnetcli.host.json",
        ".template.config/template.json",
        "src/MyApp/Features/ModuleName/CommandName/CommandNameCondition.cs",
        "tests/MyApp.IntegrationTests/Features/ModuleName/CommandName/CommandNameConditionTests.cs"
    ];

    // The files of the item template under <folder> of the package, relative to that folder.
    private static IEnumerable<string> PackedFiles(ZipArchive archive, string folder) =>
        archive.Entries.Select(entry => entry.FullName.Replace('\\', '/'))
            .Where(entry => entry.Contains(folder, StringComparison.Ordinal))
            .Select(entry => entry[(entry.IndexOf(folder, StringComparison.Ordinal) + folder.Length)..])
            .Order(StringComparer.Ordinal);

    private static string CommandTemplateRoot(string repositoryRoot) =>
        Path.Combine(repositoryRoot, "src", "HardSlice.Templates", "content", "hardslice-command");

    private static string QueryTemplateRoot(string repositoryRoot) =>
        Path.Combine(repositoryRoot, "src", "HardSlice.Templates", "content", "hardslice-query");

    private static string ModuleTemplateRoot(string repositoryRoot) =>
        Path.Combine(repositoryRoot, "src", "HardSlice.Templates", "content", "hardslice-module");

    private static string AggregateTemplateRoot(string repositoryRoot) =>
        Path.Combine(repositoryRoot, "src", "HardSlice.Templates", "content", "hardslice-aggregate");

    private static string EntityTemplateRoot(string repositoryRoot) =>
        Path.Combine(repositoryRoot, "src", "HardSlice.Templates", "content", "hardslice-entity");

    private static string ValueObjectTemplateRoot(string repositoryRoot) =>
        Path.Combine(repositoryRoot, "src", "HardSlice.Templates", "content", "hardslice-value-object");

    private static string EventTemplateRoot(string repositoryRoot) =>
        Path.Combine(repositoryRoot, "src", "HardSlice.Templates", "content", "hardslice-event");

    private static string ConditionTemplateRoot(string repositoryRoot) =>
        Path.Combine(repositoryRoot, "src", "HardSlice.Templates", "content", "hardslice-condition");

    private static string TemplateRoot(string repositoryRoot) =>
        Path.Combine(repositoryRoot, "src", "HardSlice.Templates", "content", "hardslice-api");

    private static Dictionary<string, string> PackageVersions(string packagesPropsPath) =>
        XDocument.Load(packagesPropsPath)
            .Descendants()
            .Where(element => element.Name.LocalName == "PackageVersion")
            .ToDictionary(element => element.Attribute("Include")!.Value, element => element.Attribute("Version")!.Value);

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "HardSlice.slnx")))
                return directory.FullName;
        }

        throw new DirectoryNotFoundException("Could not find the HardSlice repository root.");
    }
}
