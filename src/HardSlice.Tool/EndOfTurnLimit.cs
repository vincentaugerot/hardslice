using System.Text.Json;

namespace HardSlice.Tool;

// PB-174: how long the check may take before an agent hands back, 'endOfTurn.maxSeconds' of hardslice.json, which only a maintainer
// changes: a number of seconds, 0 to run no integration test at the end of a turn, or "unlimited" to always run them whole. The
// architecture tests of the solution refuse any other value (HS017): here, a file without the key, or that cannot be read, has the
// default one.
internal static class EndOfTurnLimit
{
    public const string Setting = "endOfTurn.maxSeconds";

    public const string Unlimited = "unlimited";

    public static readonly TimeSpan Default = TimeSpan.FromSeconds(60);

    // A longer limit is none: a day, which also keeps the wait for a command within what a timer can hold.
    private const int LongestSeconds = 86_400;

    private static readonly JsonDocumentOptions Options = new() { CommentHandling = JsonCommentHandling.Skip };

    // The limit of the solution, or null for none.
    public static TimeSpan? Read(string root)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, SettingsMerge.FileName)), Options);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("endOfTurn", out var endOfTurn) || endOfTurn.ValueKind != JsonValueKind.Object
                || !endOfTurn.TryGetProperty("maxSeconds", out var limit))
                return Default;

            if (limit.ValueKind == JsonValueKind.String && limit.GetString() == Unlimited)
                return null;

            return limit.ValueKind == JsonValueKind.Number && limit.TryGetInt32(out var seconds) && seconds >= 0
                ? seconds > LongestSeconds ? null : TimeSpan.FromSeconds(seconds)
                : Default;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return Default;
        }
    }
}
