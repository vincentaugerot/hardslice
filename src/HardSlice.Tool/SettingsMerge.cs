using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HardSlice.Tool;

// PB-152: hardslice.json, which the template owns and protects, and whose values a maintainer may set for the solution, such as
// the prefix of the routes of its modules or the folders of Shared. dotnet hardslice upgrade merges it key by key instead of
// rewriting it: a key that the template has and the file lacks is added with the value of the template, in the place that the
// template gives it, and every value of the file is kept, but 'version', the version of the format that the tool of the template
// reads. The list of the folders of Shared keeps each name of the file and gains, after them, each name of the
// template that it lacks: the template writes files in the folders that it allows, as it wrote Shared/Http, which a list kept as
// it was would refuse (HS017). The result is written in the layout of the template: two spaces per level, an array of values on
// one line.
internal static class SettingsMerge
{
    public const string FileName = "hardslice.json";

    // The only list that gains the names of the template. Any other one, such as 'ci.pathsIgnore' (PB-159), keeps the value of the
    // solution: a path that a maintainer took out of it never comes back.
    private const string UnionList = "shared.allowedFolders";

    private static readonly JsonDocumentOptions Options = new() { CommentHandling = JsonCommentHandling.Skip, AllowDuplicateProperties = false };

    // The merged text, and each value of the solution kept that differs from the template, or null when one of the two texts is not
    // a JSON object with each key once: the upgrade then rewrites the file from the template, as any protected file.
    public static Merged? Merge(string solution, string template)
    {
        if (Parse(solution) is not { } solutionRoot || Parse(template) is not { } templateRoot)
            return null;

        var kept = new List<string>();
        var merged = MergeObjects(solutionRoot, templateRoot, "", kept);
        var text = new StringBuilder();
        Write(text, merged, 0);
        if (template.EndsWith('\n'))
            text.Append('\n');
        return new Merged(text.ToString(), kept);
    }

    private static JsonObject? Parse(string text)
    {
        try
        {
            return JsonNode.Parse(text.TrimStart('\uFEFF'), documentOptions: Options) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // The keys of the solution in their order, each key of the template that the solution lacks after the key of the template
    // before it, or first.
    private static JsonObject MergeObjects(JsonObject solution, JsonObject template, string prefix, List<string> kept)
    {
        var keys = solution.Select(property => property.Key).ToList();
        string? previous = null;
        foreach (var (key, _) in template)
        {
            if (!keys.Contains(key))
                keys.Insert(previous is null ? 0 : keys.IndexOf(previous) + 1, key);
            previous = key;
        }

        var result = new JsonObject();
        foreach (var key in keys)
        {
            var inSolution = solution.TryGetPropertyValue(key, out var solutionValue);
            var inTemplate = template.TryGetPropertyValue(key, out var templateValue);
            JsonNode? value;
            if (!inSolution || (prefix.Length == 0 && key == "version" && inTemplate))
                value = templateValue;
            else if (solutionValue is JsonObject solutionObject && templateValue is JsonObject templateObject)
                value = MergeObjects(solutionObject, templateObject, $"{prefix}{key}.", kept);
            else if ($"{prefix}{key}" == UnionList && Names(solutionValue) is { } solutionNames && Names(templateValue) is { } templateNames)
            {
                var names = solutionNames.Concat(templateNames.Except(solutionNames, StringComparer.Ordinal)).ToArray();
                value = new JsonArray([.. names.Select(name => JsonValue.Create(name))]);
                if (!names.SequenceEqual(templateNames, StringComparer.Ordinal))
                    kept.Add($"{prefix}{key}: {Inline(value)}, where the template has {Inline(templateValue)}");
            }
            else
            {
                value = solutionValue;
                if (!inTemplate)
                    kept.Add($"{prefix}{key}: {Inline(solutionValue)}, which the template does not have");
                else if (!JsonNode.DeepEquals(solutionValue, templateValue))
                    kept.Add($"{prefix}{key}: {Inline(solutionValue)}, where the template has {Inline(templateValue)}");
            }

            result[key] = value?.DeepClone();
        }

        return result;
    }

    // The strings of an array of strings, each once, or null for any other value.
    private static string[]? Names(JsonNode? node)
    {
        if (node is not JsonArray array || array.Any(item => item is not JsonValue value || value.GetValueKind() != JsonValueKind.String))
            return null;
        var names = array.Select(item => item!.GetValue<string>()).ToArray();
        return names.Distinct(StringComparer.Ordinal).Count() == names.Length ? names : null;
    }

    private static void Write(StringBuilder text, JsonNode? node, int depth)
    {
        switch (node)
        {
            case JsonObject value when value.Count > 0:
                text.Append("{\n");
                var first = true;
                foreach (var (key, item) in value)
                {
                    if (!first)
                        text.Append(",\n");
                    first = false;
                    text.Append(' ', 2 * (depth + 1)).Append(Quoted(key)).Append(": ");
                    Write(text, item, depth + 1);
                }

                text.Append('\n').Append(' ', 2 * depth).Append('}');
                break;
            case JsonArray array when array.Any(item => item is JsonObject or JsonArray):
                text.Append("[\n");
                for (var index = 0; index < array.Count; index++)
                {
                    if (index > 0)
                        text.Append(",\n");
                    text.Append(' ', 2 * (depth + 1));
                    Write(text, array[index], depth + 1);
                }

                text.Append('\n').Append(' ', 2 * depth).Append(']');
                break;
            default:
                text.Append(Inline(node));
                break;
        }
    }

    // A value on one line: a string as JSON writes it, with only the characters that JSON requires escaped, such as the backquote
    // of 'ICommand`1' left as is.
    private static string Inline(JsonNode? node) => node switch
    {
        null => "null",
        JsonObject value => value.Count == 0 ? "{}" : $"{{ {string.Join(", ", value.Select(property => $"{Quoted(property.Key)}: {Inline(property.Value)}"))} }}",
        JsonArray array => $"[{string.Join(", ", array.Select(Inline))}]",
        JsonValue value when value.GetValueKind() == JsonValueKind.String => Quoted(value.GetValue<string>()),
        _ => node.ToJsonString(),
    };

    private static string Quoted(string value)
    {
        var text = new StringBuilder("\"");
        foreach (var character in value)
        {
            text.Append(character switch
            {
                '"' => "\\\"",
                '\\' => "\\\\",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                < ' ' => "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture),
                _ => character.ToString(),
            });
        }

        return text.Append('"').ToString();
    }

    public sealed record Merged(string Text, IReadOnlyList<string> Kept);
}
