using System.Text.RegularExpressions;

namespace HardSlice.Tool;

// PB-160: the merge of the model snapshot of EF Core, entity by entity. dotnet ef writes the snapshot as a few lines of annotations,
// then one block 'modelBuilder.Entity("<type>", b => { ... });' per entity, after a blank line, sorted by type, then the blocks of
// their relationships and of their navigations, then the end of the method. A merge of its lines, as git merge-file does, puts the
// entities that the template adds where the application added its own, as a conflict, and without a base of the merge its diff
// removes every table of the application (Brenier 21). Merged block by block, the snapshot keeps the entities of the application,
// gains those that the template adds, and takes the changes of the template to an entity that the application did not change.
internal static partial class ModelSnapshotMerge
{
    // A snapshot of EF Core, by the name that dotnet ef gives it: <Context>ModelSnapshot.cs.
    public static bool IsSnapshot(string relativePath) => relativePath.EndsWith("ModelSnapshot.cs", StringComparison.OrdinalIgnoreCase);

    // The model that the template generated last for a solution that recorded no snapshot of it: the target model of the last
    // migration of the template that the solution already holds, read from its .Designer.cs, or an empty model when it holds none.
    // Its lines around the entities are unknown: the merge keeps those of the solution. Null when that model cannot be read.
    public static Snapshot? BaseFromMigrations(IReadOnlyList<string> templateDesigners, Func<string, bool> inSolution, Func<string, string> read)
    {
        var ordered = templateDesigners.Order(StringComparer.Ordinal).ToArray();
        var firstAdded = Array.FindIndex(ordered, designer => !inSolution(designer));
        var last = firstAdded < 0 ? ordered.Length - 1 : firstAdded - 1;
        if (last < 0)
            return new Snapshot(null, [], null);
        var model = Parse(read(ordered[last]));
        return model is null ? null : model with { Head = null, Tail = null };
    }

    // A snapshot, or the target model of a migration: its lines before the entities, its blocks, and its lines after them. A null
    // head or tail is unknown.
    public sealed record Snapshot(string[]? Head, IReadOnlyList<Block> Blocks, string[]? Tail);

    // A block of an entity, identified by its type and its kind: its definition, its relationships or its navigations.
    public sealed record Block(string Name, BlockKind Kind, string[] Lines)
    {
        public string Key => $"{Name}#{Kind}";

        public string Text => string.Join('\n', Lines);
    }

    public enum BlockKind
    {
        Definition,
        Relationships,
        Navigations,
    }

    // The merged text and what it took from the template, or why it could not merge, with the entities to bring from the template.
    public sealed record Result(string? Text, IReadOnlyList<string> Added, IReadOnlyList<string> Updated, IReadOnlyList<string> Removed, string? Failure, IReadOnlyList<string> ToBring);

    [GeneratedRegex("""^(?<indent>[ \t]*)modelBuilder\.Entity\("(?<name>[^"]+)", b =>$""", RegexOptions.CultureInvariant)]
    private static partial Regex EntityStart();

    [GeneratedRegex("""^[ \t]*\.HasAnnotation\("ProductVersion", "[^"]*"\)""", RegexOptions.CultureInvariant)]
    private static partial Regex ProductVersion();

    private const string EndOfModel = "#pragma warning restore";

