using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HardSlice.Tool;

// PB-178: the previews up to 0.3.0-preview.7 generated hooks for Claude Code, Codex and Copilot CLI, which ran dotnet hardslice hook
// after each edit and at the end of each turn. HardSlice has none any more: dotnet hardslice upgrade takes them out of the files that
// held them, deletes a file left without anything else, and keeps what a maintainer added beside them.
internal static class RetiredHooks
{
    private const string Command = "dotnet hardslice hook ";

    // The configuration files of the agents that held the hooks.
    public static readonly string[] Files = [".claude/settings.json", ".codex/hooks.json", ".github/hooks/hardslice.json"];

    // The keys of a file that say nothing without a hook or a setting beside them.
    private static readonly string[] Envelope = ["$schema", "version"];

    private static readonly JsonDocumentOptions Reading = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    private static readonly JsonSerializerOptions Writing = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // The text of the file without the hooks of HardSlice, empty when nothing else is left in it, or null when it holds none, or
    // is not a JSON object: it is then left as is.
    public static string? Without(string text)
    {
        JsonObject? root;
        try
        {
            root = JsonNode.Parse(text.TrimStart('\uFEFF'), documentOptions: Reading) as JsonObject;
            if (root?["hooks"] is not JsonObject hooks || !Remove(hooks))
                return null;

            if (hooks.Count == 0)
                root.Remove("hooks");
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            // Not JSON, or a key written twice.
            return null;
        }

        return root.All(property => Envelope.Contains(property.Key)) ? "" : root.ToJsonString(Writing) + "\n";
    }

    // Takes the hooks of HardSlice out of every event, then each event and each group of hooks that they leave empty. Whether one was there.
    private static bool Remove(JsonObject events)
    {
        var removed = false;
        foreach (var (name, value) in events.ToArray())
        {
            if (value is not JsonArray entries)
                continue;

            var before = entries.Count;
            foreach (var entry in entries.OfType<JsonObject>().ToArray())
            {
                // Claude Code and Codex group the hooks of a matcher in an array, Copilot CLI writes one hook per entry.
                if (entry["hooks"] is JsonArray group)
                {
                    var ours = group.OfType<JsonObject>().Where(IsOurs).ToArray();
                    foreach (var hook in ours)
                        group.Remove(hook);
                    removed |= ours.Length > 0;
                    if (ours.Length > 0 && group.Count == 0)
                        entries.Remove(entry);
                }
                else if (IsOurs(entry))
                {
                    entries.Remove(entry);
                    removed = true;
                }
            }

            if (entries.Count == 0 && before > 0)
                events.Remove(name);
        }

        return removed;
    }

    private static bool IsOurs(JsonObject hook) =>
        new[] { "command", "bash", "powershell" }.Any(key =>
            hook[key] is JsonValue value && value.GetValueKind() == JsonValueKind.String
            && value.GetValue<string>().TrimStart().StartsWith(Command, StringComparison.Ordinal));
}
