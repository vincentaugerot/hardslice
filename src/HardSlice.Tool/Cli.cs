namespace HardSlice.Tool;

internal static class Cli
{
    // Exit code of a command line the tool does not understand, as for an unknown rule.
    public const int UsageError = 2;

    public const string Usage = """
        Usage: dotnet hardslice <command>

        Commands:
          check           Builds the solution, then runs its unit, architecture and integration tests,
                          and fails while a TODO(hardslice): marker is left in src/ or tests/.
                          Stops at the first step that fails, its output left as is. Leaves no step out, ever.
                          Warns, without failing, when the item templates of dotnet new are not at its version.
          check --changed The check of an agent during its work and before it hands back, the one that the hook runs: when, in a
                          git work tree, only module folders changed since the full check last passed, the build, the unit
                          and architecture tests, and the integration tests of those modules, of the modules that read them
                          and of no module. Runs the full check after any other change, and nothing when a check already
                          passed on the same files. The full check runs in CI, and before the commit once
                          .githooks/pre-commit is turned on. Runs what endOfTurn.level of hardslice.json says: light
                          for the build with its rules and the markers alone, standard, the default, to leave to the
                          full check the integration tests that do not hold in endOfTurn.maxSeconds, 60 by default and
                          0 for none, or strict for every step to its end. Names the tests that did not run.
          check --build   The incremental build alone, errors only, then the TODO(hardslice): markers:
                          the verification after an edit. Its success does not mean the work is done.
          check --commit  The full check of the pre-commit hook: it runs nothing when, in a git work tree, nothing that
                          check reads changed since the full check last passed, whoever ran it.
          explain <rule>  Prints the sheet of a HardSlice rule, such as HS016.
          protected       Reads paths relative to the root of the solution on the standard input, separated by NUL
                          characters (git diff --name-only -z, recommended) or one per line, and lists those that agents
                          never edit. Exits 1 when one is protected, 0 when none is, 2 on a line that git quoted, which
                          only -z avoids: the CI of the solution runs it on the files of a pull request, which a
                          maintainer approves with the label hardslice-approved.
          upgrade         Brings the solution to the template of the version of the tool, from a git tree without changes
                          but the tool manifest: generates hardslice-api anew under its name in a temporary folder, rewrites
                          the files the template owns (protected files and rule sheets) but hardslice.json, which gains the
                          keys of the template and keeps its values, adds the files the solution lacks, and merges the
                          files of the application in three ways from the generation recorded in .hardslice/generation/:
                          updates those the application did not change, merges with git merge-file
                          those both changed, writing a conflict between git markers, and lists with their diff those
                          without a recorded generation, to merge, and the files the template may have moved with their
                          diff against the new file. Each diff has the headers of git and applies with git apply. Then
                          records the new generation there. Leaves out the sample when the solution has no
                          src/<name>/Features/Bookings/ nor src/<name>.Domain/Bookings/, unless --sample or --no-sample
                          says. Its last line gives the dotnet new install that brings the item templates of dotnet new
                          to the version of the tool. Writes protected files: an agent runs it only when its task asks
                          for it, resolves the conflicts in the files of the application alone, never edits a protected
                          file by hand, and commits the result alone, listing every protected file it changed, for a
                          maintainer to review and approve with the label hardslice-approved.
          hook <cli> <event>
                          The hooks of an agent: reads the payload of the CLI on the standard input, refuses the edit
                          of a protected file, runs check --build after the edit of a .cs file and check before the
                          agent hands back, unless, in a git work tree, nothing that check reads changed since it last
                          passed, here or run by the agent itself, and answers the way the CLI hands it to its agent. When only module folders changed
                          since, that check runs only the integration tests of those modules, of the modules that read
                          them and of no module, as check --changed does, at the same level and within the same limit.
                          hook claude PreToolUse|PostToolUse|Stop     Claude Code, .claude/settings.json: code 2,
                                                                      and code 0 at once under Copilot CLI.
                          hook codex PreToolUse|PostToolUse|Stop      Codex, .codex/hooks.json: code 2.
                          hook copilot preToolUse|postToolUse|agentStop
                                                                      Copilot CLI, .github/hooks/hardslice.json:
                                                                      JSON on the standard output, code 0.

        Options:
          --help, -h      Prints this help, or after a command the help of that command alone, such as upgrade --help.
          --version       Prints the version of the tool.

        Exit codes of check and its modes: 0 the check passed, 1 a step failed, 2 a wrong command line only.
        Exit codes of upgrade: 0 nothing left to merge (merged files listed, to review), 1 the upgrade failed (with a change in the
        git tree, nothing is written), 2 a wrong command line, 3 conflicts to resolve or files left to merge or to review, listed.
        Exit codes of explain: 0 the sheet printed, 2 a rule without a sheet or a wrong command line.
        Exit codes of hook: those of its CLI above, 1 an unknown CLI or event, or a payload that is not JSON.
        """;

