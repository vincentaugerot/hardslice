using System.Text.RegularExpressions;

namespace HardSlice.Tool;

// PB-150: the modules whose integration tests the end hook and check --changed run when only files of modules changed: the modules
// changed, and those that read them. A file of a module lies in one of its folders, by the layout that the templates generate: src/<App>/Features/<Module>/, src/<App>.Domain/<Module>/, and the same paths under
// tests/<App>.Tests/ (Features/ and Domain/) and tests/<App>.IntegrationTests/ (Features/). Any other file, such as Shared/,
// Program.cs, a migration, a build file, hardslice.json or a test outside a module folder, may change every module: no scope, and the
// full check runs. A module reads another one when one of its C# files names the namespace of its contract or of its domain
// (<App>.Features.<Module>, <App>.Domain.<Module>, or a shorter form such as Features.<Module> or <Module>.Type), or every module
// does when a global using of the solution names it. A test that calls another module by a route written as text is not seen: the
// full check, before the commit or in CI, runs it.
// PB-176: OutsideModules says whether the integration tests outside every module run with those of Tested. The limit of the end of a turn
// leaves them out first.
internal sealed partial record ModuleScope(IReadOnlyList<string> Changed, IReadOnlyList<string> Tested, bool OutsideModules = true)
{
    // The scope of the files changed since the full check last passed, or null when one of them lies outside every module folder.
    // files are those of the solution that git sees now, relative to its root.
    public static ModuleScope? Of(Solution solution, IReadOnlyCollection<string> changed, IEnumerable<string> files, Func<string, string?> read)
    {
        var folders = Folders(solution.Name);
        return changed.All(path => ModuleOf(path, folders) is not null) ? OfModules(solution, changed, files, read) : null;
    }

    // The modules that these files changed and their readers, whatever the files outside every module folder are, or null when none
    // lies in a module folder.
    public static ModuleScope? OfModules(Solution solution, IEnumerable<string> changed, IEnumerable<string> files, Func<string, string?> read)
    {
        var folders = Folders(solution.Name);
        var changedModules = new SortedSet<string>(changed.Select(path => ModuleOf(path, folders)).OfType<string>(), StringComparer.Ordinal);
        if (changedModules.Count == 0)
            return null;

        // The C# files of each module, and the global usings of the other files.
        var sources = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var globalUsings = new List<string>();
        foreach (var path in files)
        {
            var module = ModuleOf(path, folders);
            if (module is not null && path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                if (!sources.TryGetValue(module, out var list))
                    sources[module] = list = [];
                list.Add(path);
            }
            else if (module is null && IsGlobalUsingSource(path))
            {
                globalUsings.Add(path);
            }
        }

        // A file that cannot be read may name the module: it is read as naming it.
        var texts = new Dictionary<string, string?>(StringComparer.Ordinal);
        bool Names(string path, Regex reference, bool globalUsingsOnly = false)
        {
            if (!texts.TryGetValue(path, out var text))
                texts[path] = text = read(path);
            return text is null || (globalUsingsOnly ? GlobalUsings(text).Any(reference.IsMatch) : reference.IsMatch(text));
        }

        // The readers of a changed module only, not those of its readers: on Brenier Demo Location, where the module that seeds the
        // demonstration reads every other one, the modules that they read would take every module of the solution. A test of a
        // reader of a reader that a change breaks fails at the full check, before the commit and in CI.
        var tested = new SortedSet<string>(changedModules, StringComparer.Ordinal);
        foreach (var module in changedModules)
        {
            var reference = Reference(module);
            if (globalUsings.Any(path => Names(path, reference, globalUsingsOnly: true)))
            {
                // A global using brings the module to every file: every module reads it.
                tested.UnionWith(sources.Keys);
                continue;
            }

            tested.UnionWith(sources.Where(source => !tested.Contains(source.Key) && source.Value.Any(path => Names(path, reference))).Select(source => source.Key).ToArray());
        }

        return new ModuleScope([.. changedModules], [.. tested]);
    }

    // The modules that have integration tests: those whose folder in tests/<App>.IntegrationTests/Features/ holds a C# file.
    public static IReadOnlyList<string> WithIntegrationTests(Solution solution)
    {
        var features = new DirectoryInfo(Path.Combine(solution.Root, "tests", $"{solution.Name}.IntegrationTests", "Features"));
        return features.Exists
            ? [.. features.EnumerateDirectories()
                .Where(module => Identifier().IsMatch(module.Name) && module.EnumerateFiles("*.cs", SearchOption.AllDirectories).Any())
                .Select(module => module.Name).Order(StringComparer.Ordinal)]
            : [];
    }

    // The filter of xUnit v3 that runs the integration tests of the tested modules, in the namespace of their folder, and, with
    // OutsideModules, every integration test outside the namespace of Features.
    public string IntegrationTestsQuery(string applicationName)
    {
        var features = $"{applicationName}.IntegrationTests.Features";
        var namespaces = Tested.SelectMany(module => new[] { $"({features}.{module})", $"({features}.{module}.*)" });
        return $"/*/{string.Join('|', OutsideModules ? namespaces.Append($"(!{features}.*)") : namespaces)}/*/*";
    }

    // The module folders of the solution, each a prefix of the path of a file followed by the name of its module.
    private static string[] Folders(string name) =>
    [
        $"src/{name}/Features/",
        $"src/{name}.Domain/",
        $"tests/{name}.Tests/Features/",
        $"tests/{name}.Tests/Domain/",
        $"tests/{name}.IntegrationTests/Features/",
    ];

    // The module of a file in a module folder, its folder of first level, or null: a file directly in the folder, as the base types
    // of src/<App>.Domain/, belongs to no module, nor a folder whose name is no C# identifier, which no namespace can follow.
    private static string? ModuleOf(string path, string[] folders)
    {
        foreach (var folder in folders)
        {
            if (!path.StartsWith(folder, StringComparison.Ordinal))
                continue;

            var rest = path[folder.Length..];
            var slash = rest.IndexOf('/');
            return slash > 0 && Identifier().IsMatch(rest[..slash]) ? rest[..slash] : null;
        }

        return null;
    }

    private static bool IsGlobalUsingSource(string path) =>
        path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".props", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".targets", StringComparison.OrdinalIgnoreCase);

    // The lines of a file that declare a global using, in C# or as an item <Using> of MSBuild.
    private static IEnumerable<string> GlobalUsings(string text) =>
        text.Split('\n').Where(line => line.TrimStart().StartsWith("global using ", StringComparison.Ordinal) || line.Contains("<Using ", StringComparison.Ordinal));

    // A reference to the contract or the domain of the module: its namespace after Features or Domain, or its name before a dot
    // that no other name precedes, as a type of the module named from a sibling namespace. A false match only runs more tests.
    private static Regex Reference(string module)
    {
        var name = Regex.Escape(module);
        return new Regex($@"\b(?:Features|Domain)\.{name}\b|(?<![\w.]){name}\.\w", RegexOptions.CultureInvariant);
    }

    [GeneratedRegex(@"^[\p{L}_][\p{L}\p{Nd}_]*$")]
    private static partial Regex Identifier();
}
