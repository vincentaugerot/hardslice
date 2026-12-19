using System.Text.RegularExpressions;

namespace HardSlice.Tool;

// PB-188: the last words of a check whose tests fail. dotnet test writes each failure as it happens, then everything that the process
// of the tests wrote, thousands of lines of logs for an application, and ends with counts alone: whoever reads the last lines of the
// check, as an agent does with tail, never learned which test failed.
internal static partial class FailedTests
{
    // The output of the last step that failed on a test, from the root of the solution: in a folder that the .gitignore of the template
    // leaves out, and that no check reads.
    public const string KeptOutput = "TestResults/hardslice-check.log";

    // With one line for the name and one for the message of each test, the whole summary holds in the last 40 lines of the check.
    public const int Listed = 10;

    // A message holds in one line: the kept output has the rest, such as the differences that Shouldly draws.
    public const int MessageLength = 400;

    // The header of a test under dotnet test on Microsoft.Testing.Platform, as 'failed Demo.Tests.RoomTests.Books (12ms)'. Its first
    // word follows the language of the user, so the line that comes next tells it from any other: the assembly of the test, as
    // '  from /app/Demo.Tests.dll (net10.0|x64)'. A skipped test has its reason there, and no duration.
    [GeneratedRegex(@"^\S+ \S.* \((\d+[a-z]+ ?)+\)$")]
    private static partial Regex Header { get; }

    [GeneratedRegex(@"^  \S.* \([^()|]+\|[^()|]+\)$")]
    private static partial Regex Assembly { get; }

    // The first frame of the stack trace ends the message, as '    at Demo.Tests.RoomTests.Books() in /app/RoomTests.cs:line 12'.
    [GeneratedRegex(@"^    \S+ [^\s(]+\(.*\)( |$)")]
    private static partial Regex Frame { get; }

    // dotnet test colors its report on a CI runner, even with its output redirected.
    [GeneratedRegex(@"\x1b\[[0-9;]*m")]
    private static partial Regex Color { get; }

    // The lines that end the check: the first tests that failed, each with its message, how many others did, and where the output is.
    // An output that names no test, as that of a process that crashed, gives the last line alone.
    public static IEnumerable<string> Summary(IEnumerable<string> output)
    {
        var failures = Read([.. output.Select(line => Color.Replace(line, "").TrimEnd())]);
        if (failures.Count > 0)
            yield return $"==> {failures.Count} {(failures.Count == 1 ? "test" : "tests")} failed";

        foreach (var (test, message) in failures.Take(Listed))
        {
            yield return test;
            yield return $"  {message}";
        }

        if (failures.Count > Listed)
            yield return $"... and {failures.Count - Listed} more";

        yield return $"==> The whole output of these tests, with the logs of the application, is in {KeptOutput}: read it there, without running the check again.";
    }

    private static List<(string Test, string Message)> Read(string[] lines)
    {
        var failures = new List<(string, string)>();
        for (var i = 0; i < lines.Length - 1; i++)
        {
            if (!Header.IsMatch(lines[i]) || !Assembly.IsMatch(lines[i + 1]))
                continue;

            var message = string.Join(' ', lines.Skip(i + 2)
                .TakeWhile(line => line is "" or [' ', ..] && !Frame.IsMatch(line))
                .Select(line => line.Trim())
                .Where(line => line.Length > 0));
            failures.Add((Shortened(lines[i]), Shortened(message)));
        }

        return failures;
    }

    private static string Shortened(string text) => text.Length <= MessageLength ? text : $"{text[..MessageLength]}...";
}
