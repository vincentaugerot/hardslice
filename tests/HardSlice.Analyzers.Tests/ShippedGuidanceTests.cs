namespace HardSlice.Analyzers.Tests;

// PB-163: what the first application of HardSlice had to find alone is written in the skills, the sheets and docs/deploying.md
// that the template ships, each under its own heading, so that an agent finds it where it looks for the case.
public sealed class ShippedGuidanceTests
{
    [Theory]
    // A test of a module that others extend checks only what it declares, under keys prefixed with test-.
    [InlineData(".claude/skills/add-module/references/tests-of-a-module-that-others-extend.md", "# Tests of a module that others extend", "under the prefix `test-`")]
    [InlineData(".claude/skills/add-module/references/tests-of-a-module-that-others-extend.md", "# Tests of a module that others extend", "never `ShouldBe([...])` on everything")]
    // A service of the contract that writes in the transaction of the caller, with its integration test.
    [InlineData(".claude/skills/add-module/references/a-service-of-the-contract-that-writes-in-the-transaction-of-the-caller.md", "# A service of the contract that writes in the transaction of the caller", "await transaction.CommitAsync(")]
    // A task that each module joins with its part, whose test never lists the parts, and a part that reads the one before.
    [InlineData(".claude/skills/add-module/references/a-task-that-each-module-joins-with-its-own-part.md", "# A task that each module joins with its own part", "never lists the parts")]
    [InlineData(".claude/skills/add-module/references/a-task-that-each-module-joins-with-its-own-part.md", "# A task that each module joins with its own part", "save after each part")]
    // ASP.NET Core Identity in a module, on a store that saves in the transaction of the command.
    [InlineData(".claude/skills/add-module/references/identity-in-a-module.md", "# Identity in a module", "AutoSaveChanges = false")]
    // An invariant over several aggregates: the count passed to the domain, the lock on a constant and the test that waits for it.
    [InlineData(".claude/skills/add-aggregate/references/an-invariant-over-several-aggregates.md", "# An invariant over several aggregates", "pg_advisory_xact_lock({ManagersLock})")]
    [InlineData(".claude/skills/add-aggregate/references/an-invariant-over-several-aggregates.md", "# An invariant over several aggregates", "app.WaitUntilAdvisoryLockAwaitedAsync(")]
    // PB-168: a test that sends several commands behind the first one waits for all of them.
    [InlineData(".claude/skills/add-aggregate/references/an-invariant-over-several-aggregates.md", "# An invariant over several aggregates", "`waiting: 2`")]
    // An index on the columns of a value object stored in the row, and its test from pg_indexes.
    [InlineData(".claude/skills/add-aggregate/references/a-value-object-stored-in-the-row-of-its-entity.md", "## An index on the columns of a value object", "FROM pg_indexes")]
    // A save before the commit keeps the events of the aggregates that it deletes.
    [InlineData(".claude/skills/add-aggregate/references/saving-before-the-commit.md", "# Saving before the commit", "the aggregates that the save deletes")]
    // The response of a command turned into an HTTP effect by its endpoint, once the command has committed.
    [InlineData(".claude/skills/add-slice/references/an-http-effect-of-a-command.md", "# An HTTP effect of a command", "TypedResults.SignIn(session.Principal")]
    // A webhook signed by its provider: raw body, signature, 200 and the deliveries already received.
    [InlineData(".claude/skills/add-slice/references/a-webhook-signed-by-its-provider.md", "# A webhook signed by its provider", "CryptographicOperations.FixedTimeEquals")]
    [InlineData(".claude/skills/add-slice/references/a-webhook-signed-by-its-provider.md", "# A webhook signed by its provider", "200 to every signed one")]
    // PB-168: the order of the cycles at start of two modules, declared in the contract of the one that goes first (HS012).
    [InlineData(".claude/skills/add-slice/references/jobs.md", "## Fill it", "(the-order-of-the-cycles-at-start-of-two-modules.md)")]
    [InlineData(".claude/skills/add-slice/references/the-order-of-the-cycles-at-start-of-two-modules.md", "# The order of the cycles at start of two modules", "AfterTheDemoDataReset(this RecurringSchedule schedule) => schedule.After<ResetDemoDataCommand>();")]
    // A creation whose duplicate answers like a creation waits for the lock with the helper of AppFactory.
    [InlineData(".claude/skills/add-slice/references/a-creation-whose-duplicate-answers-like-a-creation.md", "# A creation whose duplicate answers like a creation", "app.WaitUntilAdvisoryLockOfClassAwaitedAsync(")]
    // HS015: the FallbackPolicy lets a request without endpoint through, which answers 404.
    [InlineData("docs/rules/HS015.md", "## Responses of the middleware", "http.GetEndpoint() is null")]
    // The gate of a deployment is checked on a branch of its own, never with a red commit on main.
    [InlineData("docs/deploying.md", "## The gate of a deployment", "without a commit that fails on `main`")]
    public void The_template_ships_the_guidance_under_its_heading(string file, string heading, string guidance)
    {
        var text = File.ReadAllText(Path.Combine(TemplateRoot(), file)).ReplaceLineEndings("\n");
        var level = heading[..(heading.IndexOf(' ') + 1)];
        var start = ("\n" + text).IndexOf("\n" + heading + "\n", StringComparison.Ordinal) - 1;
        start.ShouldBeGreaterThanOrEqualTo(-1, $"{file} has no heading '{heading}'.");

        var body = text[(start + heading.Length + 2)..];
        var next = Enumerable.Range(0, body.Length)
            .Where(index => (index == 0 || body[index - 1] == '\n') && IsHeadingAtMost(body, index, level.Length - 1))
            .DefaultIfEmpty(body.Length)
            .First();

        body[..next].ShouldContain(guidance, Case.Sensitive, $"The section '{heading}' of {file} does not say it.");
    }

    // A heading of a level no deeper than <level>, at the start of a line.
    private static bool IsHeadingAtMost(string text, int index, int level)
    {
        var hashes = 0;
        while (index + hashes < text.Length && text[index + hashes] == '#')
            hashes++;
        return hashes > 0 && hashes <= level && index + hashes < text.Length && text[index + hashes] == ' ';
    }

    private static string TemplateRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "HardSlice.slnx")))
                return Path.Combine(directory.FullName, "src", "HardSlice.Templates", "content", "hardslice-api");
        }

        throw new DirectoryNotFoundException("Could not find the HardSlice repository root.");
    }
}