    // The commands that take --help or -h alone, before any other check of their arguments.
    private static readonly string[] Commands = ["check", "explain", "protected", "upgrade", "hook"];

    // The help of a command, drawn from Usage so that one text describes each command: its paragraphs under Commands, the
    // entries whose first word is the command, then the lines of its exit codes.
    public static string HelpOf(string command)
    {
        var lines = Usage.Split(["\r\n", "\n"], StringSplitOptions.None);
        var paragraphs = new List<string>();
        var inCommand = false;
        foreach (var line in lines.SkipWhile(line => line != "Commands:").Skip(1).TakeWhile(line => line.Length > 0))
        {
            // An entry starts at the column of the commands, its other lines are indented further.
            if (line.Length > 2 && line[2] != ' ')
                inCommand = line[2..].Split(' ')[0] == command;
            if (inCommand)
                paragraphs.Add(line);
        }

        var exitCodes = new List<string>();
        var inExitCodes = false;
        foreach (var line in lines)
        {
            if (line.StartsWith("Exit codes of ", StringComparison.Ordinal) || line.Length == 0)
                inExitCodes = line.StartsWith($"Exit codes of {command} ", StringComparison.Ordinal)
                    || line.StartsWith($"Exit codes of {command}:", StringComparison.Ordinal);
            if (inExitCodes)
                exitCodes.Add(line);
        }

        // The command column of its first entry: the command and its arguments, such as explain <rule>.
        var synopsis = paragraphs[0].Trim().Split("  ")[0];
        List<string> help = [$"Usage: dotnet hardslice {synopsis}", "", .. paragraphs];
        if (exitCodes.Count > 0)
            help.AddRange(["", .. exitCodes]);
        return string.Join(Environment.NewLine, help);
    }

    // Where the end hook counts its relaunches for each failure, one file per session, and where the last check that passed is kept,
    // one file per solution, in a folder of the user: a shared folder,
    // created by the first account of the machine that ran a hook, would refuse the writes of every other account.
    public static string HookStateDirectory { get; } = UserStateDirectory(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Path.GetTempPath(), Environment.UserName);

    public static string UserStateDirectory(string localApplicationData, string temporary, string userName) =>
        string.IsNullOrEmpty(localApplicationData)
            ? Path.Combine(temporary, $"hardslice-{string.Concat(userName.Select(c => char.IsAsciiLetterOrDigit(c) ? c : '_'))}", "hooks")
            : Path.Combine(localApplicationData, "hardslice", "hooks");

    public static int Run(string[] args, string currentDirectory, ICommandRunner runner, TextWriter output, TextWriter error) =>
        Run(args, currentDirectory, runner, output, error, TextReader.Null, _ => null, HookStateDirectory);

    public static int Run(
        string[] args, string currentDirectory, ICommandRunner runner, TextWriter output, TextWriter error,
        TextReader input, Func<string, string?> environment, string hookStateDirectory)
    {
        switch (args)
        {
            // --help or -h alone after a command, which never runs it: whoever runs upgrade reads what it writes before running it.
            case [var command, "--help" or "-h"] when Commands.Contains(command):
                output.WriteLine(HelpOf(command));
                return 0;
            case ["hook", var name, var eventName] when HookCli.Find(name) is { } cli && cli.Events.Contains(eventName):
                return new AgentHook(cli, runner, output, error, environment, hookStateDirectory).Run(eventName, input, currentDirectory);
            case ["hook", ..]:
                // Never 2, which Claude Code and Codex would read as a refusal of the edit or of the end of the turn: they show another code to the user.
                var forms = string.Join(", ", HookCli.All.Select(cli => $"'hook {cli.Name} {string.Join("|", cli.Events)}'"));
                error.WriteLine($"error: hook takes a CLI and one of its events: {forms}. Unknown arguments: '{string.Join(' ', args[1..])}'.");
                return CheckCommand.Failure;
            case ["check"] or ["check", "--commit" or "--changed"]:
                return Check(args.ElementAtOrDefault(1), currentDirectory, runner, output, error, environment, hookStateDirectory);
            case ["check", "--build"]:
                return new CheckCommand(runner, output, error).Run(currentDirectory, CheckMode.Build);
            case ["check", ..]:
                // Only these modes reduce the verification; no option skips a step of the full check.
                error.WriteLine($"error: check takes no argument, --changed for the check of what changed, --build for the incremental build alone, or --commit for the check of the pre-commit hook. Unknown arguments: '{string.Join(' ', args[1..])}'.");
                return UsageError;
            case ["explain", var ruleId]:
                return Explain(ruleId, output, error);
            case ["explain", ..]:
                error.WriteLine($"error: explain takes one rule, such as HS016. Rules with a sheet: {string.Join(", ", RuleSheets.Ids)}.");
                return UsageError;
            case ["protected"]:
                return ProtectedCommand.Run(currentDirectory, input, output, error);
            case ["protected", ..]:
                error.WriteLine($"error: protected takes no argument: it reads the paths on its standard input. Unknown arguments: '{string.Join(' ', args[1..])}'.");
                return UsageError;
            case ["upgrade"]:
                return Upgrade(currentDirectory, runner, output, error, sample: null);
            case ["upgrade", "--no-sample"]:
                return Upgrade(currentDirectory, runner, output, error, sample: false);
            case ["upgrade", "--sample"]:
                return Upgrade(currentDirectory, runner, output, error, sample: true);
            case ["upgrade", ..]:
                error.WriteLine($"error: upgrade takes no argument, or --sample or --no-sample to choose the variant of the template. Unknown arguments: '{string.Join(' ', args[1..])}'.");
                return UsageError;
            case ["--help" or "-h" or "help"]:
                output.WriteLine(Usage);
                return 0;
            case ["--version"]:
                output.WriteLine(ToolVersion.Current);
                return 0;
            case []:
                error.WriteLine(Usage);
                return UsageError;
            default:
                error.WriteLine($"error: unknown command '{string.Join(' ', args)}'.");
                error.WriteLine(Usage);
                return UsageError;
        }
    }