    // The snapshot of the text with \n line breaks, or null when it is not in the layout that dotnet ef writes.
    public static Snapshot? Parse(string text)
    {
        var lines = text.Split('\n');
        var blocks = new List<Block>();
        var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
        string[]? head = null;
        var index = 0;
        while (index < lines.Length)
        {
            var start = EntityStart().Match(lines[index]);
            if (start.Success)
            {
                // Each block follows a blank line, which the snapshot writes before it.
                if (index == 0 || lines[index - 1].Length != 0)
                    return null;
                head ??= lines[..(index - 1)];
                var end = Array.IndexOf(lines, start.Groups["indent"].Value + "    });", index + 1);
                if (end < 0)
                    return null;
                var name = start.Groups["name"].Value;
                var block = lines[index..(end + 1)];
                var occurrence = occurrences.GetValueOrDefault(name);
                occurrences[name] = occurrence + 1;
                var kind = occurrence == 0 ? BlockKind.Definition
                    : block.Any(line => line.Contains(".HasOne(", StringComparison.Ordinal) || line.Contains(".HasForeignKey(", StringComparison.Ordinal)) ? BlockKind.Relationships
                    : BlockKind.Navigations;
                if (blocks.Any(other => other.Name == name && other.Kind == kind))
                    return null;
                blocks.Add(new Block(name, kind, block));
                index = end + 1;
                // After a block: the blank line of the next one, or the end of the model.
                if (index < lines.Length && lines[index].StartsWith(EndOfModel, StringComparison.Ordinal))
                    return new Snapshot(head, blocks, lines[index..]);
                if (index + 1 >= lines.Length || lines[index].Length != 0 || !EntityStart().IsMatch(lines[index + 1]))
                    return null;
                index++;
                continue;
            }

            if (lines[index].StartsWith(EndOfModel, StringComparison.Ordinal))
                return blocks.Count == 0 ? new Snapshot(lines[..index], blocks, lines[index..]) : null;
            if (head is not null)
                return null;
            index++;
        }

        return null;
    }

    // The three-way merge of the snapshot of the solution with that of the template, from the base: block by block for the
    // entities, and for the lines around them as a whole, the using directives joined and the version of EF Core that wrote them
    // left out of the comparison. Null base: the model that the template generated last cannot be read, nothing merges.
    public static Result Merge(string solution, Snapshot? @base, string template)
    {
        var templateSnapshot = Parse(template);
        if (templateSnapshot is null)
            return Failed("the snapshot of the template is not in the layout that dotnet ef writes", []);
        var solutionSnapshot = Parse(solution);
        if (solutionSnapshot is null)
            return Failed("it is not in the layout that dotnet ef writes, a blank line before each block 'modelBuilder.Entity' and no other line between them", Names(templateSnapshot.Blocks));
        if (@base is null)
            return Failed("the model that the template generated before, the base of the merge, cannot be read", Differing(templateSnapshot.Blocks, solutionSnapshot.Blocks));

        var merged = solutionSnapshot.Blocks.ToList();
        var baseBlocks = @base.Blocks.ToDictionary(block => block.Key, StringComparer.Ordinal);
        var templateBlocks = templateSnapshot.Blocks.ToDictionary(block => block.Key, StringComparer.Ordinal);
        List<string> added = [], updated = [], removed = [], conflicts = [];
        foreach (var key in @base.Blocks.Concat(templateSnapshot.Blocks).Select(block => block.Key).Distinct(StringComparer.Ordinal))
        {
            var baseBlock = baseBlocks.GetValueOrDefault(key);
            var templateBlock = templateBlocks.GetValueOrDefault(key);
            var index = merged.FindIndex(block => block.Key == key);
            var solutionBlock = index < 0 ? null : merged[index];
            if (baseBlock?.Text == templateBlock?.Text || solutionBlock?.Text == templateBlock?.Text)
                continue;
            if (solutionBlock?.Text != baseBlock?.Text)
                conflicts.Add((templateBlock ?? baseBlock)!.Name);
            else if (templateBlock is null)
            {
                merged.RemoveAt(index);
                removed.Add(baseBlock!.Name);
            }
            else if (solutionBlock is null)
            {
                merged.Insert(InsertionIndex(merged, templateBlock), templateBlock);
                added.Add(templateBlock.Name);
            }
            else
            {
                merged[index] = templateBlock;
                updated.Add(templateBlock.Name);
            }
        }

        var changedByTemplate = Differing(templateSnapshot.Blocks, @base.Blocks);
        if (conflicts.Count > 0)
        {
            var names = Distinct(conflicts);
            return Failed($"the solution and the template both changed the {(names.Length == 1 ? "entity" : "entities")} {Join(names)}", changedByTemplate);
        }

        var head = Around(solutionSnapshot.Head!, @base.Head, templateSnapshot.Head!, withUsings: true);
        var tail = Around(solutionSnapshot.Tail!, @base.Tail, templateSnapshot.Tail!, withUsings: false);
        if (head is null || tail is null)
            return Failed("the solution and the template both changed its lines around the entities", changedByTemplate);

        var lines = new List<string>(head);
        // A solution without entities may end its lines with a blank line, which the first block writes before itself.
        if (merged.Count > 0 && solutionSnapshot.Blocks.Count == 0 && lines is [.., ""])
            lines.RemoveAt(lines.Count - 1);
        foreach (var block in merged)
        {
            lines.Add("");
            lines.AddRange(block.Lines);
        }

        lines.AddRange(tail);
        return new Result(string.Join('\n', lines), Distinct(added), Distinct(updated), Distinct(removed), null, []);
    }

