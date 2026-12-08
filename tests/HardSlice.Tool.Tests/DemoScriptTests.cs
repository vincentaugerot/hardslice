using System.Diagnostics;
using System.Text.RegularExpressions;

namespace HardSlice.Tool.Tests;

// PB-057: the verifiers of demos/ fail when a step fails. Bash ignores set -e in a command that an if or a list tests, functions
// and subshells included: verify-recorded and verify-reference used to accept a candidate whose trusted check failed.
public sealed class DemoScriptTests
{
    [Fact]
    public void Run_logged_sets_the_status_of_the_first_failed_step()
    {
        var log = Path.Combine(Path.GetTempPath(), $"hardslice-demo-{Guid.NewGuid():N}.log");
        var script = $$"""
            set -euo pipefail
            source scripts/demo-common.sh
            failing() { false; echo "after the failed step"; }
            passing() { true; echo "every step passed"; }
            run_logged '{{log}}' failing
            echo "failing $verification_status $(cat '{{log}}')"
            run_logged '{{log}}' passing
            echo "passing $verification_status $(cat '{{log}}')"
            """;

        var (exitCode, output) = Bash(script);

        exitCode.ShouldBe(0, output);
        output.Split('\n', StringSplitOptions.RemoveEmptyEntries).ShouldBe(["failing 1 ", "passing 0 every step passed"]);
    }

    [Fact]
    public void No_demonstration_script_tests_a_verifier_as_a_condition()
    {
        var condition = new Regex(@"(^\s*(if|elif|while|until)\b|!|&&|\|\|)\s*\(?\s*(run_logged\s+\S+\s+)?\w*verify_candidate\b");

        Directory.GetFiles(Path.Combine(Repository.Root, "scripts"), "demo-*.sh")
            .SelectMany(script => File.ReadAllLines(script).Select((line, index) => (script, line, number: index + 1)))
            .Where(line => condition.IsMatch(line.line))
            .Select(line => $"{Path.GetFileName(line.script)}:{line.number}: {line.line.Trim()}")
            .ShouldBeEmpty();
    }

    // PB-129: a recorded run replaced Program.cs whole with the file of its day, which took back the limit of requests and the
    // forwarded headers that the template registers since, and failed their tests.
    [Fact]
    public void Merge_template_changes_keeps_the_edits_of_the_agent_and_what_the_template_added_since_its_run()
    {
        var root = Directory.CreateTempSubdirectory("hardslice-demo-").FullName;
        try
        {
            Write(root, "run/changes.base/Program.cs", "using A;\n\nAddPersistence();\n\nUseExceptionHandler();\n\nRun();\n");
            Write(root, "run/changes/Program.cs", "using A;\n\nAddPersistence();\nAddCatalogModule();\n\nUseExceptionHandler();\n\nMapCatalogModule();\n\nRun();\n");
            Write(root, "generated/Program.cs", "using A;\nusing B;\n\nAddRateLimiting();\nAddPersistence();\n\nUseExceptionHandler();\nUseRateLimiter();\n\nRun();\n");
            Write(root, "app/Program.cs", "the recorded file, laid over the generated one\n");

            var (exitCode, output) = Bash($"set -euo pipefail\nsource scripts/demo-common.sh\nmerge_template_changes '{root}/run' '{root}/generated' '{root}/app'");

            exitCode.ShouldBe(0, output);
            File.ReadAllText(Path.Combine(root, "app/Program.cs")).ShouldBe(
                "using A;\nusing B;\n\nAddRateLimiting();\nAddPersistence();\nAddCatalogModule();\n\nUseExceptionHandler();\nUseRateLimiter();\n\nMapCatalogModule();\n\nRun();\n");

            // PB-145: the template of PB-142 adds AddOutbox() after the line where two recorded runs registered their module.
            Write(root, "generated/Program.cs", "using A;\n\nAddPersistence();\nAddOutbox();\n\nUseExceptionHandler();\n\nRun();\n");
            (exitCode, output) = Bash($"set -euo pipefail\nsource scripts/demo-common.sh\nmerge_template_changes '{root}/run' '{root}/generated' '{root}/app'");

            exitCode.ShouldBe(0, output);
            File.ReadAllText(Path.Combine(root, "app/Program.cs")).ShouldBe(
                "using A;\n\nAddPersistence();\nAddCatalogModule();\nAddOutbox();\n\nUseExceptionHandler();\n\nMapCatalogModule();\n\nRun();\n");

            Write(root, "generated/Program.cs", "using A;\n\nAddPersistence(configuration);\n\nUseExceptionHandler();\n\nRun();\n");
            (exitCode, output) = Bash($"set -euo pipefail\nsource scripts/demo-common.sh\nmerge_template_changes '{root}/run' '{root}/generated' '{root}/app'");

            exitCode.ShouldNotBe(0);
            output.ShouldContain("the edits of the agent to Program.cs conflict with what the template changed since its run.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    // The template registers in Program.cs what its tests need: each recorded run that changed it keeps the file of its day to merge into.
    [Fact]
    public void Each_recorded_run_that_changed_program_cs_keeps_the_file_of_the_template_of_its_run()
    {
        var runs = Directory.GetDirectories(Path.Combine(Repository.Root, "demos", "add-feature", "runs"))
            .Where(run => File.Exists(Path.Combine(run, "changes", "src", "Shop", "Program.cs")))
            .ToList();

        runs.ShouldNotBeEmpty();
        runs.Where(run => !File.Exists(Path.Combine(run, "changes.base", "src", "Shop", "Program.cs")))
            .Select(Path.GetFileName)
            .ShouldBeEmpty();
    }

    private static void Write(string root, string path, string content)
    {
        var file = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }

    private static (int ExitCode, string Output) Bash(string script)
    {
        var start = new ProcessStartInfo("bash")
        {
            WorkingDirectory = Repository.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add(script);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("bash did not start.");
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + error.Result);
    }
}