    // PB-172: the check, whose result is kept for the end hook and the pre-commit hook. Without a mode, by hand or in CI, it always
    // runs whole: --commit, of the pre-commit hook, skips it on a state on which the full check already passed. PB-173: --changed runs
    // what the end hook would run (PassedCheck.Plan), at the same level (PB-176) and within the same limit (PB-174): only this mode leaves tests out. The record never changes the verdict nor the exit code: without git or a state
    // directory, there is none, and --changed runs the full check.
    private static int Check(
        string? mode, string currentDirectory, ICommandRunner runner, TextWriter output, TextWriter error,
        Func<string, string?> environment, string stateDirectory)
    {
        var passedCheck = new PassedCheck(new ProcessRunner(environment), stateDirectory, currentDirectory);
        var plan = mode == "--changed" ? passedCheck.Plan() : new CheckPlan(passedCheck.Read(), Scope: null, AlreadyPassed: null);
        var (snapshot, scope, alreadyPassed) = plan;
        if (mode == "--commit" && passedCheck.PassedOn(snapshot))
            alreadyPassed = PassedCheck.NothingChanged;
        if (alreadyPassed is not null)
        {
            output.WriteLine(alreadyPassed);
            return 0;
        }

        if (mode == "--changed")
        {
            output.WriteLine(passedCheck.Settings is { Level: EndOfTurnLevel.Light }
                ? ChangedRunsNoTest
                : scope is null ? ChangedRunsFullCheck : $"==> check --changed: targeted check for {CheckCommand.Modules(scope.Tested)}");
        }

        var check = new CheckCommand(runner, output, error, passedCheck.Durations);
        var exitCode = check.Run(
            currentDirectory, scope is null ? CheckMode.Full : CheckMode.Targeted, scope,
            mode == "--changed" ? limit => passedCheck.Budget(plan, limit) : null);
        passedCheck.Keep(snapshot, targeted: scope is not null, passed: exitCode == 0, check.Deferred);
        if (exitCode == 0 && (scope is not null || check.Deferred is not null))
            output.WriteLine($"==> {passedCheck.WhereTheFullCheckRuns()}");
        return exitCode;
    }

    public const string ChangedRunsFullCheck =
        "==> check --changed: full check, since a file outside the module folders changed or no full check is known to have passed";

    public const string ChangedRunsNoTest =
        $"==> check --changed: the build with its rules and the search for the {TodoMarkers.Marker} markers alone, since {EndOfTurn.LevelSetting} of hardslice.json is light";

    private static int Upgrade(string currentDirectory, ICommandRunner runner, TextWriter output, TextWriter error, bool? sample) =>
        new UpgradeCommand(runner, new DotnetNewGenerator(runner), output, error).Run(currentDirectory, sample);

    private static int Explain(string ruleId, TextWriter output, TextWriter error)
    {
        var sheet = RuleSheets.Find(ruleId);
        if (sheet is null)
        {
            error.WriteLine($"error: '{ruleId}' is not a HardSlice rule with a sheet. Rules with a sheet: {string.Join(", ", RuleSheets.Ids)}.");
            return UsageError;
        }

        output.Write(sheet);
        return 0;
    }
}
