using System.Text.Json;
using System.Text.RegularExpressions;

namespace MyApp.ArchitectureTests;

// hardslice.json at the solution root: the version of its format, the architecture style, the contracts that classify types
// (read by the analyzers, HS900), the prefix of the routes of the modules and the folders Shared may contain (HS017). '$schema'
// is accepted for editors. 'routes' is optional: dotnet new hardslice-module puts its prefix before the route of a new module,
// through the property HardSliceRoutePrefix of Directory.Build.targets, and a file without it has none. 'ci' is optional too:
// 'ci.pathsIgnore' lists the git pathspecs in glob form, such as "docs/**", whose change alone lets the job check of
// .github/workflows/hardslice.yml pass without running the check, and a file without it runs the check on every change.
// 'endOfTurn', optional too, holds 'endOfTurn.maxSeconds', how long dotnet hardslice may check before an agent hands back: past it,
// the integration tests are left to CI. 0 runs none of them then, and "unlimited" always runs them. A file without it allows 60 s.
// 'externalEffects', optional too, lists the types of packages that HS020 treats as ports of external effects, each as a contract,
// such as "Chassis.Email.IEmailTransport, Chassis.Email": the analyzers resolve them.
// A missing or invalid file fails the architecture tests instead of silently falling back to defaults.
internal sealed partial record HardSliceConfiguration(string Style, IReadOnlyDictionary<string, string> Contracts, IReadOnlyList<string> SharedFolders, string RoutePrefix = "", IReadOnlyList<string>? PathsIgnoredByCi = null, IReadOnlyList<string>? ExternalEffects = null, string EndOfTurn = HardSliceConfiguration.DefaultEndOfTurn)
{
    public const string FileName = "hardslice.json";

    // The limit of the check at the end of a turn, in seconds, of a file without 'endOfTurn'.
    public const string DefaultEndOfTurn = "60";

    private const string Fix = "Fix: restore hardslice.json from version control; changing it requires a maintainer decision.";

    // The skill and the sheet that end each message: HS017 for the file and its Shared folders, HS900 for its contracts.
    private const string SharedRule = "Skill: fix-architecture-violation. Doc: 'docs/rules/HS017.md'.";
    private const string ContractsRule = "Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.";

    // The only version of the format these tests read, as the analyzers of the same version.
    public const int Version = 1;

    private static readonly string[] ContractKeys = ["entity", "aggregateRoot", "domainEvent", "command", "systemCommand", "query", "requestHandler", "domainEventHandler", "afterCommitHandler", "externalEffect"];

    // Keys a file may leave out: an application without work in the background declares no system command, and one generated
    // before the outbox declares neither the after-commit handlers nor the ports of the external effects.
    private static readonly string[] OptionalContractKeys = ["systemCommand", "afterCommitHandler", "externalEffect"];

    private static readonly Lazy<HardSliceConfiguration> Solution =
        new(() => Load(Path.Combine(Application.SolutionRoot, FileName)));

    public static HardSliceConfiguration Current => Solution.Value;

