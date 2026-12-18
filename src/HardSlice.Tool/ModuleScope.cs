using System.Text.RegularExpressions;

namespace HardSlice.Tool;

// PB-150: the modules whose integration tests check --changed runs when what changed reaches some modules only: the modules changed, and
// those that read them. A file of a module lies in one of its folders, by the layout that the templates generate: src/<App>/Features/<Module>/
// and src/<App>.Domain/<Module>/, and its integration tests in tests/<App>.IntegrationTests/Features/<Module>/, whose change runs them alone.
// PB-182: some files outside these folders change no other module. The unit and architecture tests always run whole, and so do the
// integration test classes outside Features. A migration and its snapshot follow the mapping of a module that changed with them, and the
// integration test of the pending migrations, outside Features, compares them with every mapping. In Program.cs, the lines that register
// a module that changed belong to it. Any other file, such as Shared/, another line of Program.cs, a build file, hardslice.json or
// AppFactory, may change every module: no scope, and the full check runs. A module reads another one when one of its C# files names the namespace of its contract or of its domain
// (<App>.Features.<Module>, <App>.Domain.<Module>, or a shorter form such as Features.<Module> or <Module>.Type), or every module
// does when a global using of the solution names it. A test that calls another module by a route written as text is not seen: the
// full check, before the commit or in CI, runs it.
internal sealed partial record ModuleScope(IReadOnlyList<string> Changed, IReadOnlyList<string> Tested)
{
    public static string Program(Solution solution) => $"src/{solution.Name}/Program.cs";

    // The scope of the files changed since a state that passed, or null when one of them, outside, may change every module. files are
    // those of the solution that git sees now, relative to its root, and programBefore the text of Program.cs in that state.
    public static ModuleScope? Of(
        Solution solution, IReadOnlyCollection<string> changed, IEnumerable<string> files, Func<string, string?> read, string? programBefore, out string? outside)
    {
        outside = null;
        if (changed.Count == 0)
            return null;

        var sourceFolders = SourceFolders(solution.Name);
        var testFolders = new[] { $"tests/{solution.Name}.IntegrationTests/Features/" };
        var folders = sourceFolders.Concat(testFolders).ToArray();
        var changedModules = new SortedSet<string>(StringComparer.Ordinal);
        var changedTests = new SortedSet<string>(StringComparer.Ordinal);
        var others = new List<string>();
        foreach (var path in changed)
        {
            if (ModuleOf(path, sourceFolders) is { } module)
                changedModules.Add(module);
            else if (ModuleOf(path, testFolders) is { } testedModule)
                changedTests.Add(testedModule);
            else if (!AlwaysRuns(path, solution.Name))
                others.Add(path);
        }

        outside = others.FirstOrDefault(path =>
            !(path.StartsWith($"src/{solution.Name}/Shared/Persistence/Migrations/", StringComparison.Ordinal) && changedModules.Count > 0)
            && !(path == Program(solution) && OnlyRegisters(changedModules, programBefore, read(path))));
        if (outside is not null)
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
        var tested = new SortedSet<string>(changedModules.Concat(changedTests), StringComparer.Ordinal);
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

        return new ModuleScope([.. changedModules.Union(changedTests).Order(StringComparer.Ordinal)], [.. tested]);
    }

    // The tests that every mode of the check with tests runs, whatever changed: the projects of the unit and architecture tests, and the
    // test classes of the integration tests outside Features. A helper beside them, such as AppFactory, may serve every module.
    private static bool AlwaysRuns(string path, string name) =>
        path.StartsWith($"tests/{name}.Tests/", StringComparison.Ordinal)
        || path.StartsWith($"tests/{name}.ArchitectureTests/", StringComparison.Ordinal)
        || (path.StartsWith($"tests/{name}.IntegrationTests/", StringComparison.Ordinal)
            && !path.StartsWith($"tests/{name}.IntegrationTests/Features/", StringComparison.Ordinal)
            && path.EndsWith("Tests.cs", StringComparison.Ordinal));

    // Whether Program.cs differs only by the lines that dotnet new hardslice-module prints for modules that changed: the using of the
    // module, AddFleetModule and MapFleetModule. The other lines are the same, in the same order.
    private static bool OnlyRegisters(IEnumerable<string> modules, string? before, string? after)
    {
        if (before is null || after is null)
            return false;

        var names = string.Join('|', modules.Select(Regex.Escape));
        if (names.Length == 0)
            return false;

        var registration = new Regex($@"^\s*(?:using\s+[\w.]+\.Features\.(?:{names});|[\w.]+\.(?:Add|Map)(?:{names})Module\([^;{{}}]*\);)\s*$", RegexOptions.CultureInvariant);
        IEnumerable<string> Others(string text) =>
            text.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0 && !registration.IsMatch(line));
        return Others(before).SequenceEqual(Others(after), StringComparer.Ordinal);
    }

    // The filter of xUnit v3 that runs the integration tests of the tested modules, in the namespace of their folder, and every
    // integration test outside the namespace of Features, alone when no module is to test.
    public string IntegrationTestsQuery(string applicationName)
    {
        var features = $"{applicationName}.IntegrationTests.Features";
        var namespaces = Tested.SelectMany(module => new[] { $"({features}.{module})", $"({features}.{module}.*)" });
        return $"/*/{string.Join('|', namespaces.Append($"(!{features}.*)"))}/*/*";
    }

    // The folders of the code of the modules, each a prefix of the path of a file followed by the name of its module.
    private static string[] SourceFolders(string name) => [$"src/{name}/Features/", $"src/{name}.Domain/"];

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
