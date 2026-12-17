namespace MyApp.ArchitectureTests;

public sealed class HardSliceConfigurationTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("hardslice-config").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private const string Contracts =
        """
        "contracts": {
            "entity": "MyApp.Domain.IEntity, MyApp.Domain",
            "aggregateRoot": "MyApp.Domain.IAggregateRoot, MyApp.Domain",
            "domainEvent": "MyApp.Domain.IDomainEvent, MyApp.Domain",
            "command": "MyApp.Shared.Messaging.ICommand`1, MyApp",
            "query": "MyApp.Shared.Messaging.IQuery`1, MyApp",
            "requestHandler": "MyApp.Shared.Messaging.IRequestHandler`2, MyApp",
            "domainEventHandler": "MyApp.Shared.Messaging.IDomainEventHandler`1, MyApp"
        }
        """;

    [Fact]
    public void The_solution_configuration_is_valid()
    {
        var configuration = HardSliceConfiguration.Current;

        configuration.Style.ShouldBe("slices");
        // systemCommand, afterCommitHandler and externalEffect are optional: a file may leave them out.
        configuration.Contracts.Keys.Where(key => key is not ("systemCommand" or "afterCommitHandler" or "externalEffect"))
            .ShouldBe(["entity", "aggregateRoot", "domainEvent", "command", "query", "requestHandler", "domainEventHandler"], ignoreOrder: true);
        configuration.SharedFolders.ShouldNotBeEmpty();
    }

    [Fact]
    public void A_missing_file_fails_explicitly() =>
        Should.Throw<InvalidOperationException>(() => HardSliceConfiguration.Load(Path.Combine(_directory, "hardslice.json")))
            .Message.ShouldStartWith("hardslice.json: no file at");

    [Theory]
    [InlineData("""{ "version": 1, "style": "slices", """, "not valid JSON")]
    [InlineData("""{ "version": 1, "shared": { "allowedFolders": ["Messaging"] } }""", "'style' must be \"slices\"")]
    [InlineData("""{ "version": 1, "style": "layers", "shared": { "allowedFolders": ["Messaging"] } }""", "'style' must be \"slices\"")]
    [InlineData("""{ "version": 1, "style": "slices", #, "modules": [] }""", "unknown key 'modules'")]
    [InlineData("""{ "version": 1, "style": "slices", # }""", "'shared' is missing")]
    [InlineData("""{ "version": 1, "style": "slices", #, "shared": { "allowedFolders": [] } }""", "must be a non-empty array")]
    [InlineData("""{ "version": 1, "style": "slices", #, "shared": { "allowedFolders": ["Messaging/Bus"] } }""", "not a single folder name")]
    [InlineData("""{ "version": 1, "style": "slices", #, "shared": { "allowedFolders": ["Messaging", "Messaging"] } }""", "twice")]
    [InlineData("""{ "version": 1, "style": "slices", #, "shared": { "allowedFolder": ["Messaging"] } }""", "unknown key 'allowedFolder'")]
    public void An_invalid_file_fails_explicitly(string content, string reason)
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, content.Replace("#", Contracts));

        var message = Should.Throw<InvalidOperationException>(() => HardSliceConfiguration.Load(path)).Message;

        message.ShouldStartWith("hardslice.json: ");
        message.ShouldContain(reason);
        message.ShouldContain("Skill: fix-architecture-violation. Doc: 'docs/rules/HS017.md'.");
    }

    [Theory]
    [InlineData("""{ "version": 1, "style": "slices", "shared": { "allowedFolders": ["Messaging"] } }""", "'contracts' is missing")]
    [InlineData("""{ "version": 1, "style": "slices", "contracts": [], "shared": { "allowedFolders": ["Messaging"] } }""", "'contracts' must be a JSON object")]
    [InlineData("""{ "version": 1, "style": "slices", "contracts": { "entities": "MyApp.Domain.IEntity, MyApp.Domain" }, "shared": { "allowedFolders": ["Messaging"] } }""", "unknown key 'entities' in 'contracts'")]
    [InlineData("""{ "version": 1, "style": "slices", "contracts": { "entity": "MyApp.Domain.IEntity, MyApp.Domain" }, "shared": { "allowedFolders": ["Messaging"] } }""", "'contracts.aggregateRoot' is missing")]
    public void An_invalid_contracts_section_fails_explicitly(string content, string reason)
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, content);

        var message = Should.Throw<InvalidOperationException>(() => HardSliceConfiguration.Load(path)).Message;

        message.ShouldStartWith("hardslice.json: ");
        message.ShouldContain(reason);
        message.ShouldContain("Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.");
    }

    [Theory]
    [InlineData("""[]""", "the root must be a JSON object", "Skill: fix-architecture-violation. Doc: 'docs/rules/HS017.md'.")]
    [InlineData("""{ "style": "slices", #, "shared": { "allowedFolders": ["Messaging"] } }""", "'version' is missing", "Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.")]
    [InlineData("""{ "version": "1", "style": "slices", #, "shared": { "allowedFolders": ["Messaging"] } }""", "'version' is \"1\", not a whole number", "Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.")]
    [InlineData("""{ "version": 1.0, "style": "slices", #, "shared": { "allowedFolders": ["Messaging"] } }""", "'version' is 1.0, not a whole number", "Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.")]
    [InlineData("""{ "version": 2, "baseline": {}, "style": "slices", #, "shared": { "allowedFolders": ["Messaging"] } }""", "version 2 is not read by these architecture tests, which read version 1. Fix: update HardSlice.Analyzers", "Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.")]
    public void A_file_without_the_version_these_tests_read_fails_explicitly(string content, string reason, string footer)
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, content.Replace("#", Contracts));

        var message = Should.Throw<InvalidOperationException>(() => HardSliceConfiguration.Load(path)).Message;

        message.ShouldStartWith("hardslice.json: ");
        message.ShouldContain(reason);
        message.ShouldContain(footer);
    }

    [Fact]
    public void A_schema_for_editors_is_accepted()
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, $$"""{ "$schema": "https://example.invalid/hardslice.schema.json", "version": 1, "style": "slices", {{Contracts}}, "shared": { "allowedFolders": ["Messaging"] } }""");

        HardSliceConfiguration.Load(path).Style.ShouldBe("slices");
    }

    // An application without work in the background declares no system command.
    [Fact]
    public void The_system_command_contract_is_optional_and_checked_when_present()
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "shared": { "allowedFolders": ["Messaging"] } }""");
        HardSliceConfiguration.Load(path).Contracts.ShouldNotContainKey("systemCommand");

        var withSystemCommand = Contracts.Replace("\"query\":", "\"systemCommand\": \"MyApp.Shared.Messaging.ISystemCommand`1, MyApp\",\n    \"query\":");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{withSystemCommand}}, "shared": { "allowedFolders": ["Messaging"] } }""");
        HardSliceConfiguration.Load(path).Contracts["systemCommand"].ShouldBe("MyApp.Shared.Messaging.ISystemCommand`1, MyApp");

        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{withSystemCommand.Replace("ISystemCommand`1, MyApp", "ISystemCommand`1")}}, "shared": { "allowedFolders": ["Messaging"] } }""");
        Should.Throw<InvalidOperationException>(() => HardSliceConfiguration.Load(path)).Message
            .ShouldContain("'contracts.systemCommand' is \"MyApp.Shared.Messaging.ISystemCommand`1\", not \"<metadata name>, <assembly>\"");
    }

    // A solution generated before the outbox declares neither the after-commit handlers nor the ports of the external effects.
    [Fact]
    public void The_contracts_of_the_outbox_are_optional_and_checked_when_present()
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "shared": { "allowedFolders": ["Messaging"] } }""");
        HardSliceConfiguration.Load(path).Contracts.Keys.ShouldNotContain(key => key == "afterCommitHandler" || key == "externalEffect");

        var withOutbox = Contracts.Replace(
            "\"domainEventHandler\": \"MyApp.Shared.Messaging.IDomainEventHandler`1, MyApp\"",
            "\"domainEventHandler\": \"MyApp.Shared.Messaging.IDomainEventHandler`1, MyApp\",\n    "
                + "\"afterCommitHandler\": \"MyApp.Shared.Messaging.IAfterCommitHandler`1, MyApp\",\n    "
                + "\"externalEffect\": \"MyApp.Shared.Messaging.IExternalEffect, MyApp\"");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{withOutbox}}, "shared": { "allowedFolders": ["Messaging"] } }""");
        var contracts = HardSliceConfiguration.Load(path).Contracts;
        contracts["afterCommitHandler"].ShouldBe("MyApp.Shared.Messaging.IAfterCommitHandler`1, MyApp");
        contracts["externalEffect"].ShouldBe("MyApp.Shared.Messaging.IExternalEffect, MyApp");

        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{withOutbox.Replace("IExternalEffect, MyApp", "IExternalEffect")}}, "shared": { "allowedFolders": ["Messaging"] } }""");
        Should.Throw<InvalidOperationException>(() => HardSliceConfiguration.Load(path)).Message
            .ShouldContain("'contracts.externalEffect' is \"MyApp.Shared.Messaging.IExternalEffect\", not \"<metadata name>, <assembly>\"");
    }

    // PB-159: the paths whose change alone skips the check in CI, optional, so that a file written before it runs the check on every change.
    [Fact]
    public void The_paths_ignored_by_the_ci_are_optional_and_read_when_present()
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "shared": { "allowedFolders": ["Messaging"] } }""");
        HardSliceConfiguration.Load(path).PathsIgnoredByCi.ShouldBe([]);

        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "shared": { "allowedFolders": ["Messaging"] }, "ci": { "pathsIgnore": [] } }""");
        HardSliceConfiguration.Load(path).PathsIgnoredByCi.ShouldBe([]);

        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "shared": { "allowedFolders": ["Messaging"] }, "ci": { "pathsIgnore": ["docs/**", "**/*.md", "web/e2e/[a-z]*.ts"] } }""");
        HardSliceConfiguration.Load(path).PathsIgnoredByCi.ShouldBe(["docs/**", "**/*.md", "web/e2e/[a-z]*.ts"]);
    }

    [Theory]
    [InlineData("""{ "pathsIgnore": ["docs/**"], "paths": [] }""", "unknown key 'paths' in 'ci'")]
    [InlineData("""{ }""", "'ci.pathsIgnore' must be an array")]
    [InlineData("""{ "pathsIgnore": "docs/**" }""", "'ci.pathsIgnore' must be an array")]
    [InlineData("""[]""", "'ci' must be a JSON object")]
    [InlineData("""{ "pathsIgnore": ["/docs/**"] }""", "'ci.pathsIgnore' contains \"/docs/**\", which is not a path relative")]
    [InlineData("""{ "pathsIgnore": [":(exclude)src/**"] }""", "'ci.pathsIgnore' contains \":(exclude)src/**\", which is not a path relative")]
    [InlineData("""{ "pathsIgnore": ["docs/../src/**"] }""", "'ci.pathsIgnore' contains \"docs/../src/**\", which is not a path relative")]
    [InlineData("""{ "pathsIgnore": ["docs\\**"] }""", "which is not a path relative")]
    [InlineData("""{ "pathsIgnore": [""] }""", "'ci.pathsIgnore' contains \"\", which is not a path relative")]
    [InlineData("""{ "pathsIgnore": [42] }""", "'ci.pathsIgnore' contains 42, which is not a path relative")]
    [InlineData("""{ "pathsIgnore": ["docs/**", "docs/**"] }""", "'ci.pathsIgnore' lists \"docs/**\" twice")]
    public void A_malformed_ci_object_fails_explicitly(string ci, string reason)
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "shared": { "allowedFolders": ["Messaging"] }, "ci": {{ci}} }""");

        var message = Should.Throw<InvalidOperationException>(() => HardSliceConfiguration.Load(path)).Message;

        message.ShouldStartWith("hardslice.json: ");
        message.ShouldContain(reason);
    }

    // PB-174, PB-176: the level of the check at the end of a turn and, at the level standard, its limit: both optional.
    [Theory]
    [InlineData(null, "standard", 60)]
    [InlineData("""{ }""", "standard", 60)]
    [InlineData("""{ "maxSeconds": 90 }""", "standard", 90)]
    [InlineData("""{ "level":"standard", "maxSeconds": 0 }""", "standard", 0)]
    [InlineData("""{ "level":"light" }""", "light", null)]
    [InlineData("""{ "level":"strict" }""", "strict", null)]
    public void The_level_of_the_end_of_a_turn_is_optional_and_read_when_present(string? endOfTurn, string level, int? seconds)
    {
        var path = Path.Combine(_directory, "hardslice.json");
        var setting = endOfTurn is null ? "" : $", \"endOfTurn\": {endOfTurn}";
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "shared": { "allowedFolders": ["Messaging"] }{{setting}} }""");

        var configuration = HardSliceConfiguration.Load(path);

        configuration.EndOfTurnLevel.ShouldBe(level);
        configuration.EndOfTurnSeconds.ShouldBe(seconds);
    }

    [Theory]
    [InlineData("""{ "maxSeconds": 60, "seconds": 60 }""", "unknown key 'seconds' in 'endOfTurn'")]
    [InlineData("""60""", "'endOfTurn' must be a JSON object")]
    [InlineData("""{ "level":"fast" }""", "'endOfTurn.level' is \"fast\", not \"light\", \"standard\" or \"strict\"")]
    [InlineData("""{ "level":null }""", "'endOfTurn.level' is null, not \"light\"")]
    [InlineData("""{ "level":"light", "maxSeconds": 60 }""", "'endOfTurn.maxSeconds' is set at the level \"light\", which has no limit")]
    [InlineData("""{ "level":"strict", "maxSeconds": 60 }""", "'endOfTurn.maxSeconds' is set at the level \"strict\", which has no limit")]
    [InlineData("""{ "maxSeconds": -1 }""", "'endOfTurn.maxSeconds' is -1, not a whole number of seconds")]
    [InlineData("""{ "maxSeconds": 1.5 }""", "'endOfTurn.maxSeconds' is 1.5, not a whole number of seconds")]
    [InlineData("""{ "maxSeconds": "unlimited" }""", "'endOfTurn.maxSeconds' is \"unlimited\", not a whole number of seconds")]
    [InlineData("""{ "maxSeconds": null }""", "'endOfTurn.maxSeconds' is null, not a whole number of seconds")]
    public void A_malformed_end_of_a_turn_fails_explicitly(string endOfTurn, string reason)
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "shared": { "allowedFolders": ["Messaging"] }, "endOfTurn": {{endOfTurn}} }""");

        var message = Should.Throw<InvalidOperationException>(() => HardSliceConfiguration.Load(path)).Message;

        message.ShouldStartWith("hardslice.json: ");
        message.ShouldContain(reason);
    }

    // PB-162: the types of packages that HS020 treats as ports of external effects, optional.
    [Fact]
    public void The_external_effects_are_optional_and_read_when_present()
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "shared": { "allowedFolders": ["Messaging"] } }""");
        HardSliceConfiguration.Load(path).ExternalEffects.ShouldBe([]);

        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "externalEffects": ["Chassis.Email.IEmailTransport, Chassis.Email"], "shared": { "allowedFolders": ["Messaging"] } }""");
        HardSliceConfiguration.Load(path).ExternalEffects.ShouldBe(["Chassis.Email.IEmailTransport, Chassis.Email"]);
    }

    [Theory]
    [InlineData("""{ }""", "'externalEffects' must be an array")]
    [InlineData("""["Chassis.Email.IEmailTransport"]""", "'externalEffects' contains \"Chassis.Email.IEmailTransport\", not")]
    [InlineData("""[42]""", "'externalEffects' contains 42, not")]
    [InlineData("""["Chassis.Email.IEmailTransport, Chassis.Email", "Chassis.Email.IEmailTransport, Chassis.Email"]""", "'externalEffects' lists \"Chassis.Email.IEmailTransport, Chassis.Email\" twice")]
    public void A_malformed_list_of_external_effects_fails_explicitly(string effects, string reason)
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "externalEffects": {{effects}}, "shared": { "allowedFolders": ["Messaging"] } }""");

        var message = Should.Throw<InvalidOperationException>(() => HardSliceConfiguration.Load(path)).Message;

        message.ShouldStartWith("hardslice.json: ");
        message.ShouldContain(reason);
        message.ShouldEndWith("Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.");
    }

    // PB-152: the prefix of the routes of the modules, optional, so that a file written before it keeps its meaning.
    [Fact]
    public void The_route_prefix_is_optional_and_read_when_present()
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "shared": { "allowedFolders": ["Messaging"] } }""");
        HardSliceConfiguration.Load(path).RoutePrefix.ShouldBe("");

        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "routes": { "prefix": "" }, "shared": { "allowedFolders": ["Messaging"] } }""");
        HardSliceConfiguration.Load(path).RoutePrefix.ShouldBe("");

        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "routes": { "prefix": "/api/v1-beta" }, "shared": { "allowedFolders": ["Messaging"] } }""");
        HardSliceConfiguration.Load(path).RoutePrefix.ShouldBe("/api/v1-beta");
    }

    [Theory]
    [InlineData("\"api\"", "'routes.prefix' is \"api\", not")]
    [InlineData("\"/api/\"", "'routes.prefix' is \"/api/\", not")]
    [InlineData("\"/\"", "'routes.prefix' is \"/\", not")]
    [InlineData("\"/Api\"", "'routes.prefix' is \"/Api\", not")]
    [InlineData("42", "'routes.prefix' is 42, not")]
    public void A_malformed_route_prefix_fails_explicitly(string prefix, string reason)
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "routes": { "prefix": {{prefix}} }, "shared": { "allowedFolders": ["Messaging"] } }""");

        var message = Should.Throw<InvalidOperationException>(() => HardSliceConfiguration.Load(path)).Message;

        message.ShouldStartWith("hardslice.json: ");
        message.ShouldContain(reason);
        message.ShouldContain("Skill: fix-architecture-violation. Doc: 'docs/rules/HS017.md'.");
    }

    [Theory]
    [InlineData("""{ "prefixes": "/api" }""", "unknown key 'prefixes' in 'routes'")]
    [InlineData("""{ }""", "'routes.prefix' is missing")]
    [InlineData("""[]""", "'routes' must be a JSON object")]
    public void A_malformed_routes_object_fails_explicitly(string routes, string reason)
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts}}, "routes": {{routes}}, "shared": { "allowedFolders": ["Messaging"] } }""");

        Should.Throw<InvalidOperationException>(() => HardSliceConfiguration.Load(path)).Message.ShouldContain(reason);
    }

    [Theory]
    [InlineData("\"MyApp.Domain.IEntity\"")]
    [InlineData("\"IEntity, \"")]
    [InlineData("\"MyApp.Domain.IEntity,MyApp.Domain\"")]
    [InlineData("\"MyApp.Domain.IEntity, MyApp.Domain, Version=1.0.0.0\"")]
    [InlineData("42")]
    public void A_malformed_contract_fails_explicitly(string entity)
    {
        var path = Path.Combine(_directory, "hardslice.json");
        File.WriteAllText(path, $$"""{ "version": 1, "style": "slices", {{Contracts.Replace("\"MyApp.Domain.IEntity, MyApp.Domain\"", entity)}}, "shared": { "allowedFolders": ["Messaging"] } }""");

        var message = Should.Throw<InvalidOperationException>(() => HardSliceConfiguration.Load(path)).Message;

        message.ShouldContain($"'contracts.entity' is {entity}, not \"<metadata name>, <assembly>\"");
        message.ShouldContain("Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.");
    }
}