    public static HardSliceConfiguration Load(string path)
    {
        if (!File.Exists(path))
            throw Invalid($"no file at '{path}'. The architecture tests read the HardSlice configuration from the solution root.");

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
        }
        catch (JsonException exception)
        {
            throw Invalid($"not valid JSON: {exception.Message}");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw Invalid("the root must be a JSON object.");
            // Checked before the keys: a file of a later version may hold keys that this version does not know.
            ReadVersion(root);
            ExpectObject(root, "the root", "$schema", "version", "style", "contracts", "externalEffects", "routes", "shared", "ci", "endOfTurn");

            if (!root.TryGetProperty("style", out var style) || style.ValueKind != JsonValueKind.String || style.GetString() != "slices")
                throw Invalid("'style' must be \"slices\", the only architecture style these tests check.");

            var contracts = ReadContracts(root);
            var prefix = ReadRoutePrefix(root);
            var pathsIgnore = ReadPathsIgnore(root);
            var externalEffects = ReadExternalEffects(root);
            var endOfTurn = ReadEndOfTurn(root);

            if (!root.TryGetProperty("shared", out var shared))
                throw Invalid("'shared' is missing: it lists the folders Shared may contain.");
            ExpectObject(shared, "'shared'", "allowedFolders");

            if (!shared.TryGetProperty("allowedFolders", out var folders) || folders.ValueKind != JsonValueKind.Array || folders.GetArrayLength() == 0)
                throw Invalid("'shared.allowedFolders' must be a non-empty array of folder names, such as [\"Messaging\", \"Persistence\", \"Behaviors\", \"Http\", \"Monitoring\"].");

            var names = new List<string>();
            foreach (var folder in folders.EnumerateArray())
            {
                if (folder.ValueKind != JsonValueKind.String || !FolderName().IsMatch(folder.GetString()!))
                    throw Invalid($"'shared.allowedFolders' contains {folder.GetRawText()}, which is not a single folder name of Shared.");
                if (names.Contains(folder.GetString()!))
                    throw Invalid($"'shared.allowedFolders' lists \"{folder.GetString()}\" twice.");
                names.Add(folder.GetString()!);
            }

            return new HardSliceConfiguration(style.GetString()!, contracts, names, prefix, pathsIgnore, externalEffects, endOfTurn);
        }
    }

    private static void ReadVersion(JsonElement root)
    {
        if (!root.TryGetProperty("version", out var version))
            throw Invalid($"'version' is missing: the file starts with \"version\": {Version}, the version of its format.", ContractsRule);
        if (version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number) || number < 0 || version.GetRawText().Contains('.'))
            throw Invalid($"'version' is {version.GetRawText()}, not a whole number such as {Version}.", ContractsRule);
        if (number != Version)
        {
            throw new InvalidOperationException(
                $"{FileName}: version {number} is not read by these architecture tests, which read version {Version}. "
                + $"Fix: update HardSlice.Analyzers and the hardslice.tool local tool to the version that wrote {FileName}, then these tests with the template of that version; "
                + $"changing it requires a maintainer decision. {ContractsRule}");
        }
    }

    // Each contract is '<metadata name>, <declaring assembly>'. The analyzers resolve them: HS900 reports a contract they cannot find.
    private static Dictionary<string, string> ReadContracts(JsonElement root)
    {
        if (!root.TryGetProperty("contracts", out var contracts))
            throw Invalid("'contracts' is missing: it declares the types that classify entities, aggregate roots, domain events, commands, system commands, queries, request handlers, domain event handlers, after-commit handlers and the ports of external effects.", ContractsRule);
        ExpectObjectWithKeys(contracts, "'contracts'", ContractKeys, ContractsRule);

        var values = new Dictionary<string, string>();
        foreach (var key in ContractKeys)
        {
            if (!contracts.TryGetProperty(key, out var contract))
            {
                if (OptionalContractKeys.Contains(key))
                    continue;

                throw Invalid($"'contracts.{key}' is missing.", ContractsRule);
            }
            if (contract.ValueKind != JsonValueKind.String || !ContractName().IsMatch(contract.GetString()!))
                throw Invalid($"'contracts.{key}' is {contract.GetRawText()}, not \"<metadata name>, <assembly>\" such as \"MyApp.Domain.IEntity, MyApp.Domain\".", ContractsRule);
            values.Add(key, contract.GetString()!);
        }

        return values;
    }

    // The prefix of the routes of the modules, such as "/api": empty, or lowercase words after slashes, as a route of a module.
    private static string ReadRoutePrefix(JsonElement root)
    {
        if (!root.TryGetProperty("routes", out var routes))
            return "";
        ExpectObject(routes, "'routes'", "prefix");

        if (!routes.TryGetProperty("prefix", out var prefix))
            throw Invalid("'routes.prefix' is missing: it holds the prefix of the routes of the modules, such as \"/api\", or \"\" for none.");
        if (prefix.ValueKind != JsonValueKind.String || !RoutePrefixValue().IsMatch(prefix.GetString()!))
            throw Invalid($"'routes.prefix' is {prefix.GetRawText()}, not \"\" nor lowercase words separated by hyphens, each after a slash, such as \"/api\".");

        return prefix.GetString()!;
    }

    // The paths whose change alone skips the check in CI, each a pattern of a git pathspec in glob form, relative to the root,
    // such as "docs/**" or "**/*.md": never absolute, never above the root, never a magic of git such as ":(exclude)".
    private static IReadOnlyList<string> ReadPathsIgnore(JsonElement root)
    {
        if (!root.TryGetProperty("ci", out var ci))
            return [];
        ExpectObject(ci, "'ci'", "pathsIgnore");

        if (!ci.TryGetProperty("pathsIgnore", out var paths) || paths.ValueKind != JsonValueKind.Array)
            throw Invalid("'ci.pathsIgnore' must be an array of paths relative to the root, such as [\"docs/**\"], or [] to run the check in CI on every change.");

        var patterns = new List<string>();
        foreach (var path in paths.EnumerateArray())
        {
            if (path.ValueKind != JsonValueKind.String || !PathPattern().IsMatch(path.GetString()!) || path.GetString()!.Split('/').Contains(".."))
                throw Invalid($"'ci.pathsIgnore' contains {path.GetRawText()}, which is not a path relative to the root of the solution, such as \"docs/**\".");
            if (patterns.Contains(path.GetString()!))
                throw Invalid($"'ci.pathsIgnore' lists \"{path.GetString()}\" twice.");
            patterns.Add(path.GetString()!);
        }

        return patterns;
    }

    // The seconds that the check before an agent hands back may take, as written, or "unlimited".
    private static string ReadEndOfTurn(JsonElement root)
    {
        if (!root.TryGetProperty("endOfTurn", out var endOfTurn))
            return DefaultEndOfTurn;
        ExpectObject(endOfTurn, "'endOfTurn'", "maxSeconds");

        if (!endOfTurn.TryGetProperty("maxSeconds", out var limit))
            throw Invalid("'endOfTurn.maxSeconds' is missing: it holds the seconds that the check at the end of a turn may take, such as 60, 0 to run no integration test then, or \"unlimited\".");
        if (limit.ValueKind == JsonValueKind.String && limit.GetString() == "unlimited")
            return "unlimited";
        if (limit.ValueKind != JsonValueKind.Number || !limit.TryGetInt32(out var seconds) || seconds < 0 || limit.GetRawText() != $"{seconds}")
            throw Invalid($"'endOfTurn.maxSeconds' is {limit.GetRawText()}, not a whole number of seconds such as 60, 0 to run no integration test at the end of a turn, nor \"unlimited\".");

        return limit.GetRawText();
    }

    // The types of packages that HS020 treats as ports of external effects, each '<metadata name>, <assembly>' as a contract.
    private static IReadOnlyList<string> ReadExternalEffects(JsonElement root)
    {
        if (!root.TryGetProperty("externalEffects", out var effects))
            return [];
        if (effects.ValueKind != JsonValueKind.Array)
            throw Invalid("'externalEffects' must be an array of types of packages, such as [\"Chassis.Email.IEmailTransport, Chassis.Email\"], or [].", ContractsRule);

        var types = new List<string>();
        foreach (var effect in effects.EnumerateArray())
        {
            if (effect.ValueKind != JsonValueKind.String || !ContractName().IsMatch(effect.GetString()!))
                throw Invalid($"'externalEffects' contains {effect.GetRawText()}, not \"<metadata name>, <assembly>\" such as \"Chassis.Email.IEmailTransport, Chassis.Email\".", ContractsRule);
            if (types.Contains(effect.GetString()!))
                throw Invalid($"'externalEffects' lists \"{effect.GetString()}\" twice.", ContractsRule);
            types.Add(effect.GetString()!);
        }

        return types;
    }

    // Unknown keys are rejected: a misspelled key would otherwise be ignored without notice.
    private static void ExpectObject(JsonElement element, string name, params string[] keys) =>
        ExpectObjectWithKeys(element, name, keys, SharedRule);

    private static void ExpectObjectWithKeys(JsonElement element, string name, string[] keys, string rule)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw Invalid($"{name} must be a JSON object.", rule);

        foreach (var property in element.EnumerateObject())
        {
            if (!keys.Contains(property.Name))
                throw Invalid($"unknown key '{property.Name}' in {name}. Allowed keys: {string.Join(", ", keys.Select(key => $"'{key}'"))}.", rule);
        }
    }

    private static InvalidOperationException Invalid(string reason, string rule = SharedRule) =>
        new($"{FileName}: {reason} {Fix} {rule}");

    // A namespace segment, so that the folder matches the namespace of the code it holds.
    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex FolderName();

    // "" or "/api", "/api/v1": the words of a route of dotnet new hardslice-module, each after a slash, none at the end.
    [GeneratedRegex("^(/[a-z0-9]+(-[a-z0-9]+)*)*$")]
    private static partial Regex RoutePrefixValue();

    // A relative path of git, '*', '?', '[...]' and '**' included: no leading '/', ':' or '!', no backslash, no control character.
    [GeneratedRegex(@"^[^/:!\\\p{Cc}][^\\\p{Cc}]*$")]
    private static partial Regex PathPattern();

    // A metadata name ('MyApp.Shared.Messaging.ICommand`1'), a comma, then the simple name of its declaring assembly.
    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*(`[0-9]+)?([.+][A-Za-z_][A-Za-z0-9_]*(`[0-9]+)?)*, [A-Za-z_][A-Za-z0-9_.-]*$")]
    private static partial Regex ContractName();
}
