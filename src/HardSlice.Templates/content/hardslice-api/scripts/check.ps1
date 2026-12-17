#!/usr/bin/env pwsh
# The single verification for humans, agents, hooks and CI. Without argument, the full check, which CI and .githooks/pre-commit run.
# With --changed, the check of an agent: its task is not done until it exits 0.
# A thin launcher, like check.sh: restores the tools pinned by .config/dotnet-tools.json, then runs 'dotnet hardslice check',
# which builds the solution (restoring if needed), runs unit and architecture tests, every other test project of the .slnx, then integration tests,
# which need a Docker-compatible container runtime, and fails while a TODO(hardslice): marker is left in src/ or tests/.
# Exit codes, as those of 'dotnet hardslice check': 0 the check passed, 1 a step failed, its output left as is, 2 a wrong argument.
#   --changed the check of an agent during its work and before it hands back, the one of its hook: when, in a git work tree, only
#            module folders changed since the full check last passed, every step but the integration tests of the modules that neither
#            changed nor read one that did. The full check after any other change, and nothing when a check already passed on the same files.
#            endOfTurn.level of hardslice.json says what it runs: light, no test, standard, the default, the integration tests that
#            hold in endOfTurn.maxSeconds, 60 by default, or strict, every step to its end. It names the tests left to the full check.
#   --build  the verification after an edit: the incremental build alone, errors only, then the TODO(hardslice): markers.
#            Its success does not mean the work is done: --changed decides.
#   --commit the full check, for .githooks/pre-commit: it runs nothing when nothing that it reads changed since it last passed.
# Any other argument exits with code 2, before anything runs. No param block: PowerShell would bind or refuse arguments itself.
$ErrorActionPreference = 'Stop'

if ($args.Count -gt 1 -or ($args.Count -eq 1 -and $args[0] -cnotin '--changed', '--build', '--commit')) {
    [Console]::Error.WriteLine("error: scripts/check.ps1 takes no argument, --changed for the check of what changed, --build for the incremental build alone, or --commit for the check of the pre-commit hook. Unknown arguments: '$($args -join ' ')'.")
    exit 2
}
$build = $args.Count -eq 1 -and $args[0] -ceq '--build'

# global.json, which pins the SDK and the test runner, and the tool manifest are resolved from the current directory.
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    if (-not $build) {
        & dotnet tool restore
        if ($LASTEXITCODE -ne 0) {
            exit 1
        }
        & dotnet hardslice check @args
        exit $LASTEXITCODE
    }

    # After an edit, the output is reduced to errors: the restore of the tools is shown only when it fails.
    $restoreOutput = & dotnet tool restore 2>&1
    if ($LASTEXITCODE -ne 0) {
        $restoreOutput | ForEach-Object { [Console]::Error.WriteLine("$_") }
        exit 1
    }
    & dotnet hardslice check --build
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
