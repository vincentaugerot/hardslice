#!/usr/bin/env bash
# The single verification for humans, agents, hooks and CI. Without argument, the full check, which CI and .githooks/pre-commit run.
# With --changed, the check of an agent: its task is not done until it exits 0.
# A thin launcher, like check.ps1: restores the tools pinned by .config/dotnet-tools.json, then runs 'dotnet hardslice check',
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
# Any other argument exits with code 2, before anything runs.
set -euo pipefail

if [[ $# -gt 1 || ( $# -eq 1 && "$1" != --changed && "$1" != --build && "$1" != --commit ) ]]; then
  echo "error: scripts/check.sh takes no argument, --changed for the check of what changed, --build for the incremental build alone, or --commit for the check of the pre-commit hook. Unknown arguments: '$*'." >&2
  exit 2
fi

# global.json, which pins the SDK and the test runner, and the tool manifest are resolved from the current directory.
cd "$(dirname "${BASH_SOURCE[0]}")/.."

if [[ "${1:-}" != --build ]]; then
  dotnet tool restore || exit 1
  exec dotnet hardslice check "$@"
fi

# After an edit, the output is reduced to errors: the restore of the tools is shown only when it fails.
if ! restore_output="$(dotnet tool restore 2>&1)"; then
  printf '%s\n' "$restore_output" >&2
  exit 1
fi
exec dotnet hardslice check --build
