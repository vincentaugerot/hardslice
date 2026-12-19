namespace HardSlice.Tool.Tests;

// PB-188: the last lines of a check that fails on a test name the tests that failed, with their messages, and say where the logs are.
// The outputs are those of dotnet test of the SDK 10.0.401 on a generated solution, shortened.
public sealed class FailedTestsTests : IDisposable
{
    private const string UnitTests = "dotnet test --project tests/Demo.Tests/Demo.Tests.csproj --no-build";
    private const string IntegrationTests = "dotnet test --project tests/Demo.IntegrationTests/Demo.IntegrationTests.csproj --no-build";
    private const string WhereTheOutputIs =
        "==> The whole output of these tests, with the logs of the application, is in TestResults/hardslice-check.log: read it there, without running the check again.";

    private static readonly string Logs = string.Concat(Enumerable.Repeat(
        "  info: Microsoft.Hosting.Lifetime[0]\n        Application started. Press Ctrl+C to shut down.\n", 1500));

    private readonly CheckHarness _harness = new();

    private string Kept => Path.Combine(_harness.Root, "TestResults", "hardslice-check.log");

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void An_integration_test_that_fails_before_thousands_of_lines_of_logs_is_named_at_the_end_with_its_message()
    {
        var dotnetTest =
            "Running tests from /app/Demo.IntegrationTests.dll (net10.0|x64)\n"
            + "failed Demo.IntegrationTests.GetBookingTests.Returns_404_for_an_unknown_booking (118ms)\n"
            + "  from /app/Demo.IntegrationTests.dll (net10.0|x64)\n"
            + "  Shouldly.ShouldAssertException : response.StatusCode\n      should be\n  HttpStatusCode.NotFound\n      but was\n  HttpStatusCode.InternalServerError\n"
            + "    at Demo.IntegrationTests.GetBookingTests.Returns_404_for_an_unknown_booking() in /app/GetBookingTests.cs:20\n"
            + "    at System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()\n"
            + "    --- End of stack trace from previous location ---\n"
            + "/app/Demo.IntegrationTests.dll (net10.0|x64) failed with 1 error(s) (17s 894ms)\n"
            + $"Exit code: 2\n  Standard output: {Logs}\n"
            + "Test run summary: Failed!\n  total: 140\n  failed: 1\n  duration: 19s 515ms\n";

        var (exitCode, output, error) = _harness.Check(new FakeRunner().Failing(IntegrationTests, 2, dotnetTest));

        exitCode.ShouldBe(1);
        error.ShouldBeEmpty();
        Last(output, 5).ShouldBe([
            "==> Running integration tests",
            "==> 1 test failed",
            "failed Demo.IntegrationTests.GetBookingTests.Returns_404_for_an_unknown_booking (118ms)",
            "  Shouldly.ShouldAssertException : response.StatusCode should be HttpStatusCode.NotFound but was HttpStatusCode.InternalServerError",
            WhereTheOutputIs,
        ]);
        File.ReadAllText(Kept).ShouldBe(dotnetTest);
    }

    [Fact]
    public void Beyond_ten_tests_the_first_ten_are_named_with_the_number_of_the_others_within_forty_lines()
    {
        var failures = string.Concat(Enumerable.Range(1, 13).Select(i => Failure($"failed Demo.Tests.RoomTests.Books({i})", new string('x', 5000))));

        var (_, output, _) = _harness.Check(new FakeRunner().Failing(UnitTests, 2, failures));

        var lines = Last(output, 40);
        lines.ShouldContain("==> 13 tests failed");
        lines.ShouldContain("failed Demo.Tests.RoomTests.Books(1) (12ms)");
        lines.ShouldContain("failed Demo.Tests.RoomTests.Books(10) (12ms)");
        lines.ShouldNotContain("failed Demo.Tests.RoomTests.Books(11) (12ms)");
        lines[^2..].ShouldBe(["... and 3 more", WhereTheOutputIs]);
        lines.ShouldAllBe(line => line.Length < 450);
    }

