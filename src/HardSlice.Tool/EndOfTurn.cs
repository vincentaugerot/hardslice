using System.Text.Json;

namespace HardSlice.Tool;

// PB-176: what the check runs before an agent hands back, by its hook or by check --changed. The check without argument, the one of
// the commit and CI run every step at every level, and no level changes a rule.
internal enum EndOfTurnLevel
{
    // The build with its rules and the search for the TODO(hardslice): markers: no test, so no container runtime either.
    Light,

    // Then the unit tests, the architecture tests and the other test projects, then the integration tests that hold in the limit.
    Standard,

    // The targeted or the full check, to its end.
    Strict,
}

// 'endOfTurn' of hardslice.json, which only a maintainer changes: 'endOfTurn.level', standard without it, and, at that level only,
// 'endOfTurn.maxSeconds', how long the whole check may take, 60 without it, 0 to run no integration test (PB-174). Limit is null at
// the other levels.
internal sealed record EndOfTurn(EndOfTurnLevel Level, TimeSpan? Limit)
{
    public const string LevelSetting = "endOfTurn.level";

    public const string LimitSetting = "endOfTurn.maxSeconds";

    public static readonly EndOfTurn Default = new(EndOfTurnLevel.Standard, TimeSpan.FromSeconds(60));

    // A longer limit is a day, which keeps the wait for a command within what a timer can hold.
    private const int LongestSeconds = 86_400;

    private const string LevelKey = "level";

    private const string LimitKey = "maxSeconds";

    private static readonly JsonDocumentOptions Options = new() { CommentHandling = JsonCommentHandling.Skip };

    // As hardslice.json writes it.
    public string LevelName => Name(Level);

    private static string Name(EndOfTurnLevel level) => level.ToString().ToLowerInvariant();

    // The settings of the solution, or why hardslice.json holds none that can be followed. The tool says it itself: at the level light,
    // the architecture tests, which validate the same keys (HS017), do not run before the agent hands back. A file that is missing, is
    // not a JSON object or has another version gives the default settings: the build that follows reports it (HS900).
    public static (EndOfTurn? Settings, string? Problem) Read(string root)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, SettingsMerge.FileName)), Options);
            var settings = document.RootElement;
            return settings.ValueKind != JsonValueKind.Object
                || !settings.TryGetProperty("version", out var version) || version.GetRawText() != "1"
                || !settings.TryGetProperty("endOfTurn", out var endOfTurn)
                    ? (Default, null)
                    : Read(endOfTurn);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return (Default, null);
        }
    }

    private static (EndOfTurn? Settings, string? Problem) Read(JsonElement endOfTurn)
    {
        if (endOfTurn.ValueKind != JsonValueKind.Object)
            return (null, $"'endOfTurn' is {endOfTurn.GetRawText()}, not a JSON object such as {{ \"{LevelKey}\": \"standard\" }}");

        if (endOfTurn.EnumerateObject().FirstOrDefault(property => property.Name is not (LevelKey or LimitKey)) is { Value.ValueKind: not JsonValueKind.Undefined } unknown)
            return (null, $"'endOfTurn' has an unknown key '{unknown.Name}': its keys are '{LevelKey}' and '{LimitKey}'");

        var level = EndOfTurnLevel.Standard;
        if (endOfTurn.TryGetProperty(LevelKey, out var written))
        {
            var known = Enum.GetValues<EndOfTurnLevel>().Where(candidate => written.ValueKind == JsonValueKind.String && written.GetString() == Name(candidate)).ToArray();
            if (known.Length == 0)
                return (null, $"'{LevelSetting}' is {written.GetRawText()}, not \"light\", \"standard\" or \"strict\"");
            level = known[0];
        }

        if (!endOfTurn.TryGetProperty(LimitKey, out var limit))
            return (new EndOfTurn(level, level == EndOfTurnLevel.Standard ? Default.Limit : null), null);

        if (level != EndOfTurnLevel.Standard)
        {
            return (null, $"'{LimitSetting}' is set at the level \"{Name(level)}\", which has no limit: "
                + $"keep it at the level \"{Name(EndOfTurnLevel.Standard)}\" only");
        }

        return limit.ValueKind == JsonValueKind.Number && limit.TryGetInt32(out var seconds) && seconds >= 0
            ? (new EndOfTurn(level, TimeSpan.FromSeconds(Math.Min(seconds, LongestSeconds))), null)
            : (null, $"'{LimitSetting}' is {limit.GetRawText()}, not a whole number of seconds such as 60, or 0 to run no integration test at the end of a turn");
    }
}