    private static string[] Distinct(IEnumerable<string> names) => [.. names.Distinct(StringComparer.Ordinal)];

    private static string[] Names(IEnumerable<Block> blocks) => Distinct(blocks.Select(block => block.Name));

    // The entities of the blocks that the other snapshot lacks or holds otherwise.
    private static string[] Differing(IReadOnlyList<Block> blocks, IReadOnlyList<Block> other)
    {
        var texts = other.ToDictionary(block => block.Key, block => block.Text, StringComparer.Ordinal);
        return Names(blocks.Where(block => texts.GetValueOrDefault(block.Key) != block.Text));
    }

    private static Result Failed(string reason, string[] toBring) => new(null, [], [], [], reason, toBring);

    // Where dotnet ef would write the block: before the first block of a later kind, or of the same kind with a greater type.
    private static int InsertionIndex(List<Block> blocks, Block block)
    {
        var index = blocks.FindIndex(other => other.Kind > block.Kind || (other.Kind == block.Kind && string.CompareOrdinal(other.Name, block.Name) > 0));
        return index < 0 ? blocks.Count : index;
    }

    // The lines around the entities: those of the template when the solution kept those of the base, else those of the solution,
    // unless both changed them. Neither the using directives nor the version of EF Core that wrote the snapshot decide: the using
    // directives that the template adds join those of the solution, in their order. Unknown base: the lines of the solution.
    private static string[]? Around(string[] solution, string[]? @base, string[] template, bool withUsings)
    {
        string Compared(string[] lines) =>
            string.Join('\n', lines.Where(line => !(withUsings && IsUsing(line))).Select(line => ProductVersion().Replace(line, "")));

        string[] result;
        if (@base is null || Compared(template) == Compared(@base) || Compared(solution) == Compared(template))
            result = solution;
        else if (Compared(solution) == Compared(@base))
            result = template;
        else
            return null;

        if (!withUsings)
            return result;
        var lines = result.ToList();
        foreach (var @using in template.Where(IsUsing).Except(result.Where(IsUsing), StringComparer.Ordinal))
        {
            var after = lines.FindIndex(line => IsUsing(line) && UsingOrder(line, @using) > 0);
            lines.Insert(after >= 0 ? after : lines.FindLastIndex(IsUsing) + 1, @using);
        }

        return [.. lines];
    }

    // The order of dotnet ef: the namespaces of System first, then the others, each in ordinal order.
    private static int UsingOrder(string left, string right)
    {
        static string Namespace(string line) => line["using ".Length..^1];
        static bool OfSystem(string line) => Namespace(line) is "System" || Namespace(line).StartsWith("System.", StringComparison.Ordinal);

        var system = OfSystem(right).CompareTo(OfSystem(left));
        return system != 0 ? system : string.CompareOrdinal(Namespace(left), Namespace(right));
    }

    private static bool IsUsing(string line) => line.StartsWith("using ", StringComparison.Ordinal) && line.EndsWith(';');

    // "A", "A and B", "A, B and C".
    public static string Join(IReadOnlyList<string> names) =>
        names.Count <= 1 ? string.Concat(names) : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
}