    // The words of dotnet test follow the language of the user, and a CI runner colors them.
    [Theory]
    [InlineData("échec Demo.Tests.RoomTests.Books (1s 012ms)\n  à partir de /app/Demo.Tests.dll (net10.0|x64)\n  no room\n    sur Demo.Tests.RoomTests.Books() dans /app/RoomTests.cs:9\n", "échec Demo.Tests.RoomTests.Books (1s 012ms)")]
    [InlineData("\e[31mfailed\e[m Demo.Tests.RoomTests.Books\e[90m (12ms)\e[m\n\e[90m  from /app/Demo.Tests.dll (net10.0|x64)\e[m\n\e[31m  no room\e[m\n\e[90m    at Demo.Tests.RoomTests.Books() in /app/RoomTests.cs:9\e[m\n", "failed Demo.Tests.RoomTests.Books (12ms)")]
    public void A_test_is_named_in_any_language_and_without_its_colors(string dotnetTest, string test) =>
        FailedTests.Summary(dotnetTest.Split('\n')).ShouldBe(["==> 1 test failed", test, "  no room", WhereTheOutputIs]);

    // What a test writes, a skipped test and the result of the assembly look like a failure, and are none.
    [Fact]
    public void Only_the_tests_that_failed_are_named()
    {
        string[] dotnetTest =
        [
            "skipped Demo.Tests.RoomTests.Later",
            "  once the rooms have a price (12ms)",
            "  from /app/Demo.Tests.dll (net10.0|x64)",
            .. Failure("failed Demo.Tests.RoomTests.Books(text: \"a (b)\")", "no room").Split('\n', StringSplitOptions.RemoveEmptyEntries),
            "  Standard output",
            "    failed Fake.Test (1ms)",
            "      from /app/Fake.dll (net10.0|x64)",
            "/app/Demo.Tests.dll (net10.0|x64) failed with 1 error(s) (1s 894ms)",
            "Exit code: 2",
        ];

        FailedTests.Summary(dotnetTest).ShouldBe([
            "==> 1 test failed", "failed Demo.Tests.RoomTests.Books(text: \"a (b)\") (12ms)", "  no room", WhereTheOutputIs]);
    }

    // A process that crashes names no test: its error stays where dotnet test wrote it, and the last line says where to read it.
    [Fact]
    public void An_output_that_names_no_test_gives_its_place_alone()
    {
        var (exitCode, output, _) = _harness.Check(new FakeRunner().Failing(UnitTests, 134, "Unhandled exception.\nExit code: 134\n"));

        exitCode.ShouldBe(1);
        Last(output, 2).ShouldBe(["==> Running unit tests", WhereTheOutputIs]);
    }

    // In a terminal, nothing is kept: the summary never points to the output of an earlier check.
    [Fact]
    public void A_failure_in_a_terminal_keeps_the_output_of_dotnet_test_alone()
    {
        _harness.Solution.Write("TestResults/hardslice-check.log", Failure("failed Demo.Tests.Old.Test", "old"));

        var (exitCode, output, _) = _harness.Check(new FakeRunner().Failing(UnitTests, 2));

        exitCode.ShouldBe(1);
        Last(output, 1).ShouldBe(["==> Running unit tests"]);
        File.Exists(Kept).ShouldBeFalse();
    }

    // The agent that fixes the test reads the output between two builds. The next check that runs the tests writes its own.
    [Fact]
    public void The_output_stays_until_the_next_check_that_runs_the_tests_even_when_that_one_stops_at_the_build()
    {
        _harness.Check(new FakeRunner().Failing(UnitTests, 2, Failure("failed Demo.Tests.RoomTests.Books", "no room")));

        _harness.Check(new FakeRunner(), "--build");
        File.Exists(Kept).ShouldBeTrue();

        _harness.Check(new FakeRunner().Failing(CheckHarness.FullBuild, 1));
        File.Exists(Kept).ShouldBeFalse();
    }

    [Fact]
    public void A_check_that_passes_leaves_no_output_behind()
    {
        var runner = new FakeRunner().Failing(IntegrationTests, 0, "Test run summary: Passed!\n");

        var (exitCode, output, _) = _harness.Check(runner);

        exitCode.ShouldBe(0);
        Last(output, 1).ShouldBe(["==> Check passed"]);
        File.Exists(Kept).ShouldBeFalse();
    }

    private static string Failure(string test, string message) =>
        $"{test} (12ms)\n  from /app/Demo.Tests.dll (net10.0|x64)\n  {message}\n    at Demo.Tests.RoomTests.Books() in /app/RoomTests.cs:9\n";

    private static string[] Last(string output, int count) =>
        [.. output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r')).TakeLast(count)];
}
