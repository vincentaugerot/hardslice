#!/usr/bin/env bash
# Packs the three HardSlice packages at the version of a local build, <version>.dev.<n> (scripts/pack-local.sh), installs the hardslice-api template, generates a solution in a temporary directory,
# verifies it with scripts/check.sh and check.ps1, integration tests included, checks that it holds every v0.1 deliverable and the instruction file of each agent and the skills they read,
# runs the "Run the API" path of docs/getting-started.md on it (PostgreSQL container, migrations, API, a booking created then read), checks its migrations with the pinned dotnet-ef,
# checks that commands go through its own mediator and pipeline, two concurrent creations under one unique key answered with a conflict, and that queries read without tracking, proves both scripts name the missing container runtime,
# then proves a seeded violation of HS000 (test projects included), HS001, HS003, HS004 (a reaction slice included), HS005, HS006, HS007, HS008, HS009, HS010 (a delay without TimeProvider included), HS011, HS012, HS013, HS014, HS015, HS016, HS017, HS018, HS020 (an after-commit handler without test included), HS901 and HS902 fails both, naming the rule and a rule doc that exists, that the HS019 suggestion leaves both passing and reaches the compiler log,
# that a missing or invalid hardslice.json, or one of a later version, fails them explicitly, with HS900 for its contracts and its version, that the solution compiles with the All analysis mode,
# that an unknown HardSliceAnalysisMode fails them with the list of modes, and that dotnet hardslice, which the scripts launch,
# is pinned with the analyzers to that version, both restored from the local feed only, refuses another one before the build and explains every rule with the sheet of the template.
# In both variants, dotnet user-secrets set passes without init on a UserSecretsId of its own, and the integration tests read no user
# secret and start a hosted service registered in Program.cs only in the test that keeps it.
# It adds CsvHelper to Directory.Packages.props, which the application owns, and a unit test that advances a FakeTimeProvider, and the check passes;
# without the import of the protected Directory.HardSlice.props both scripts fail before the build, and a reference removed in Directory.Packages.props
# or another Directory.Packages.props in a project folder fails them after the build, naming the project that no longer receives HardSlice.Analyzers.
# It generates a second module Rooms with dotnet new hardslice-module through each of its refusals, routes and printed lines, registers it in Program.cs,
# checks that the check passes on it and that HS012 fails both scripts when it reaches into a slice of Bookings.
# It generates command slices with dotnet new hardslice-command through each of its refusals, registers them with the lines it prints, checks that the test of the host names a forgotten registration,
# that only the TODO(hardslice): test fails, that the none and DTO responses build without HardSlice diagnostic, and that a reference completion passes the check.
# Its system commands, generated with --endpoint none, have no endpoint, fail HS004 while no type of their module sends them, and pass once a hosted service does.
# A command generated with the list of its fields in --parameters, through the refusals of a list, holds a nullable field, a rule and its tests each, and passes once completed.
# Its recurring commands, generated with --every through each of its refusals, are sent by AddRecurringCommand, and their tests run three cycles on a FakeTimeProvider.
# Its scheduled commands, generated with --daily-at, --time-zone and --retry through each of their refusals, are sent every day or again after a failed cycle, a command with its endpoint too, and their tests run two days of cycles and the retries.
# It generates query slices with dotnet new hardslice-query the same way, the three results, single, many and filtered (with the validator of
# its filters, through each refusal of --parameters and the refusal of the former --parameter), named without their verb, without HardSlice
# diagnostic, HS006 included, with the 400 of a filtered query without its filters, and proves that an unknown aggregate fails the build with
# a compiler error that names it.
# It generates slices with the route and the method of --route and --method, a PUT and a DELETE in a module created with its own
# --route and a query on a route of its own, through the refusals of a route or a method they cannot map, and their tests pass on these routes.
# It generates filtered queries whose filter is a parameter of their route, through the refusal of a route parameter that names no filter:
# their tests put the filter in the route, and test the value that its binding (400) or its constraint (404) refuses, or, for a string,
# the value that its validator refuses, marked TODO(hardslice):, which passes after the reference completion. A query with two filters,
# one of the route and one of the query string, tests both.
# It generates a command, a command without parameters and a query protected by --require, on a key scheme in Shared/Http, through the
# refusals of --require: their tests of the 401 pass, and those that send the client of the policy fail with the message of AppFactory
# until it holds that client, then pass after their reference completion. The query names its policy by a constant. Then a module
# generated with --require, on a session in a cookie in Shared/Http, whose slices generated without --require send the client of its
# policy: an asynchronous entry of AuthorizedClients that opens the session makes their tests pass as they are generated.
# It generates an aggregate with dotnet new hardslice-aggregate through each of its refusals, proves it builds without HardSlice diagnostic,
# that the check fails on its TODO(hardslice): test, then on its missing migration, and passes once the printed migration is added.
# It generates two child entities of an aggregate with dotnet new hardslice-entity through each of its refusals, one held in a
# collection of the root, which creates the converter of the identifier of the root, and one that holds that identifier, which
# reuses it, proves they build without HardSlice diagnostic, that the check fails until the root holds the printed collection,
# then on their TODO(hardslice): tests, and passes once the printed migration creates both tables.
# It generates a value object with dotnet new hardslice-value-object through each of its refusals, proves it builds without HardSlice
# diagnostic, that its tests pass and the check fails on the TODO(hardslice): marker of its rule alone, and passes once completed.
# It generates domain events with dotnet new hardslice-event through each of its refusals and its HS019 warning, with a reaction in
# the module of the event and one in a second module, registers them with the lines it prints, checks that the test of the host
# names a forgotten registration, that only the TODO(hardslice): tests fail without HardSlice diagnostic, and that a reference completion passes the check.
# It generates with --after-commit the effect slice of the invitation of a member, after the refusal of --after-commit without --reaction:
# the stable names of the event and of its handler, the line AddAfterCommitHandler, the TODO(hardslice): test of the effect alone failing,
# then a reference completion, the port IEmailSender : IExternalEffect of the contract of the module replaced by a fake that receives
# the key of the message, that passes the check.
# With the sample, it runs the hooks of Claude Code with their payloads: a protected file refused, the errors of the build after the edit of a .cs file,
# the end of a turn blocked by a failing check and let through by a passing one, nothing under Copilot CLI; then the same with
# the hooks of Codex, which read the files of a patch, and of Copilot CLI, which answer in JSON.
# It proves that check --build, and the hook after an edit that runs it, restore once after an edit of a project that changes no package, then no more,
# restore a package added and build with it, and say that a project without obj/ has never been restored.
# Then, in a temporary git repository of the solution, the pre-commit hook of .githooks/, turned on as AGENTS.md says, refuses a commit
# that breaks HS010, accepts a compliant one and skips a check that already passed, the end hook does not repeat the check that
# scripts/check.sh just passed and follows the level of endOfTurn.level of hardslice.json and its limit, which --end-of-turn sets at the creation, and the job protected-files of .github/workflows/hardslice.yml fails on a change of
# scripts/check.sh until the label hardslice-approved is set. In both variants, actionlint validates that workflow.
# In both variants, it checks the modes of both scripts: any argument but --changed, --build and --commit exits with code 2, --build prints the errors of dotnet build alone
# and runs no test, and both modes fail on TODO(hardslice): markers left in the code and in a test, naming each file and line.
# Finally generates the template with --no-sample, proves the result holds no trace of the Bookings sample, passes both scripts and the getting started path,
# and that seeded violations of HS000, HS001, HS003, HS004, HS005, HS006, HS007, HS008, HS009, HS010, HS011, HS013, HS014, HS015, HS016, HS017, HS018, HS020, HS901 and HS902 still fail them, and HS019 still reaches the compiler log: without the sample, the rules keep their targets.
# There, a first module generated by dotnet new hardslice-module the same way passes the check, then receives the same command slices,
# its first aggregate generated by dotnet new hardslice-aggregate and migrated, the query slices that read it, and its events with their reactions,
# its modules under the prefix /api of routes.prefix in hardslice.json and its health checks under /api/health, which its tests read.
# Last, it generates Acme.Rooms with the sample and my-app without, proves that each takes one safe form of its name everywhere (my_app),
# records its generation under that form, passes the check, receives a module and a command slice from the item templates, and fails the
# check and the architecture test on HS016.
# Then, without the sample and with it, it generates a solution with the template of an earlier commit, packed under the same version,
# completes it as an application, and runs dotnet hardslice upgrade: refused on a git tree with a change, it then rewrites every protected
# file and rule sheet as the current template generates them, but hardslice.json, which gains its new keys and keeps its values, adds the new files, lists the moved ones and the files of the application with
# their diff, records the generation in .hardslice/generation/, and the solution passes the check once they are merged. A second upgrade
# rewrites and lists nothing. It needs the history of the repository. After them, it generates a solution with the template of this commit, which
# records its generation, and upgrades it to a changed copy of the template: merged in three ways, the parts of the application kept, then
# a conflict between the markers of git. Last, it generates a solution with the packages of 0.3.0-preview.4 from NuGet.org, with a migration
# of its own, and upgrades it to the outbox: the files of Shared and the migration AddOutbox added, the snapshot of the model left to
# resolve, then resolved as CHANGELOG.md says, and the check passes.
set -euo pipefail

# The scenario runs in named groups, in the order of --list. Without argument it runs them all, as CI and the release do.
# --only <group>[,<group>...] runs those groups alone, to verify a change in its area or to resume after a failure: the packages
# are packed and Demo generated as for the full run, a group of Blank generates Blank, and a group run without the first group
# of its solution (sample or blank) builds that solution first. Each group stays valid alone: CI runs them as parallel jobs.
# Exit codes: 0 the groups passed, 1 a probe failed, 2 a wrong argument.
list_groups() {
  cat <<'GROUPS'
sample        Demo, with the sample: both check scripts, the pinned tool, the migrations, the getting started path, the mediator, the container prerequisite, the HardSlice files, the packages of the application, the isolation of the integration tests and the folders of Shared
sample-rules  Demo: a seeded violation of each rule fails both check scripts, then hardslice.json and the analysis modes
sample-hooks  Demo: the modes of the check scripts, the hooks of Claude Code, Codex and Copilot CLI, the restore after an edit, the pre-commit hook and the generated CI
sample-items  Demo: every item template through its refusals, its registration, its TODO(hardslice): tests and its reference completion
blank         Blank, without the sample: no trace of Bookings, both check scripts, the migrations, the getting started path and the tests of the foundation
blank-rules   Blank: each rule still fails both check scripts on the first slice, aggregate and event of the empty application
blank-items   Blank: a first module, then the item templates in it
names         Acme.Rooms and my-app: one safe form of the name everywhere, a module and a command slice, HS016
upgrade       dotnet hardslice upgrade from the template of an earlier commit, then in three ways from the recorded generation, then from 0.3.0-preview.4 on NuGet.org to the outbox, without the sample and with it (needs the history)
GROUPS
}

only=""
if [[ $# -eq 1 && "$1" == --list ]]; then
  list_groups
  exit 0
elif [[ $# -eq 2 && "$1" == --only && -n "$2" ]]; then
  only="$2"
  known_groups=",$(list_groups | cut -d ' ' -f 1 | paste -sd ,),"
  for group in ${only//,/ }; do
    if [[ "$known_groups" != *",$group,"* ]]; then
      echo "error: unknown group '$group'. The groups are: $(list_groups | cut -d ' ' -f 1 | paste -sd ' ')." >&2
      exit 2
    fi
  done
elif [[ $# -ne 0 ]]; then
  echo "error: scripts/test-template.sh takes no argument, --list, or --only <group>[,<group>...]. Unknown arguments: '$*'." >&2
  exit 2
fi

# Whether the group <group> runs: every group without --only.
selected() {
  [[ -z "$only" || ",$only," == *",$1,"* ]]
}

# Whether one of the groups <group>... runs.
selected_any() {
  local group
  for group in "$@"; do
    if selected "$group"; then
      return 0
    fi
  done
  return 1
}

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
work="$(mktemp -d "${TMPDIR:-/tmp}/hardslice-template.XXXXXX")"
postgres_container=""
api_pid=""
image_container=""
image_network=""
image_tag=""

cleanup() {
  if [[ -n "$api_pid" ]]; then
    kill -TERM -- "-$api_pid" 2> /dev/null || true
    wait "$api_pid" 2> /dev/null || true
  fi
  remove_image_probe
  if [[ -n "$postgres_container" ]]; then
    docker rm --force "$postgres_container" > /dev/null 2>&1 || true
  fi
  rm -rf "$work"
}
trap cleanup EXIT

app_name="Demo"
app="$work/$app_name"

# The check scripts restore dotnet hardslice and dotnet-ef from $work/nuget-packages: their resolver cache lives in $work too.
source "$repo_root/scripts/dotnet-cli-home.sh"
isolate_dotnet_cli_home "$work"
# register_module, register_slice and complete_command, shared with scripts/verify-published.sh.
source "$repo_root/scripts/item-completion.sh"

"$repo_root/scripts/generate-app.sh" "$work"
# The version of the local pack of generate-app.sh, <version>.dev.<n> (PB-113), and the release that it precedes, whose tag the
# links of the documentation name.
hardslice_version="$(cat "$work/hardslice-version")"
hardslice_release="$(cd "$repo_root" && dotnet msbuild src/HardSlice.Templates/HardSlice.Templates.csproj -getProperty:HardSliceVersion)"
if [[ "$hardslice_version" != "$hardslice_release.dev."* ]]; then
  echo "error: generate-app.sh packed the HardSlice packages at $hardslice_version, which is not a local build of $hardslice_release." >&2
  exit 1
fi

if ! command -v pwsh > /dev/null; then
  echo "error: pwsh is required to verify scripts/check.ps1." >&2
  exit 1
fi

# The instruction file of each agent (docs/agents/support.md): .claude/CLAUDE.md and GEMINI.md import AGENTS.md by the mechanism of their CLI,
# .github/copilot-instructions.md does not, since Copilot reads AGENTS.md itself, and each names its CLI before anything else.
# No CLAUDE.md at the root: Copilot would expand its import and load AGENTS.md twice.
check_agent_instructions() {
  local root="$1" name="$2" file first import
  while IFS='|' read -r file first import; do
    if [[ ! -f "$root/$file" ]]; then
      echo "error: $name has no $file." >&2
      exit 1
    fi
    if [[ "$(grep -v -e '^#' -e '^$' "$root/$file" | head -n 1)" != "$first"* ]]; then
      echo "error: the $file of $name does not start with \"$first\"." >&2
      exit 1
    fi
    if [[ "$(grep '^@' "$root/$file" || true)" != "$import" ]]; then
      echo "error: the $file of $name does not import AGENTS.md as ${import:-nothing}, the mechanism of its CLI." >&2
      exit 1
    fi
  done <<'FILES'
.claude/CLAUDE.md|For Claude Code only.|@../AGENTS.md
GEMINI.md|For Gemini CLI only.|@./AGENTS.md
.github/copilot-instructions.md|For GitHub Copilot only.|
FILES
  if [[ -e "$root/CLAUDE.md" ]]; then
    echo "error: $name has a CLAUDE.md at its root, whose import Copilot expands: AGENTS.md would be loaded twice." >&2
    exit 1
  fi
  if ! grep -Fxq "## Agent kit" "$root/AGENTS.md"; then
    echo "error: the AGENTS.md of $name lists no agent kit." >&2
    exit 1
  fi
  # The skills (PB-043, PB-044): .claude/skills/ for Claude Code and Copilot, the copy that the pack writes in .agents/skills/ for Codex and
  # Gemini CLI, identical so that Copilot, which reads both, keeps one per name. Each names its folder and cites only paths of $name.
  local skill cited_path
  for skill in add-module add-aggregate add-slice add-domain-event extract-to-domain fix-architecture-violation; do
    if [[ ! -f "$root/.claude/skills/$skill/SKILL.md" || ! -f "$root/.agents/skills/$skill/SKILL.md" ]]; then
      echo "error: $name lacks the skill $skill in .claude/skills/ or .agents/skills/." >&2
      exit 1
    fi
    if ! cmp -s "$root/.claude/skills/$skill/SKILL.md" "$root/.agents/skills/$skill/SKILL.md"; then
      echo "error: the skill $skill of $name differs between .claude/skills/ and .agents/skills/." >&2
      exit 1
    fi
    if [[ "$(sed -n 2p "$root/.claude/skills/$skill/SKILL.md")" != "name: $skill" ]]; then
      echo "error: the skill $skill of $name is not named after its folder." >&2
      exit 1
    fi
    while read -r cited_path; do
      if [[ ! -e "$root/$cited_path" ]]; then
        echo "error: the skill $skill of $name cites $cited_path, which $name does not contain." >&2
        exit 1
      fi
    done < <(grep -o '`\(src\|tests\|docs\|scripts\)/[^`<>[:space:]]*`' "$root/.claude/skills/$skill/SKILL.md" | tr -d '`' | sort -u)
  done
  if [[ "$(find "$root/.claude/skills" "$root/.agents/skills" -type f | wc -l)" -ne 12 ]]; then
    echo "error: $name holds other files than the six skills in .claude/skills/ and .agents/skills/." >&2
    exit 1
  fi
}

# PB-056: the package keeps no executable bit, so the template makes the pre-commit hook and the check script executable itself.
check_executable_scripts() {
  local root="$1" name="$2" script
  for script in .githooks/pre-commit scripts/check.sh; do
    if [[ ! -x "$root/$script" ]]; then
      echo "error: dotnet new did not make $script of $name executable." >&2
      exit 1
    fi
  done
}

# One container for both variants, started as docs/getting-started.md documents it, except for its name and a free host port instead of 5432.
# Each variant migrates the database named by its own connection string.
start_documented_postgres() {
  [[ -z "$postgres_container" ]] || return 0
  echo "==> Starting PostgreSQL as docs/getting-started.md documents it, on a free port"
  postgres_container="$(docker run --detach --env POSTGRES_PASSWORD=postgres --publish 127.0.0.1::5432 postgres:18-alpine)"
  postgres_port="$(docker port "$postgres_container" 5432/tcp | head -n 1 | sed 's/.*://')"
  # The wait of docs/getting-started.md: TCP only, as the image's initialization server listens on its Unix socket, then restarts.
  if ! docker exec "$postgres_container" sh -c 'for i in $(seq 60); do pg_isready --quiet --host 127.0.0.1 --username postgres && exit 0; sleep 1; done; echo "PostgreSQL not ready after 60 s" >&2; exit 1'; then
    echo "error: the PostgreSQL container did not accept connections within 60 seconds." >&2
    exit 1
  fi
}

stop_api() {
  kill -TERM -- "-$api_pid" 2> /dev/null || true
  wait "$api_pid" 2> /dev/null || true
  api_pid=""
}

# Runs "Run the API" of docs/getting-started.md on a solution its check scripts have built: tool restore, migrations, dotnet run in Development,
# then, with the sample, the booking of docs/getting-started.md created, read at its Location, and refused when posted again.
# The connection string of the generated settings is kept, with the container's port; the API listens on a free port.
run_documented_path() {
  local app="$1"
  local app_name="$2"
  local with_sample="$3"
  local settings="$app/src/$app_name/appsettings.Development.json"
  local generated_connection_string
  local connection_string
  local api_log="$work/$app_name-api.log"
  local api_url=""
  local booking='{"roomId":"3f2b8c1e-0d4a-4b6e-9a7f-1c2d3e4f5a6b","start":"2026-12-01T09:00:00Z","end":"2026-12-01T10:00:00Z"}'
  local headers="$work/$app_name-booking.headers"
  local status
  local location
  local body

  start_documented_postgres

  generated_connection_string="$(sed -n 's/.*"Database": "\([^"]*\)".*/\1/p' "$settings")"
  if [[ "$generated_connection_string" != "Host=localhost;Port=5432;Database="*";Username=postgres;Password=postgres" ]]; then
    echo "error: $settings no longer matches the PostgreSQL container of docs/getting-started.md: $generated_connection_string" >&2
    exit 1
  fi
  connection_string="${generated_connection_string/Port=5432;/Port=$postgres_port;}"

  echo "==> Applying the migrations of $app_name to PostgreSQL as docs/getting-started.md documents it"
  (
    cd "$app"
    export ConnectionStrings__Database="$connection_string"
    dotnet tool restore
    dotnet ef database update --project "src/$app_name"
  )

  echo "==> Starting the API of $app_name as docs/getting-started.md documents it"
  # Job control gives the API its own process group: stopping it also stops the application dotnet run started.
  set -m
  (cd "$app" && ConnectionStrings__Database="$connection_string" exec dotnet run --project "src/$app_name" -- --environment Development --urls http://127.0.0.1:0) < /dev/null > "$api_log" 2>&1 &
  api_pid=$!
  set +m
  for _ in $(seq 180); do
    api_url="$(sed -n 's/.*Now listening on: \(http:[^[:space:]]*\).*/\1/p' "$api_log" | head -n 1)"
    [[ -z "$api_url" ]] || break
    if ! kill -0 "$api_pid" 2> /dev/null; then
      cat "$api_log" >&2
      echo "error: the API of $app_name stopped before listening." >&2
      exit 1
    fi
    sleep 1
  done
  if [[ -z "$api_url" ]]; then
    cat "$api_log" >&2
    echo "error: the API of $app_name did not listen within 180 seconds." >&2
    exit 1
  fi

  if [[ "$with_sample" == false ]]; then
    status="$(curl --silent --output /dev/null --write-out '%{http_code}' "$api_url/")"
    if [[ "$status" != 404 ]]; then
      echo "error: the API of $app_name, which has no endpoint, answered $status instead of 404." >&2
      exit 1
    fi
    stop_api
    echo "    $app_name started on its migrated database at $api_url"
    return 0
  fi

  echo "==> Confirming then reading the booking of docs/getting-started.md with $app_name"
  status="$(curl --silent --show-error --output /dev/null --dump-header "$headers" --write-out '%{http_code}' \
    -X POST "$api_url/bookings" -H "Content-Type: application/json" -d "$booking")"
  location="$(sed -n 's/^[Ll]ocation: *\([^[:space:]]*\).*/\1/p' "$headers" | tr -d '\r')"
  if [[ "$status" != 201 || ! "$location" =~ ^/bookings/[0-9a-f-]{36}$ ]]; then
    cat "$api_log" >&2
    echo "error: confirming the booking of docs/getting-started.md answered $status with Location '$location' instead of 201 and /bookings/<id>." >&2
    exit 1
  fi
  body="$(curl --silent --show-error --fail "$api_url$location")"
  if [[ "$body" != *'"id":"'"${location#/bookings/}"'"'* || "$body" != *'"roomId":"3f2b8c1e-0d4a-4b6e-9a7f-1c2d3e4f5a6b"'* || "$body" != *'"status":"Confirmed"'* ]]; then
    echo "error: reading $location did not return the confirmed booking: $body" >&2
    exit 1
  fi
  status="$(curl --silent --output /dev/null --write-out '%{http_code}' \
    -X POST "$api_url/bookings" -H "Content-Type: application/json" -d "$booking")"
  if [[ "$status" != 409 ]]; then
    echo "error: posting the booking of docs/getting-started.md again answered $status instead of 409." >&2
    exit 1
  fi
  stop_api
  echo "    $body"
}

# The container, the network and the image of probe_container_image, removed at its end or when the scenario stops.
remove_image_probe() {
  if [[ -n "$image_container" ]]; then
    docker rm --force "$image_container" > /dev/null 2>&1 || true
    image_container=""
  fi
  if [[ -n "$image_network" ]]; then
    docker network rm --force "$image_network" > /dev/null 2>&1 || true
    image_network=""
  fi
  if [[ -n "$image_tag" ]]; then
    docker image rm --force "$image_tag" "$image_tag-violation" > /dev/null 2>&1 || true
    image_tag=""
  fi
}

# PB-130: the image of a solution that run_documented_path has migrated, as its docs/deploying.md describes it. docker build . from a
# copy of the solution, which alone takes a nuget.config and the HardSlice packages of the local feed, since the image restores from
# its build context only. The runtime has the time zones and ICU, runs under a user without privileges, and listens on the port of
# PORT. The migrations of production are applied first by /app/migrate, the bundle of EF Core of the image, run as the pre-deploy
# command of a host runs it, in place of the CMD (PB-159), to a database of their own in the PostgreSQL of the scenario, which the
# containers reach on a network of the probe: GET /health answers Healthy, then, with the sample, a booking is confirmed. Last, a
# violation of HS010 fails docker build: the image builds with the analyzers, as the check.
# Without docker, it says so and builds nothing.
probe_container_image() {
  local app="$1"
  local app_name="$2"
  local with_sample="$3"
  local lower context database connection_string api_url="" status container_logs
  local build_log="$work/$app_name-image.log"
  local booking='{"roomId":"3f2b8c1e-0d4a-4b6e-9a7f-1c2d3e4f5a6b","start":"2026-12-01T09:00:00Z","end":"2026-12-01T10:00:00Z"}'

  if ! command -v docker > /dev/null || ! docker info > /dev/null 2>&1; then
    echo "==> docker is not available: the image of $app_name is not built"
    return 0
  fi
  lower="$(printf '%s' "$app_name" | tr '[:upper:]' '[:lower:]' | tr -c 'a-z0-9\n' '-')"
  context="$work/$app_name-image"
  image_tag="hardslice-probe/$lower:$hardslice_version"
  image_tag="${image_tag,,}"

  echo "==> Building the image of $app_name with its Dockerfile, the HardSlice packages from the local feed"
  for file in Dockerfile .dockerignore; do
    if [[ ! -f "$app/$file" ]]; then
      echo "error: $app_name has no $file at its root." >&2
      exit 1
    fi
  done
  mkdir -p "$context/.hardslice-feed"
  (cd "$app" && tar -c --exclude=bin --exclude=obj --exclude=TestResults .) | tar -x -C "$context"
  cp "$work/feed/HardSlice.Analyzers.$hardslice_version.nupkg" "$work/feed/HardSlice.Tool.$hardslice_version.nupkg" "$context/.hardslice-feed/"
  cat > "$context/nuget.config" <<'CONFIG'
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="hardslice-local" value=".hardslice-feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="hardslice-local">
      <package pattern="HardSlice.*" />
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
CONFIG
  if ! docker build --tag "$image_tag" "$context" > "$build_log" 2>&1; then
    cat "$build_log" >&2
    echo "error: docker build of $app_name failed." >&2
    exit 1
  fi
  if ! docker run --rm --entrypoint /bin/sh "$image_tag" -c \
    "test \"\$(id -u)\" != 0 && test -f /usr/share/zoneinfo/America/Toronto && ls /usr/lib/*-linux-gnu/libicuuc.so.* > /dev/null && test -f /app/$app_name.dll && ! grep -q InvariantGlobalization /app/$app_name.runtimeconfig.json"; then
    echo "error: the image of $app_name runs as root, lacks the time zones, ICU or $app_name.dll, or turns on InvariantGlobalization." >&2
    exit 1
  fi

  if [[ "$(docker image inspect --format '{{json .Config.Entrypoint}}' "$image_tag")" != null ]]; then
    echo "error: the image of $app_name has an ENTRYPOINT, which a host that runs /app/migrate before a deployment would keep before it." >&2
    exit 1
  fi

  database="${lower//-/_}_production"
  connection_string="Host=postgres;Port=5432;Database=$database;Username=postgres;Password=postgres"
  image_network="hardslice-probe-$lower-$$"
  docker network create "$image_network" > /dev/null
  docker network connect --alias postgres "$image_network" "$postgres_container"
  docker exec "$postgres_container" psql --quiet --username postgres --command "CREATE DATABASE $database" > /dev/null
  echo "==> Applying the migrations of production of $app_name before its deployment with /app/migrate, as its docs/deploying.md documents it"
  if ! docker run --rm --network "$image_network" --env "ConnectionStrings__Database=$connection_string" "$image_tag" /app/migrate > "$build_log" 2>&1; then
    cat "$build_log" >&2
    echo "error: /app/migrate of the image of $app_name did not migrate its database of production." >&2
    exit 1
  fi
  if ! docker run --rm --network "$image_network" --env "ConnectionStrings__Database=$connection_string" "$image_tag" /app/migrate > "$build_log" 2>&1 ||
    ! grep -Fq "No migrations were applied. The database is already up to date." "$build_log"; then
    cat "$build_log" >&2
    echo "error: /app/migrate of the image of $app_name did not pass on a database already migrated." >&2
    exit 1
  fi

  echo "==> Running the image of $app_name on the port of PORT, on its database of production"
  image_container="$(docker run --detach --network "$image_network" --env PORT=5000 --publish 127.0.0.1::5000 \
    --env "ConnectionStrings__Database=$connection_string" "$image_tag")"
  for _ in $(seq 60); do
    api_url="http://127.0.0.1:$(docker port "$image_container" 5000/tcp 2> /dev/null | head -n 1 | sed 's/.*://')"
    [[ "$(curl --silent "$api_url/health" 2> /dev/null || true)" != Healthy ]] || break
    api_url=""
    if [[ "$(docker inspect --format '{{.State.Running}}' "$image_container")" != true ]]; then
      break
    fi
    sleep 1
  done
  if [[ -z "$api_url" ]]; then
    docker logs "$image_container" >&2 || true
    echo "error: the image of $app_name did not answer Healthy on GET /health at the port of PORT within 60 seconds." >&2
    exit 1
  fi
  # PB-142: GET /health/outbox reads the outbox, which the migrations of production created, without changing GET /health.
  status="$(curl --silent --output "$work/$app_name-outbox-health.txt" --write-out '%{http_code}' "$api_url/health/outbox")"
  if [[ "$status" != 200 || "$(cat "$work/$app_name-outbox-health.txt")" != "Healthy: 0 messages failed for good, no message pending." ]]; then
    docker logs "$image_container" >&2 || true
    echo "error: the image of $app_name answered $status '$(cat "$work/$app_name-outbox-health.txt")' on GET /health/outbox instead of 200 and an outbox without message." >&2
    exit 1
  fi
  if [[ "$with_sample" == true ]]; then
    status="$(curl --silent --output /dev/null --write-out '%{http_code}' -X POST "$api_url/bookings" -H "Content-Type: application/json" -d "$booking")"
    if [[ "$status" != 201 ]]; then
      docker logs "$image_container" >&2 || true
      echo "error: the image of $app_name answered $status instead of 201 to the booking of docs/getting-started.md." >&2
      exit 1
    fi
  fi
  # PB-140: the logs of the container, in Production, hold neither the SQL of EF Core, at Warning in appsettings.json, nor the
  # libgssapi_krb5.so.2 that Npgsql could not load at a connection, but keep the logs of the application at Information. The
  # booking of the sample reads and writes the database. Without it, the probe checks the levels on the start alone.
  container_logs="$(docker logs "$image_container" 2>&1)"
  if grep -q -e 'Executed DbCommand' -e 'libgssapi_krb5' <<< "$container_logs" \
    || ! grep -q 'Microsoft.Hosting.Lifetime' <<< "$container_logs" \
    || { [[ "$with_sample" == true ]] && ! grep -q 'ConfirmBookingCommand succeeded' <<< "$container_logs"; }; then
    printf '%s\n' "$container_logs" >&2
    echo "error: the logs of the image of $app_name hold the SQL of EF Core or the absence of libgssapi_krb5.so.2, or lack the logs of the application at Information." >&2
    exit 1
  fi
  docker network disconnect --force "$image_network" "$postgres_container" > /dev/null 2>&1 || true

  echo "==> Checking that a violation of HS010 fails docker build of $app_name"
  printf 'namespace %s.Domain;\n\npublic static class ProbeClock\n{\n    public static DateTime Now() => DateTime.UtcNow;\n}\n' "$app_name" > "$context/src/$app_name.Domain/ProbeClock.cs"
  if docker build --tag "$image_tag-violation" "$context" > "$build_log" 2>&1 || ! grep -q "error HS010: 'ProbeClock.Now'" "$build_log"; then
    tail -n 40 "$build_log" >&2
    echo "error: docker build of $app_name did not fail on HS010: the image does not build with the analyzers of HardSlice." >&2
    exit 1
  fi
  remove_image_probe
  rm -rf "${context:?}"
  echo "    docker build . of $app_name: a CMD without ENTRYPOINT, migrated by /app/migrate, Healthy on the port of PORT, GET /health/outbox without message, refused on HS010"
}

# Group sample: the solution as generated, its check scripts, its tools and the getting started path.
group_sample_checks() {
# The check scripts are run from another directory: they must locate the solution themselves.
# The documented 'bash scripts/check.sh' form works without the executable bit, which a clone may lose.
echo "==> Verifying the generated solution with scripts/check.sh"
bash "$app/scripts/check.sh"

echo "==> Verifying the generated solution with scripts/check.ps1"
pwsh -NoProfile -File "$app/scripts/check.ps1"

# The check scripts have restored the tool: it must be the version of the analyzers, and print the sheets of the template as it ships them.
# Both have the version of the local pack, which the pack wrote in the template, and come from the local feed, never from nuget.org:
# the packages restored into the private package folder are the very files generate-app.sh packed.
echo "==> Checking that dotnet hardslice is pinned to the version of the analyzers and explains every rule"
(
  cd "$app"
  analyzer_version="$(sed -n 's/.*<GlobalPackageReference Include="HardSlice.Analyzers" Version="\([^"]*\)".*/\1/p' Directory.HardSlice.props)"
  tool_version="$(dotnet hardslice --version)"
  if [[ -z "$analyzer_version" || "$tool_version" != "$analyzer_version" ]]; then
    echo "error: dotnet hardslice is version '$tool_version' but $app_name references HardSlice.Analyzers '$analyzer_version'." >&2
    exit 1
  fi
  if [[ "$analyzer_version" != "$hardslice_version" ]]; then
    echo "error: $app_name pins the HardSlice packages at '$analyzer_version' instead of $hardslice_version, the version of the local pack." >&2
    exit 1
  fi
  for package in HardSlice.Analyzers HardSlice.Tool; do
    lower="$(printf '%s' "$package" | tr '[:upper:]' '[:lower:]')"
    restored="$work/nuget-packages/$lower/$hardslice_version/$lower.$hardslice_version.nupkg"
    if ! cmp --silent "$work/feed/$package.$hardslice_version.nupkg" "$restored"; then
      echo "error: $app_name did not restore $package $hardslice_version from the local feed: $restored is not the package generate-app.sh packed." >&2
      exit 1
    fi
  done
  for sheet in "$repo_root"/src/HardSlice.Templates/content/hardslice-api/docs/rules/HS*.md; do
    rule="$(basename "$sheet" .md)"
    if ! dotnet hardslice explain "$rule" | cmp --silent - "$sheet"; then
      echo "error: dotnet hardslice explain $rule does not print the sheet of the template." >&2
      exit 1
    fi
  done
  explain_status=0
  explain_output="$(dotnet hardslice explain HS999 2>&1)" || explain_status=$?
  if [[ "$explain_status" != 2 || "$explain_output" != *"Rules with a sheet: HS000, HS001, "* ]]; then
    printf '%s\n' "$explain_output" >&2
    echo "error: dotnet hardslice explain HS999 exited $explain_status instead of 2 with the list of rules." >&2
    exit 1
  fi
  echo "    dotnet hardslice $tool_version, restored from the local feed with HardSlice.Analyzers $analyzer_version, explains $(ls docs/rules | wc -l) rules"
)

echo "==> Checking the generated migrations with the pinned dotnet-ef tool"
(
  cd "$app"
  dotnet tool restore
  dotnet ef migrations has-pending-model-changes --project "src/$app_name" --no-build
)

echo "==> Checking that $app_name holds every v0.1 deliverable of the specification"
for deliverable in \
  AGENTS.md .editorconfig hardslice.json scripts/check.sh scripts/check.ps1 docs/rules/HS000.md docs/rules/HS001.md docs/rules/HS003.md docs/rules/HS004.md docs/rules/HS005.md docs/rules/HS006.md docs/rules/HS007.md docs/rules/HS008.md docs/rules/HS009.md docs/rules/HS010.md docs/rules/HS011.md docs/rules/HS012.md \
  docs/rules/HS013.md docs/rules/HS014.md docs/rules/HS015.md docs/rules/HS016.md docs/rules/HS017.md docs/rules/HS018.md docs/rules/HS019.md docs/rules/HS020.md \
  docs/rules/HS900.md docs/rules/HS901.md docs/rules/HS902.md "src/$app_name.Domain/IEntity.cs" "src/$app_name.Domain/IAggregateRoot.cs" \
  "src/$app_name.Domain/Bookings/Booking.cs" "src/$app_name.Domain/Bookings/BookingId.cs" \
  "src/$app_name.Domain/Bookings/BookingPeriod.cs" "src/$app_name.Domain/Bookings/Events/BookingConfirmed.cs" \
  "src/$app_name/Features/Bookings/ConfirmBooking/ConfirmBooking.cs" "src/$app_name/Features/Bookings/CancelBooking/CancelBooking.cs" \
  "src/$app_name/Features/Bookings/GetBooking/GetBooking.cs" "src/$app_name/Features/Bookings/BookingConfiguration.cs" \
  "src/$app_name/Features/Bookings/BookingsModule.cs" "src/$app_name/Shared/Messaging/IMediator.cs" \
  "src/$app_name/Shared/Persistence/AppDbContext.cs" "src/$app_name/Shared/Behaviors/TransactionBehavior.cs" \
  "tests/$app_name.Tests/Domain/Bookings/BookingTests.cs" "tests/$app_name.IntegrationTests/Features/Bookings/ConfirmBooking/ConfirmBookingTests.cs" \
  "tests/$app_name.ArchitectureTests/SliceTests.cs"; do
  if [[ ! -f "$app/$deliverable" ]]; then
    echo "error: $app_name has no $deliverable, a v0.1 deliverable of the specification." >&2
    exit 1
  fi
done
# The overlap invariant holds under concurrency only through the exclusion constraint of PostgreSQL.
if ! grep -rqF 'EXCLUDE USING gist ("RoomId" WITH =' "$app/src/$app_name/Shared/Persistence/Migrations"; then
  echo "error: the migrations of $app_name no longer create the constraint that keeps bookings of a room from overlapping." >&2
  exit 1
fi

echo "==> Checking the instruction file of each agent and the skills in $app_name"
check_agent_instructions "$app" "$app_name"
check_executable_scripts "$app" "$app_name"

echo "==> Validating the CI workflow of $app_name with actionlint"
"$repo_root/scripts/generated-workflow.sh" lint "$app"

run_documented_path "$app" "$app_name" true
probe_container_image "$app" "$app_name" true

# The check scripts above ran these tests: make sure the generated solution still contains them, and no mediation library.
echo "==> Checking that commands go through the generated solution's own mediator, validation and transaction, and queries read without tracking"
(
  cd "$app"
  if dotnet list "$app_name.slnx" package --include-transitive | grep -Eq '^[[:space:]]*>[[:space:]]*(MediatR|Mediator[.])'; then
    echo "error: the generated solution depends on a mediation library; its mediator is Shared/Messaging." >&2
    exit 1
  fi

  listed_tests="$(
    dotnet test --project "tests/$app_name.Tests/$app_name.Tests.csproj" --no-build --list-tests
    dotnet test --project "tests/$app_name.IntegrationTests/$app_name.IntegrationTests.csproj" --no-build --list-tests
  )"
  for test in \
    "Shared.Messaging.MediatorTests.Runs_the_behaviors_in_registration_order_around_the_handler" \
    "Shared.Messaging.MediatorTests.A_request_cannot_be_widened_to_an_unregistered_response_contract" \
    "Shared.Messaging.MediatorTests.Dispatches_each_declared_response_contract_in_either_order_across_scopes" \
    "Shared.Behaviors.BehaviorsServiceCollectionExtensionsTests.Commands_go_through_logging_then_validation_then_the_transaction" \
    "Shared.Behaviors.TransactionBehaviorTests.Rolls_back_everything_a_command_saved_when_it_throws" \
    "Shared.Behaviors.TransactionBehaviorTests.A_later_command_never_commits_a_failed_commands_additions" \
    "Shared.Behaviors.TransactionBehaviorTests.A_later_command_reloads_the_state_before_a_failed_commands_changes" \
    "Shared.Behaviors.TransactionBehaviorTests.Answers_a_conflict_to_the_second_of_two_concurrent_creations_under_the_same_key" \
    "Shared.Behaviors.TransactionBehaviorTests.Keeps_the_exception_of_a_handler_that_translates_a_unique_violation_itself" \
    "Shared.Behaviors.TransactionBehaviorTests.Answers_a_conflict_to_a_creation_that_EF_Core_saves_under_an_existing_key" \
    "Shared.Behaviors.DomainEventPublisherTests.Publishes_the_event_once_inside_the_transaction_before_anything_is_committed" \
    "Shared.Behaviors.DomainEventPublisherTests.A_failing_handler_saves_nothing_drops_the_pending_events_and_answers_with_its_exception" \
    "Shared.Behaviors.DomainEventPublisherTests.Calls_every_handler_of_the_event_in_registration_order" \
    "Shared.Behaviors.DomainEventPublisherTests.Fails_with_the_name_of_the_event_when_handlers_raise_events_beyond_the_maximum_depth" \
    "Shared.Behaviors.DomainEventPublisherTests.Fails_with_the_name_of_the_handler_when_it_sends_a_request_through_the_mediator" \
    "Shared.Messaging.MediatorTests.Refuses_a_request_sent_while_a_domain_event_handler_runs_and_names_the_handler" \
    "Features.Bookings.ConfirmBooking.ConfirmBookingTests.Rejects_a_command_without_room_with_a_validation_problem_before_its_handler" \
    "Features.Bookings.ConfirmBooking.ConfirmBookingTests.Stores_offset_dates_in_UTC_and_rejects_the_equivalent_UTC_booking" \
    "Features.Bookings.ConfirmBooking.ConfirmBookingTests.Rejects_sub_microsecond_periods_without_storing_or_blocking_the_room" \
    "Features.Bookings.ConfirmBooking.ConfirmBookingTests.Reads_and_cancels_a_period_at_its_persisted_precision" \
    "Features.Bookings.BookingConfigurationTests.Database_rejects_an_empty_period_even_when_bypassing_the_domain" \
    "Features.Bookings.BookingConfigurationTests.Upgrade_preserves_bookings_and_requires_explicit_repair_of_legacy_empty_periods" \
    "Features.Bookings.BookingConfigurationTests.Maps_the_RowVersion_of_Booking_on_xmin_as_its_concurrency_token" \
    "Features.Bookings.CancelBooking.CancelBookingTests.Rejects_an_empty_booking_id_with_a_validation_problem" \
    "Features.Bookings.GetBooking.GetBookingTests.Reads_a_confirmed_booking_at_the_location_returned_by_its_creation" \
    "Features.Bookings.GetBooking.GetBookingTests.Reads_a_booking_without_tracking_any_entity"; do
    if ! grep -Fq ".$test" <<< "$listed_tests"; then
      echo "error: the generated solution has no test $test." >&2
      exit 1
    fi
  done
)

# Isolated probe: DOCKER_HOST points to a socket that does not exist, only for these two runs.
echo "==> Checking that both check scripts fail and name the prerequisite without a container runtime"
container_prerequisite="integration tests need a Docker-compatible container runtime"
unreachable_runtime="unix://$work/no-container-runtime.sock"

if check_output="$(DOCKER_HOST="$unreachable_runtime" bash "$app/scripts/check.sh" 2>&1)"; then
  echo "error: scripts/check.sh passed without a reachable container runtime." >&2
  exit 1
fi
if ! grep -Fq "$container_prerequisite" <<< "$check_output"; then
  printf '%s\n' "$check_output" >&2
  echo "error: scripts/check.sh failed without naming the container runtime prerequisite." >&2
  exit 1
fi

if check_output="$(DOCKER_HOST="$unreachable_runtime" pwsh -NoProfile -File "$app/scripts/check.ps1" 2>&1)"; then
  echo "error: scripts/check.ps1 passed without a reachable container runtime." >&2
  exit 1
fi
if ! grep -Fq "$container_prerequisite" <<< "$check_output"; then
  printf '%s\n' "$check_output" >&2
  echo "error: scripts/check.ps1 failed without naming the container runtime prerequisite." >&2
  exit 1
fi
}


# dotnet test colors its report on a CI runner, even with its output captured: "failed <test>" there reads ESC[31mfailed ESC[m <test>.
# The probes that read the names of the tests in its report remove the escape sequences first.
strip_ansi() {
  sed $'s/\e\\[[0-9;]*[A-Za-z]//g'
}

run_check() {
  case "$1" in
    check.sh) bash "$app/scripts/check.sh" ;;
    check.ps1) pwsh -NoProfile -File "$app/scripts/check.ps1" ;;
  esac
}

# Runs the given check scripts on a seeded violation: each must fail with a diagnostic that starts with <marker>
# and announces <doc>, which must exist from the generated solution root.
expect_failure() {
  local marker="$1"
  local doc="$2"
  local description="$3"
  shift 3
  local script
  local check_output
  local diagnostic
  local skill

  if [[ ! -f "$app/$doc" ]]; then
    echo "error: $doc does not exist from the generated solution root." >&2
    exit 1
  fi
  for script in "$@"; do
    if check_output="$(run_check "$script" 2>&1)"; then
      echo "error: scripts/$script passed despite $description." >&2
      exit 1
    fi
    diagnostic="$(printf '%s\n' "$check_output" | grep -o "$marker.* Skill: [a-z-]*\. Doc: '[^']*'" | head -n 1 || true)"
    if [[ -z "$diagnostic" ]]; then
      printf '%s\n' "$check_output" >&2
      echo "error: scripts/$script failed on $description without a \"$marker\" diagnostic announcing a skill and a Doc path." >&2
      exit 1
    fi
    if [[ "$diagnostic" != *" Doc: '$doc'" ]]; then
      echo "error: scripts/$script reports \"$diagnostic\", which does not announce $doc." >&2
      exit 1
    fi
    # PB-044: the skill that the message names ships with the generated solution.
    skill="$(printf '%s\n' "$diagnostic" | sed -n "s/.* Skill: \([a-z-]*\)\. Doc: .*/\1/p")"
    if [[ ! -f "$app/.claude/skills/$skill/SKILL.md" || ! -f "$app/.agents/skills/$skill/SKILL.md" ]]; then
      echo "error: scripts/$script reports \"$diagnostic\", whose skill $skill the generated solution does not contain." >&2
      exit 1
    fi
  done
  echo "    $diagnostic"
}

# Runs the architecture tests alone: the probe slice is registered nowhere, so its tests only need to exist.
expect_architecture_tests_pass() {
  local description="$1"
  local configuration="${2:-Debug}"
  local check_output

  if ! check_output="$(
    cd "$app"
    dotnet build "$app_name.slnx" --configuration "$configuration" 2>&1 &&
      dotnet test --project "tests/$app_name.ArchitectureTests/$app_name.ArchitectureTests.csproj" --configuration "$configuration" --no-build 2>&1
  )"; then
    printf '%s\n' "$check_output" >&2
    echo "error: the architecture tests failed with $description." >&2
    exit 1
  fi
}
app_src="$app/src/$app_name"
domain_project="$app/src/$app_name.Domain/$app_name.Domain.csproj"

# Group sample-rules, first part: the rules of the architecture tests and of the tests of a slice.
group_sample_rules_1() {
echo "==> Checking inherited domain dependencies used only by an assembly attribute"
cp "$app/Directory.Build.targets" "$app/Directory.Build.original.targets"
cat > "$app/Directory.Build.targets" <<EOF
<Project>
  <Import Project="Directory.Build.original.targets" />
  <ItemGroup Condition="'\$(MSBuildProjectName)' == '$app_name.Domain'">
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
</Project>
EOF
cat > "$app/src/$app_name.Domain/Hs001AssemblyProbe.cs" <<EOF
[assembly: Microsoft.Extensions.Configuration.UserSecrets.UserSecretsId("hardslice-probe")]
EOF
expect_failure "HS001: assembly '$app_name.Domain' references 'Microsoft.Extensions.Configuration.UserSecrets'" "docs/rules/HS001.md" "an inherited dependency used by a domain assembly attribute" check.sh check.ps1
mv "$app/Directory.Build.original.targets" "$app/Directory.Build.targets"
rm "$app/src/$app_name.Domain/Hs001AssemblyProbe.cs"

echo "==> Checking that the HS016 analyzer fails both check scripts on a cross-slice reference"
cat > "$app_src/Features/Bookings/CancelBooking/Hs016Probe.cs" <<EOF
namespace $app_name.Features.Bookings.CancelBooking;

internal static class Hs016Probe
{
    internal static readonly Type Target = typeof($app_name.Features.Bookings.ConfirmBooking.ConfirmBookingHandler);
}
EOF
cat > "$app_src/Features/Bookings/ConfirmBooking/Hs016ProbeException.cs" <<EOF
namespace $app_name.Features.Bookings.ConfirmBooking;

internal sealed class Hs016ProbeException : Exception;
EOF
cat > "$app_src/Features/Bookings/CancelBooking/Hs016CatchProbe.cs" <<EOF
namespace $app_name.Features.Bookings.CancelBooking;

internal static class Hs016CatchProbe
{
    internal static void Run(Action action)
    {
        try { action(); }
        catch ($app_name.Features.Bookings.ConfirmBooking.Hs016ProbeException) { }
    }
}
EOF
expect_failure "error HS016: " "docs/rules/HS016.md" "a cross-slice reference" check.sh check.ps1

# The analyzer stops both check scripts at build time: only this probe builds without it, to reach the architecture test.
echo "==> Checking that the HS016 architecture test reports the same reference in the compiled assembly"
if check_output="$(
  cd "$app"
  dotnet build "$app_name.slnx" -p:RunAnalyzers=false 2>&1 &&
    dotnet test --project "tests/$app_name.ArchitectureTests/$app_name.ArchitectureTests.csproj" --no-build 2>&1
)"; then
  echo "error: the architecture tests passed despite a cross-slice reference in the compiled assembly." >&2
  exit 1
fi
if ! grep -Fq "HS016: 'Hs016Probe' in slice 'Bookings/CancelBooking' uses 'ConfirmBookingHandler' from slice 'Bookings/ConfirmBooking'." <<< "$check_output"; then
  printf '%s\n' "$check_output" >&2
  echo "error: the architecture tests failed without reporting the cross-slice reference as HS016." >&2
  exit 1
fi
if ! grep -Fq "HS016: 'Hs016CatchProbe' in slice 'Bookings/CancelBooking' uses 'Hs016ProbeException'" <<< "$check_output"; then
  printf '%s\n' "$check_output" >&2
  echo "error: the architecture tests missed the catch-only cross-slice reference." >&2
  exit 1
fi
rm "$app_src/Features/Bookings/CancelBooking/Hs016Probe.cs" \
  "$app_src/Features/Bookings/CancelBooking/Hs016CatchProbe.cs" \
  "$app_src/Features/Bookings/ConfirmBooking/Hs016ProbeException.cs"

# The probes of the architecture tests seed complete slices, so that HS004 lets the build reach the tests. An endpoint class
# that maps nothing completes a slice without a module to call it (HS015).
echo "==> Checking that HS016 fails both check scripts on a public handler"
mkdir -p "$app_src/Features/Bookings/Hs016Probe"
cat > "$app_src/Features/Bookings/Hs016Probe/Hs016Probe.cs" <<EOF
using $app_name.Shared.Messaging;

namespace $app_name.Features.Bookings.Hs016Probe;

public sealed record Hs016ProbeQuery : IQuery<bool>;

public sealed class Hs016ProbeHandler : IRequestHandler<Hs016ProbeQuery, bool>
{
    public Task<bool> Handle(Hs016ProbeQuery query, CancellationToken cancellationToken) => Task.FromResult(true);
}

internal static class Hs016ProbeEndpoint;
EOF
expect_failure "HS016: handler 'Hs016ProbeHandler'" "docs/rules/HS016.md" "a public handler" check.sh check.ps1
rm -r "$app_src/Features/Bookings/Hs016Probe"

echo "==> Checking protected handlers exposed through public containers"
mkdir -p "$app_src/Features/Bookings/Hs016Protected"
cat > "$app_src/Features/Bookings/Hs016Protected/Hs016Protected.cs" <<EOF
using $app_name.Shared.Messaging;

namespace $app_name.Features.Bookings.Hs016Protected;

public sealed record Hs016ProtectedQuery : IQuery<bool>;

public class Hs016ExtensionPoint
{
    protected sealed class Hs016ProtectedHandler : IRequestHandler<Hs016ProtectedQuery, bool>
    {
        public Task<bool> Handle(Hs016ProtectedQuery query, CancellationToken cancellationToken) => Task.FromResult(true);
    }
}

internal static class Hs016ProtectedEndpoint;
EOF
expect_failure "HS016: handler 'Hs016ProtectedHandler'" "docs/rules/HS016.md" "a protected handler reachable from another assembly" check.sh check.ps1
rm -r "$app_src/Features/Bookings/Hs016Protected"

echo "==> Checking that HS001 fails both check scripts when the domain depends on dependency injection"
cp "$domain_project" "$work/domain-project.backup"
cat > "$domain_project" <<EOF
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

</Project>
EOF
cat > "$app/src/$app_name.Domain/Hs001Probe.cs" <<EOF
using Microsoft.Extensions.DependencyInjection;

namespace $app_name.Domain;

public static class Hs001Probe
{
    public static bool IsEmpty(IServiceCollection services) => services.Count == 0;
}
EOF
expect_failure "HS001: 'Hs001Probe' in the domain uses 'IServiceCollection'" "docs/rules/HS001.md" "a domain type using dependency injection" check.sh check.ps1
mv "$work/domain-project.backup" "$domain_project"
rm "$app/src/$app_name.Domain/Hs001Probe.cs"

echo "==> Checking catch-only dependencies from another module and Shared"
cat > "$app_src/Features/Bookings/GetBooking/HsCatchProbeException.cs" <<EOF
namespace $app_name.Features.Bookings.GetBooking;

internal sealed class HsCatchProbeException : Exception;
EOF
mkdir -p "$app_src/Features/Rooms"
cat > "$app_src/Features/Rooms/Hs012CatchProbe.cs" <<EOF
namespace $app_name.Features.Rooms;

internal static class Hs012CatchProbe
{
    internal static void Run(Action action)
    {
        try { action(); }
        catch ($app_name.Features.Bookings.GetBooking.HsCatchProbeException) { }
    }
}
EOF
expect_failure "HS012: 'Hs012CatchProbe' in module 'Rooms' uses 'HsCatchProbeException'" "docs/rules/HS012.md" "a module catching another module's slice exception" check.sh check.ps1
rm -r "$app_src/Features/Rooms"
cat > "$app_src/Shared/Behaviors/Hs017CatchProbe.cs" <<EOF
namespace $app_name.Shared.Behaviors;

internal static class Hs017CatchProbe
{
    internal static async Task Run(Func<Task> action)
    {
        try { await action(); }
        catch ($app_name.Features.Bookings.GetBooking.HsCatchProbeException) { }
    }
}
EOF
expect_failure "HS017: 'Hs017CatchProbe' in 'Shared/Behaviors' uses 'HsCatchProbeException'" "docs/rules/HS017.md" "Shared catching a Features exception inside an async state machine" check.sh check.ps1
rm "$app_src/Shared/Behaviors/Hs017CatchProbe.cs" "$app_src/Features/Bookings/GetBooking/HsCatchProbeException.cs"

echo "==> Checking that HS017 fails both check scripts when Shared depends on Features"
cat > "$app_src/Shared/Behaviors/Hs017Probe.cs" <<EOF
using $app_name.Features.Bookings;

namespace $app_name.Shared.Behaviors;

internal static class Hs017Probe
{
    internal static IServiceCollection AddEverything(IServiceCollection services) => services.AddBookingsModule();
}
EOF
expect_failure "HS017: 'Hs017Probe' in 'Shared/Behaviors' uses 'BookingsModule'" "docs/rules/HS017.md" "Shared depending on Features" check.sh check.ps1
rm "$app_src/Shared/Behaviors/Hs017Probe.cs"

echo "==> Checking Shared dependencies on the Features root namespace"
cat > "$app_src/Features/Hs017RootFeature.cs" <<EOF
namespace $app_name.Features;

internal static class Hs017RootFeature
{
    internal static int Count => 1;
}
EOF
cat > "$app_src/Shared/Behaviors/Hs017RootProbe.cs" <<EOF
namespace $app_name.Shared.Behaviors;

internal static class Hs017RootProbe
{
    internal static int Count => $app_name.Features.Hs017RootFeature.Count;
}
EOF
expect_failure "HS017: 'Hs017RootProbe' in 'Shared/Behaviors' uses 'Hs017RootFeature' in 'Features'" "docs/rules/HS017.md" "Shared depending on the Features root" check.sh check.ps1
rm "$app_src/Features/Hs017RootFeature.cs" "$app_src/Shared/Behaviors/Hs017RootProbe.cs"

echo "==> Checking that HS013 fails both check scripts on a command with parameters but no validator"
mkdir -p "$app_src/Features/Bookings/Hs013Probe"
cat > "$app_src/Features/Bookings/Hs013Probe/Hs013Probe.cs" <<EOF
using $app_name.Shared.Messaging;

namespace $app_name.Features.Bookings.Hs013Probe;

public sealed record Hs013ProbeCommand(Guid BookingId, string Reason) : ICommand<bool>;

internal sealed class Hs013ProbeHandler : IRequestHandler<Hs013ProbeCommand, bool>
{
    public Task<bool> Handle(Hs013ProbeCommand command, CancellationToken cancellationToken) => Task.FromResult(true);
}

internal static class Hs013ProbeEndpoint;
EOF
expect_failure "HS013: command 'Hs013ProbeCommand' in slice 'Bookings/Hs013Probe' has parameters (BookingId, Reason) but no validator." "docs/rules/HS013.md" "a command with parameters but no validator" check.sh check.ps1
rm -r "$app_src/Features/Bookings/Hs013Probe"

# A specialized or constrained validator must not cover every construction of an open command.
# The slice and its handler have their tests: only HS013 sees the validator.
echo "==> Checking that HS013 preserves generic arguments and validator constraints"
# Writes the slice and its test: validator declaration, constructor body, optional command/handler constraint.
write_hs013_generic_slice() {
  mkdir -p "$app_src/Features/Bookings/Hs013Generic" "$app/tests/$app_name.Tests/Features/Bookings/Hs013Generic"
  cat > "$app/tests/$app_name.Tests/Features/Bookings/Hs013Generic/Hs013GenericHandlerTests.cs" <<EOF
namespace $app_name.Tests.Features.Bookings.Hs013Generic;

public sealed class Hs013GenericHandlerTests
{
    [Fact]
    public void Probe() => Assert.True(true);
}
EOF
  cat > "$app_src/Features/Bookings/Hs013Generic/Hs013Generic.cs" <<EOF
using FluentValidation;
using $app_name.Shared.Messaging;

namespace $app_name.Features.Bookings.Hs013Generic;

public sealed record Hs013GenericCommand<T>(T Value) : ICommand<bool> ${3:-};

internal sealed class Hs013GenericHandler<T> : IRequestHandler<Hs013GenericCommand<T>, bool> ${3:-}
{
    public Task<bool> Handle(Hs013GenericCommand<T> command, CancellationToken cancellationToken) => Task.FromResult(true);
}

$1
{
    public Hs013GenericValidator() => $2;
}

internal static class Hs013GenericEndpoint;
EOF
}
write_hs013_generic_slice "internal sealed class Hs013GenericValidator : AbstractValidator<Hs013GenericCommand<int>>" "RuleFor(command => command.Value).GreaterThan(0)"
expect_failure "HS013: command 'Hs013GenericCommand'" "docs/rules/HS013.md" "a generic command with only an int validator" check.sh check.ps1
write_hs013_generic_slice "internal sealed class Hs013GenericValidator<T> : AbstractValidator<Hs013GenericCommand<T>> where T : struct" "RuleFor(command => command.Value).NotEmpty()"
expect_failure "HS013: command 'Hs013GenericCommand'" "docs/rules/HS013.md" "a generic command with only a struct-constrained validator" check.sh check.ps1
write_hs013_generic_slice "internal sealed class Hs013GenericValidator<T> : AbstractValidator<Hs013GenericCommand<T>> where T : unmanaged" "RuleFor(command => command.Value).NotEmpty()" "where T : struct"
expect_failure "HS013: command 'Hs013GenericCommand'" "docs/rules/HS013.md" "a struct-constrained command with only an unmanaged validator" check.sh check.ps1
rm -r "$app_src/Features/Bookings/Hs013Generic" "$app/tests/$app_name.Tests/Features/Bookings/Hs013Generic"

# The slice has a test folder, so HS018 passes: only HS014 sees that it holds no test.
echo "==> Checking that HS014 fails both check scripts on a command handler without tests at the path of its slice"
mkdir -p "$app_src/Features/Bookings/ArchiveBooking" "$app/tests/$app_name.Tests/Features/Bookings/ArchiveBooking"
cat > "$app_src/Features/Bookings/ArchiveBooking/ArchiveBooking.cs" <<EOF
using FluentValidation;
using $app_name.Shared.Messaging;

namespace $app_name.Features.Bookings.ArchiveBooking;

public sealed record ArchiveBookingCommand(Guid BookingId) : ICommand<bool>;

internal sealed class ArchiveBookingValidator : AbstractValidator<ArchiveBookingCommand>
{
    public ArchiveBookingValidator() =>
        RuleFor(command => command.BookingId).NotEmpty();
}

internal sealed class ArchiveBookingHandler : IRequestHandler<ArchiveBookingCommand, bool>
{
    public Task<bool> Handle(ArchiveBookingCommand command, CancellationToken cancellationToken) => Task.FromResult(false);
}

internal static class ArchiveBookingEndpoint;
EOF
cat > "$app/tests/$app_name.Tests/Features/Bookings/ArchiveBooking/ArchiveBookingFixture.cs" <<EOF
namespace $app_name.Tests.Features.Bookings.ArchiveBooking;

internal static class ArchiveBookingFixture
{
    internal static readonly Guid BookingId = Guid.NewGuid();
}
EOF
expect_failure "HS014: command handler 'ArchiveBookingHandler' in slice 'Bookings/ArchiveBooking' has no test .* Fix: add an integration test that sends 'ArchiveBookingCommand', an invalid one included, in '[^']*', and the unit tests of its validator in" "docs/rules/HS014.md" "a command handler without tests" check.sh check.ps1

# PB-063: a command without parameters has no validator (HS013) nor invalid request, and the fix of HS014 asks for neither.
echo "==> Checking that HS014 asks a command without parameters for no validator nor invalid request"
mkdir -p "$app_src/Features/Bookings/PurgeArchivedBookings" "$app/tests/$app_name.Tests/Features/Bookings/PurgeArchivedBookings"
cat > "$app_src/Features/Bookings/PurgeArchivedBookings/PurgeArchivedBookings.cs" <<EOF
using $app_name.Shared.Messaging;

namespace $app_name.Features.Bookings.PurgeArchivedBookings;

public sealed record PurgeArchivedBookingsCommand : ICommand<int>;

internal sealed class PurgeArchivedBookingsHandler : IRequestHandler<PurgeArchivedBookingsCommand, int>
{
    public Task<int> Handle(PurgeArchivedBookingsCommand command, CancellationToken cancellationToken) => Task.FromResult(0);
}

internal static class PurgeArchivedBookingsEndpoint;
EOF
cat > "$app/tests/$app_name.Tests/Features/Bookings/PurgeArchivedBookings/PurgeArchivedBookingsFixture.cs" <<EOF
namespace $app_name.Tests.Features.Bookings.PurgeArchivedBookings;

internal static class PurgeArchivedBookingsFixture;
EOF
expect_failure "HS014: command handler 'PurgeArchivedBookingsHandler' in slice 'Bookings/PurgeArchivedBookings' has no test .* Fix: add an integration test that sends 'PurgeArchivedBookingsCommand' in '[^']*' and asserts its success, and a failure of the domain when one can happen. A command without parameters has no validator nor invalid request." "docs/rules/HS014.md" "a command handler without parameters nor tests" check.sh
rm -r "$app_src/Features/Bookings/PurgeArchivedBookings" "$app/tests/$app_name.Tests/Features/Bookings/PurgeArchivedBookings"

echo "==> Checking that HS014 and HS018 accept the tests of a slice in either test project"
mkdir -p "$app/tests/$app_name.IntegrationTests/Features/Bookings/ArchiveBooking"
# Only this test project defines the extra symbol. Neither the unit nor architecture project does.
cat > "$app/tests/$app_name.IntegrationTests/Directory.Build.props" <<'EOF'
<Project>
  <Import Project="../../Directory.Build.props" />
  <PropertyGroup>
    <DefineConstants>$(DefineConstants);HS014_PROJECT_PROBE</DefineConstants>
  </PropertyGroup>
</Project>
EOF
cat > "$app/tests/$app_name.IntegrationTests/Features/Bookings/ArchiveBooking/ArchiveBookingTests.cs" <<EOF
namespace $app_name.IntegrationTests.Features.Bookings.ArchiveBooking;

#if !NET10_0 || !HS014_PROJECT_PROBE
public sealed class ArchiveBookingTests
{
    [Fact]
    public void Probe() => Assert.True(true);
}
#endif
EOF
expect_failure "HS014: command handler 'ArchiveBookingHandler' in slice 'Bookings/ArchiveBooking' has no test" "docs/rules/HS014.md" "tests excluded by framework and project symbols" check.sh check.ps1
cat > "$app/tests/$app_name.IntegrationTests/Features/Bookings/ArchiveBooking/ArchiveBookingTests.cs" <<EOF
namespace $app_name.IntegrationTests.Features.Bookings.ArchiveBooking;

#if NET10_0 && HS014_PROJECT_PROBE && DEBUG
public sealed class ArchiveBookingTests
{
    [Fact]
    public void Probe() => Assert.True(true);
}
#endif
EOF
expect_architecture_tests_pass "a command handler tested under framework, project and Debug symbols in $app_name.IntegrationTests"
# The same source is inactive in Release: architecture tests must use the current configuration.
if check_output="$(
  cd "$app"
  dotnet build "$app_name.slnx" --configuration Release 2>&1 &&
    dotnet test --project "tests/$app_name.ArchitectureTests/$app_name.ArchitectureTests.csproj" --configuration Release --no-build 2>&1
)"; then
  echo "error: HS014 accepted Debug-only tests in Release." >&2
  exit 1
fi
if ! grep -Fq "HS014: command handler 'ArchiveBookingHandler'" <<< "$check_output"; then
  printf '%s\n' "$check_output" >&2
  echo "error: the Release probe failed without the expected HS014 diagnostic." >&2
  exit 1
fi
cat > "$app/tests/$app_name.IntegrationTests/Features/Bookings/ArchiveBooking/ArchiveBookingTests.cs" <<EOF
namespace $app_name.IntegrationTests.Features.Bookings.ArchiveBooking;

#if NET10_0 && HS014_PROJECT_PROBE && !DEBUG
public sealed class ArchiveBookingTests
{
    [Fact]
    public void Probe() => Assert.True(true);
}
#endif
EOF
expect_architecture_tests_pass "a command handler with Release-only tests in $app_name.IntegrationTests" Release
rm "$app/tests/$app_name.IntegrationTests/Directory.Build.props"

echo "==> Checking that HS014 accepts attribute aliases and rejects integration tests excluded by Compile Remove"
cat > "$app/tests/$app_name.IntegrationTests/Features/Bookings/ArchiveBooking/ArchiveBookingTests.cs" <<EOF
using Test = global::Xunit.FactAttribute;

namespace $app_name.IntegrationTests.Features.Bookings.ArchiveBooking;

public sealed class ArchiveBookingTests
{
    [Test]
    public void Probe() => Assert.True(true);
}
EOF
expect_architecture_tests_pass "a command handler tested with an attribute alias in $app_name.IntegrationTests"
cat > "$app/tests/$app_name.IntegrationTests/Directory.Build.targets" <<'EOF'
<Project>
  <Import Project="../../Directory.Build.targets" />
  <ItemGroup>
    <Compile Remove="Features/Bookings/ArchiveBooking/**/*.cs" />
  </ItemGroup>
</Project>
EOF
expect_failure "HS014: command handler 'ArchiveBookingHandler' in slice 'Bookings/ArchiveBooking' has no test" "docs/rules/HS014.md" "integration tests excluded by Compile Remove" check.sh check.ps1
rm "$app/tests/$app_name.IntegrationTests/Directory.Build.targets"
rm -r "$app/tests/$app_name.IntegrationTests/Features/Bookings/ArchiveBooking" "$app/tests/$app_name.Tests/Features/Bookings/ArchiveBooking"
mkdir -p "$app/tests/$app_name.Tests/Features/Bookings/ArchiveBooking"
cat > "$app/tests/$app_name.Tests/ProbeAliases.cs" <<'EOF'
global using SliceTestAttribute = Xunit.FactAttribute;
EOF
cat > "$app/tests/$app_name.Tests/Features/Bookings/ArchiveBooking/ArchiveBookingValidatorTests.cs" <<EOF
namespace $app_name.Tests.Features.Bookings.ArchiveBooking;

public sealed class ArchiveBookingValidatorTests
{
    [SliceTest]
    public void Probe() => Assert.True(true);
}
EOF
expect_architecture_tests_pass "a command handler tested with a global attribute alias in $app_name.Tests only"
echo "==> Checking that HS014 rejects unit tests excluded by Compile Remove"
cat > "$app/tests/$app_name.Tests/Directory.Build.targets" <<'EOF'
<Project>
  <Import Project="../../Directory.Build.targets" />
  <ItemGroup>
    <Compile Remove="Features/Bookings/ArchiveBooking/**/*.cs" />
  </ItemGroup>
</Project>
EOF
expect_failure "HS014: command handler 'ArchiveBookingHandler' in slice 'Bookings/ArchiveBooking' has no test" "docs/rules/HS014.md" "unit tests excluded by Compile Remove" check.sh check.ps1
rm "$app/tests/$app_name.Tests/Directory.Build.targets" "$app/tests/$app_name.Tests/ProbeAliases.cs"
cat > "$app/tests/$app_name.Tests/Directory.Build.props" <<'EOF'
<Project>
  <Import Project="../../Directory.Build.props" />
  <ItemGroup>
    <Using Include="Xunit.FactAttribute" Alias="SliceTest" />
  </ItemGroup>
</Project>
EOF
expect_architecture_tests_pass "a command handler tested with an MSBuild-generated global alias"
rm "$app/tests/$app_name.Tests/Directory.Build.props"
rm -r "$app_src/Features/Bookings/ArchiveBooking" "$app/tests/$app_name.Tests/Features/Bookings/ArchiveBooking"

echo "==> Checking that HS013 accepts a generic validator covering all command arguments"
write_hs013_generic_slice "internal sealed class Hs013GenericValidator<T> : AbstractValidator<Hs013GenericCommand<T>>" "RuleFor(command => command.Value).NotEmpty()"
expect_architecture_tests_pass "an unconstrained generic command with an unconstrained validator"
write_hs013_generic_slice "internal sealed class Hs013GenericValidator<T> : AbstractValidator<Hs013GenericCommand<T>> where T : unmanaged" "RuleFor(command => command.Value).NotEmpty()" "where T : unmanaged"
expect_architecture_tests_pass "an unmanaged command with an unmanaged validator"
rm -r "$app_src/Features/Bookings/Hs013Generic" "$app/tests/$app_name.Tests/Features/Bookings/Hs013Generic"

echo "==> Checking that HS018 fails both check scripts on a slice without tests"
mkdir -p "$app_src/Features/Bookings/ExportBookings"
cat > "$app_src/Features/Bookings/ExportBookings/ExportBookings.cs" <<EOF
using $app_name.Shared.Messaging;

namespace $app_name.Features.Bookings.ExportBookings;

public sealed record ExportBookingsQuery : IQuery<string>;

internal sealed class ExportBookingsHandler : IRequestHandler<ExportBookingsQuery, string>
{
    public Task<string> Handle(ExportBookingsQuery query, CancellationToken cancellationToken) => Task.FromResult("text/csv");
}

internal static class ExportBookingsEndpoint;
EOF
expect_failure "HS018: slice 'Bookings/ExportBookings' has no tests" "docs/rules/HS018.md" "a slice without tests" check.sh check.ps1
rm -r "$app_src/Features/Bookings/ExportBookings"

echo "==> Checking that HS018 fails both check scripts on a test folder without its slice"
mkdir -p "$app/tests/$app_name.Tests/Features/Bookings/ConfirmBookng"
cat > "$app/tests/$app_name.Tests/Features/Bookings/ConfirmBookng/ConfirmBookngTests.cs" <<EOF
namespace $app_name.Tests.Features.Bookings.ConfirmBookng;

public sealed class ConfirmBookngTests
{
    [Fact]
    public void Probe() => Assert.True(true);
}
EOF
expect_failure "HS018: test folder 'tests/$app_name.Tests/Features/Bookings/ConfirmBookng/' has no slice" "docs/rules/HS018.md" "a test folder without its slice" check.sh check.ps1
rm -r "$app/tests/$app_name.Tests/Features/Bookings/ConfirmBookng"
}

# Seeds a domain type of module <module> without contract, mapped by its module: the analyzer of the web project reports HS902.
probe_unclassified_entity() {
  local module="$1"
  mkdir -p "$app/src/$app_name.Domain/$module" "$app_src/Features/$module"
  cat > "$app/src/$app_name.Domain/$module/Room.cs" <<EOF
namespace $app_name.Domain.$module;

public sealed class Room
{
    public Guid Id { get; private set; }
}
EOF
  cat > "$app_src/Features/$module/RoomConfiguration.cs" <<EOF
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using $app_name.Domain.$module;

namespace $app_name.Features.$module;

internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder) => builder.HasKey(room => room.Id);
}
EOF
  # PB-075: the fix also offers to remove the mapping of a type that became a value object.
  expect_failure "HS902: 'Room' is mapped as an EF Core entity by 'RoomConfiguration' but implements neither 'IEntity' nor 'IAggregateRoot'\. .* or, if 'Room' is a value object, remove 'RoomConfiguration' or map it with ComplexProperty in its entity\." "docs/rules/HS902.md" "a domain type of $app_name mapped without contract" check.sh check.ps1
  rm "$app/src/$app_name.Domain/$module/Room.cs" "$app_src/Features/$module/RoomConfiguration.cs"
}

# Seeds a domain type of module <module> that is both an entity and a domain event: the analyzer of the domain reports HS901.
probe_ambiguous_type() {
  local module="$1"
  mkdir -p "$app/src/$app_name.Domain/$module"
  cat > "$app/src/$app_name.Domain/$module/RoomSnapshot.cs" <<EOF
namespace $app_name.Domain.$module;

public sealed class RoomSnapshot : IAggregateRoot, IDomainEvent
{
    public IReadOnlyList<IDomainEvent> DequeueDomainEvents() => [];
}
EOF
  expect_failure "HS901: 'RoomSnapshot' is both an entity and a domain event: it implements 'IAggregateRoot' and 'IDomainEvent'." "docs/rules/HS901.md" "a domain type of $app_name that is both an entity and an event" check.sh check.ps1
  rm "$app/src/$app_name.Domain/$module/RoomSnapshot.cs"
}

# Seeds a slice of module <module> whose endpoint receives AppDbContext: the analyzer of the web project reports HS003.
probe_endpoint_database_access() {
  local module="$1"
  mkdir -p "$app_src/Features/$module/ListProbes"
  cat > "$app_src/Features/$module/ListProbes/ListProbes.cs" <<EOF
using $app_name.Shared.Persistence;

namespace $app_name.Features.$module.ListProbes;

internal static class ListProbesEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/", (AppDbContext db) => db.Database.ProviderName);
}
EOF
  expect_failure "HS003: endpoint 'GET /' in slice '$module/ListProbes' uses 'AppDbContext' (parameter 'db')." "docs/rules/HS003.md" "an endpoint of $app_name that receives AppDbContext" check.sh check.ps1
  rm -r "$app_src/Features/$module/ListProbes"
}

# Seeds a slice of module <module> whose endpoint, on a group and with TypedResults, is mapped by a method that the module
# never calls: the analyzer of the web project reports HS015 at the end of its compilation.
probe_unmapped_endpoint() {
  local module="$1"
  mkdir -p "$app_src/Features/$module/ArchiveProbes"
  cat > "$app_src/Features/$module/ArchiveProbes/ArchiveProbes.cs" <<EOF
namespace $app_name.Features.$module.ArchiveProbes;

internal static class ArchiveProbesEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/archive", () => TypedResults.NoContent());
}
EOF
  expect_failure "HS015: endpoint 'POST /archive' in slice '$module/ArchiveProbes' is mapped by 'ArchiveProbesEndpoint.Map', which '${module}Module' never calls." "docs/rules/HS015.md" "an endpoint of $app_name that ${module}Module never maps" check.sh check.ps1
  rm -r "$app_src/Features/$module/ArchiveProbes"
}

# Seeds a slice of module <module> whose command is not named after it: the analyzer of the web project reports HS004.
probe_slice_structure() {
  local module="$1"
  mkdir -p "$app_src/Features/$module/PurgeProbes"
  cat > "$app_src/Features/$module/PurgeProbes/PurgeProbes.cs" <<EOF
using $app_name.Shared.Messaging;

namespace $app_name.Features.$module.PurgeProbes;

public sealed record PurgeCommand : ICommand<int>;

internal sealed class PurgeProbesHandler : IRequestHandler<PurgeCommand, int>
{
    public Task<int> Handle(PurgeCommand command, CancellationToken cancellationToken) => Task.FromResult(0);
}

internal static class PurgeProbesEndpoint;
EOF
  expect_failure "HS004: slice '$module/PurgeProbes' declares 'PurgeCommand'." "docs/rules/HS004.md" "a slice of $app_name whose command is not named after it" check.sh check.ps1
  rm -r "$app_src/Features/$module/PurgeProbes"
}

# Seeds a domain event of module <module> and a reaction slice that handles it, with its test: HS004, HS014 and HS018 accept it.
# Then a misnamed handler fails HS004, a public one HS016, a test folder without test HS014 and no test folder HS018.
write_reaction_handler() {
  local module="$1"
  local visibility="$2"
  local name="$3"
  cat > "$app_src/Features/$module/NotifyOnReactionProbed/NotifyOnReactionProbed.cs" <<EOF
using $app_name.Domain.$module.Events;
using $app_name.Shared.Messaging;

namespace $app_name.Features.$module.NotifyOnReactionProbed;

$visibility sealed class $name : IDomainEventHandler<ReactionProbed>
{
    public Task Handle(ReactionProbed domainEvent, CancellationToken cancellationToken) => Task.CompletedTask;
}
EOF
}

probe_reaction_slice() {
  local module="$1"
  local events="$app/src/$app_name.Domain/$module/Events"
  local tests="$app/tests/$app_name.IntegrationTests/Features/$module/NotifyOnReactionProbed"
  local events_existed=false
  [[ -d "$events" ]] && events_existed=true
  mkdir -p "$events" "$app_src/Features/$module/NotifyOnReactionProbed" "$tests"
  cat > "$events/ReactionProbed.cs" <<EOF
namespace $app_name.Domain.$module.Events;

public sealed record ReactionProbed(Guid Id) : IDomainEvent;
EOF
  write_reaction_handler "$module" internal NotifyOnReactionProbedHandler
  cat > "$tests/NotifyOnReactionProbedTests.cs" <<EOF
namespace $app_name.IntegrationTests.Features.$module.NotifyOnReactionProbed;

public sealed class NotifyOnReactionProbedTests
{
    [Fact]
    public void Probe() => Assert.True(true);
}
EOF
  expect_architecture_tests_pass "a reaction slice of $module with its handler and its test"

  write_reaction_handler "$module" internal NotifyHandler
  expect_failure "HS004: slice '$module/NotifyOnReactionProbed' declares 'NotifyHandler'." "docs/rules/HS004.md" "a domain event handler of $app_name not named after its reaction slice" check.sh check.ps1
  write_reaction_handler "$module" public NotifyOnReactionProbedHandler
  expect_failure "HS016: domain event handler 'NotifyOnReactionProbedHandler'" "docs/rules/HS016.md" "a public domain event handler of $app_name" check.sh check.ps1
  write_reaction_handler "$module" internal NotifyOnReactionProbedHandler

  # The folder keeps a file, so HS018 passes: only HS014 sees that it holds no test.
  cat > "$tests/NotifyOnReactionProbedTests.cs" <<EOF
namespace $app_name.IntegrationTests.Features.$module.NotifyOnReactionProbed;

internal static class NotifyOnReactionProbedFixture
{
    internal static readonly Guid Id = Guid.NewGuid();
}
EOF
  expect_failure "HS014: domain event handler 'NotifyOnReactionProbedHandler' in slice '$module/NotifyOnReactionProbed' has no test" "docs/rules/HS014.md" "a domain event handler of $app_name without tests" check.sh check.ps1
  rm -r "$tests"
  expect_failure "HS018: slice '$module/NotifyOnReactionProbed' has no tests" "docs/rules/HS018.md" "a reaction slice of $app_name without tests" check.sh check.ps1

  rm -r "$app_src/Features/$module/NotifyOnReactionProbed"
  rm "$events/ReactionProbed.cs"
  if [[ "$events_existed" == false ]]; then
    rmdir "$events"
  fi
}

# PB-143: seeds the port IProbeMailer : IExternalEffect in the contract of module <module>, and the event EffectProbed. A reaction
# slice whose domain event handler receives the port fails both check scripts with HS020. An effect slice whose after-commit
# handler receives it passes the architecture tests with its test, and fails with HS014 without one. A type that externalEffects of
# hardslice.json declares is a port too (PB-162), and an entry that names no type fails with HS900.
probe_external_effect() {
  local module="$1"
  local events="$app/src/$app_name.Domain/$module/Events"
  local reaction="$app_src/Features/$module/MailOnEffectProbed"
  local effect="$app_src/Features/$module/SendOnEffectProbed"
  local tests="$app/tests/$app_name.IntegrationTests/Features/$module"
  local events_existed=false
  [[ -d "$events" ]] && events_existed=true
  mkdir -p "$events" "$reaction" "$effect" "$tests/MailOnEffectProbed" "$tests/SendOnEffectProbed"
  cat > "$events/EffectProbed.cs" <<EOF
namespace $app_name.Domain.$module.Events;

public sealed record EffectProbed(Guid Id) : IDomainEvent;
EOF
  cat > "$app_src/Features/$module/IProbeMailer.cs" <<EOF
using $app_name.Shared.Messaging;

namespace $app_name.Features.$module;

public interface IProbeMailer : IExternalEffect
{
    Task Send(Guid id, Guid idempotencyKey, CancellationToken cancellationToken);
}
EOF
  cat > "$reaction/MailOnEffectProbed.cs" <<EOF
using $app_name.Domain.$module.Events;
using $app_name.Shared.Messaging;

namespace $app_name.Features.$module.MailOnEffectProbed;

internal sealed class MailOnEffectProbedHandler(IProbeMailer mailer) : IDomainEventHandler<EffectProbed>
{
    public Task Handle(EffectProbed domainEvent, CancellationToken cancellationToken) => mailer.Send(domainEvent.Id, Guid.NewGuid(), cancellationToken);
}
EOF
  cat > "$tests/MailOnEffectProbed/MailOnEffectProbedTests.cs" <<EOF
namespace $app_name.IntegrationTests.Features.$module.MailOnEffectProbed;

public sealed class MailOnEffectProbedTests
{
    [Fact]
    public void Probe() => Assert.True(true);
}
EOF
  expect_failure "HS020: domain event handler 'MailOnEffectProbedHandler' of 'EffectProbed' receives 'IProbeMailer', the port of an external effect, in its constructor." "docs/rules/HS020.md" "a domain event handler of $app_name that receives the port of an external effect" check.sh check.ps1

  # PB-162, Brenier 23: a type of a package that knows no IExternalEffect, which externalEffects of hardslice.json declares, here
  # HttpClient of the framework, is a port for HS020. An entry that names no type of its assembly fails the build with HS900.
  cp "$app/hardslice.json" "$work/hardslice-effects.backup"
  jq '.externalEffects = ["System.Net.Http.HttpClient, System.Net.Http"]' "$work/hardslice-effects.backup" > "$app/hardslice.json"
  cat > "$reaction/MailOnEffectProbed.cs" <<EOF
using $app_name.Domain.$module.Events;
using $app_name.Shared.Messaging;

namespace $app_name.Features.$module.MailOnEffectProbed;

internal sealed class MailOnEffectProbedHandler(HttpClient client) : IDomainEventHandler<EffectProbed>
{
    public Task Handle(EffectProbed domainEvent, CancellationToken cancellationToken) => client.PostAsync("/mails", content: null, cancellationToken);
}
EOF
  expect_failure "HS020: domain event handler 'MailOnEffectProbedHandler' of 'EffectProbed' receives 'HttpClient', the port of an external effect, in its constructor." "docs/rules/HS020.md" "a domain event handler of $app_name that receives a type that externalEffects of hardslice.json declares" check.sh
  jq '.externalEffects = ["System.Net.Http.NoSuchClient, System.Net.Http"]' "$work/hardslice-effects.backup" > "$app/hardslice.json"
  expect_failure "HS900: 'externalEffects\\[0\\]' of hardslice.json, 'System.Net.Http.NoSuchClient', is not declared by assembly 'System.Net.Http'" "docs/rules/HS900.md" "an entry of externalEffects of $app_name that names no type of its assembly" check.sh
  mv "$work/hardslice-effects.backup" "$app/hardslice.json"
  rm -r "$reaction" "$tests/MailOnEffectProbed"

  cat > "$effect/SendOnEffectProbed.cs" <<EOF
using $app_name.Domain.$module.Events;
using $app_name.Shared.Messaging;

namespace $app_name.Features.$module.SendOnEffectProbed;

internal sealed class SendOnEffectProbedHandler(IProbeMailer mailer) : IAfterCommitHandler<EffectProbed>
{
    public Task Handle(EffectProbed domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken) =>
        mailer.Send(domainEvent.Id, delivery.Key, cancellationToken);
}
EOF
  cat > "$tests/SendOnEffectProbed/SendOnEffectProbedTests.cs" <<EOF
namespace $app_name.IntegrationTests.Features.$module.SendOnEffectProbed;

public sealed class SendOnEffectProbedTests
{
    [Fact]
    public void Probe() => Assert.True(true);
}
EOF
  expect_architecture_tests_pass "an effect slice of $module whose after-commit handler receives the port of an external effect, with its test"

  # The folder keeps a file, so HS018 passes: only HS014 sees that it holds no test.
  cat > "$tests/SendOnEffectProbed/SendOnEffectProbedTests.cs" <<EOF
namespace $app_name.IntegrationTests.Features.$module.SendOnEffectProbed;

internal static class SendOnEffectProbedFixture
{
    internal static readonly Guid Id = Guid.NewGuid();
}
EOF
  expect_failure "HS014: after-commit handler 'SendOnEffectProbedHandler' in slice '$module/SendOnEffectProbed' has no test" "docs/rules/HS014.md" "an after-commit handler of $app_name without tests" check.sh check.ps1

  rm -r "$effect" "$tests/SendOnEffectProbed" "$app_src/Features/$module/IProbeMailer.cs" "$events/EffectProbed.cs"
  if [[ "$events_existed" == false ]]; then
    rmdir "$events"
  fi
}

# Seeds an aggregate of module <module> and a complete slice whose command handler returns a DTO holding a list of it: the
# analyzer of the web project reports HS005, reading the aggregate from the domain it references.
probe_command_response() {
  local module="$1"
  mkdir -p "$app/src/$app_name.Domain/$module" "$app_src/Features/$module/HoldProbes"
  cat > "$app/src/$app_name.Domain/$module/RoomHold.cs" <<EOF
namespace $app_name.Domain.$module;

public sealed class RoomHold : IAggregateRoot
{
    public Guid Id { get; } = Guid.NewGuid();

    public IReadOnlyList<IDomainEvent> DequeueDomainEvents() => [];
}
EOF
  cat > "$app_src/Features/$module/HoldProbes/HoldProbes.cs" <<EOF
using $app_name.Domain.$module;
using $app_name.Shared.Messaging;

namespace $app_name.Features.$module.HoldProbes;

public sealed record HoldProbesCommand : ICommand<HoldProbesDto>;

public sealed record HoldProbesDto(IReadOnlyList<RoomHold> Holds);

internal sealed class HoldProbesHandler : IRequestHandler<HoldProbesCommand, HoldProbesDto>
{
    public Task<HoldProbesDto> Handle(HoldProbesCommand command, CancellationToken cancellationToken) => Task.FromResult(new HoldProbesDto([]));
}

internal static class HoldProbesEndpoint;
EOF
  expect_failure "HS005: handler 'HoldProbesHandler' of command 'HoldProbesCommand' returns 'HoldProbesDto', whose property 'Holds' holds the entity 'RoomHold'." "docs/rules/HS005.md" "a command handler of $app_name that returns its aggregate in a DTO" check.sh check.ps1
  rm -r "$app_src/Features/$module/HoldProbes"
  rm "$app/src/$app_name.Domain/$module/RoomHold.cs"
}

# Seeds an aggregate of module <module> and a complete slice whose query handler loads it without AsNoTracking: the
# analyzer of the web project reports HS006, reading the aggregate from the domain it references and the context of Shared.
# Then a slice whose hosted service writes and whose condition reads the aggregate with tracking: HS006 reports both.
probe_query_tracking() {
  local module="$1"
  mkdir -p "$app/src/$app_name.Domain/$module" "$app_src/Features/$module/VisitProbes"
  cat > "$app/src/$app_name.Domain/$module/RoomVisit.cs" <<EOF
namespace $app_name.Domain.$module;

public sealed class RoomVisit : IAggregateRoot
{
    public Guid Id { get; } = Guid.NewGuid();

    public IReadOnlyList<IDomainEvent> DequeueDomainEvents() => [];
}
EOF
  cat > "$app_src/Features/$module/VisitProbes/VisitProbes.cs" <<EOF
using Microsoft.EntityFrameworkCore;
using $app_name.Domain.$module;
using $app_name.Shared.Messaging;
using $app_name.Shared.Persistence;

namespace $app_name.Features.$module.VisitProbes;

public sealed record VisitProbesQuery : IQuery<IReadOnlyList<Guid>>;

internal sealed class VisitProbesHandler(AppDbContext db) : IRequestHandler<VisitProbesQuery, IReadOnlyList<Guid>>
{
    public async Task<IReadOnlyList<Guid>> Handle(VisitProbesQuery query, CancellationToken cancellationToken) =>
        (await db.Set<RoomVisit>().ToListAsync(cancellationToken)).Select(visit => visit.Id).ToList();
}

internal static class VisitProbesEndpoint;
EOF
  expect_failure "HS006: query handler 'VisitProbesHandler' reads 'RoomVisit' from 'Set<RoomVisit>()' without a local guarantee that it is not tracked." "docs/rules/HS006.md" "a query handler of $app_name that loads its aggregate without AsNoTracking" check.sh check.ps1
  rm -r "$app_src/Features/$module/VisitProbes"

  # PB-084: a hosted service of a slice that writes, and a condition of a recurring command that reads with tracking, also
  # fail HS006, while the read with AsNoTracking() of the same service passes.
  mkdir -p "$app_src/Features/$module/PurgeVisits"
  cat > "$app_src/Features/$module/PurgeVisits/PurgeVisits.cs" <<EOF
using Microsoft.EntityFrameworkCore;
using $app_name.Domain.$module;
using $app_name.Shared.Messaging;
using $app_name.Shared.Persistence;

namespace $app_name.Features.$module.PurgeVisits;

public sealed record PurgeVisitsCommand : ISystemCommand<int>;

internal sealed class PurgeVisitsHandler : IRequestHandler<PurgeVisitsCommand, int>
{
    public Task<int> Handle(PurgeVisitsCommand command, CancellationToken cancellationToken) => Task.FromResult(0);
}

internal sealed class VisitPurger(IServiceScopeFactory scopes) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (await db.Set<RoomVisit>().AsNoTracking().AnyAsync(stoppingToken))
            await db.SaveChangesAsync(stoppingToken);
        await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new PurgeVisitsCommand(), stoppingToken);
    }
}

internal sealed class PurgeVisitsCondition(AppDbContext db) : IRecurringCommandCondition<PurgeVisitsCommand>
{
    public async Task<string?> CheckAsync(RecurringCycle cycle, CancellationToken cancellationToken) =>
        (await db.Set<RoomVisit>().ToListAsync(cancellationToken)).Count > 0 ? null : "no visit to purge";
}
EOF
  expect_failure "HS006: hosted service 'VisitPurger' of slice '$module/PurgeVisits' writes through 'SaveChangesAsync'. The hosted services of a slice read without tracking and never write." "docs/rules/HS006.md" "a hosted service of a slice of $app_name that writes outside its command" check.sh check.ps1
  expect_failure "HS006: condition 'PurgeVisitsCondition' of slice '$module/PurgeVisits' reads 'RoomVisit' from 'Set<RoomVisit>()' without a local guarantee that it is not tracked." "docs/rules/HS006.md" "a condition of a recurring command of $app_name that reads its aggregate without AsNoTracking" check.sh check.ps1
  rm -r "$app_src/Features/$module/PurgeVisits"
  rm "$app/src/$app_name.Domain/$module/RoomVisit.cs"
}

# Seeds an aggregate of module <module> whose status any code can set: the analyzer of the domain reports HS007 in its own compilation.
probe_entity_state() {
  local module="$1"
  mkdir -p "$app/src/$app_name.Domain/$module"
  cat > "$app/src/$app_name.Domain/$module/RoomInspection.cs" <<EOF
namespace $app_name.Domain.$module;

public sealed class RoomInspection : IAggregateRoot
{
    public Guid Id { get; } = Guid.NewGuid();

    public bool Passed { get; set; }

    public void Pass() => Passed = true;

    public IReadOnlyList<IDomainEvent> DequeueDomainEvents() => [];
}
EOF
  expect_failure "HS007: entity 'RoomInspection' exposes 'Passed' with a public setter." "docs/rules/HS007.md" "an aggregate of $app_name whose state has a public setter" check.sh check.ps1
  rm "$app/src/$app_name.Domain/$module/RoomInspection.cs"
}

# Seeds an aggregate of module <module> whose child entity holds another aggregate instead of its identifier: the analyzer
# of the domain reports HS008 in its own compilation, the child belonging to the root that reaches it.
probe_aggregate_reference() {
  local module="$1"
  mkdir -p "$app/src/$app_name.Domain/$module"
  cat > "$app/src/$app_name.Domain/$module/RoomTour.cs" <<EOF
namespace $app_name.Domain.$module;

public sealed class RoomKey : IAggregateRoot
{
    public Guid Id { get; } = Guid.NewGuid();

    public IReadOnlyList<IDomainEvent> DequeueDomainEvents() => [];
}

public sealed class RoomTour : IAggregateRoot
{
    private readonly List<TourStop> _stops = [];

    public Guid Id { get; } = Guid.NewGuid();

    public IReadOnlyList<TourStop> Stops => _stops;

    public IReadOnlyList<IDomainEvent> DequeueDomainEvents() => [];
}

public sealed class TourStop : IEntity
{
    public RoomKey Key { get; private set; } = new();
}
EOF
  expect_failure "HS008: entity 'TourStop' of aggregate 'RoomTour' references aggregate 'RoomKey' through property 'Key'." "docs/rules/HS008.md" "a child entity of $app_name that holds another aggregate" check.sh check.ps1
  rm "$app/src/$app_name.Domain/$module/RoomTour.cs"
}

# Seeds a domain event of module <module> declared as a class: the analyzer of the domain reports HS009 in its own compilation.
probe_domain_event_record() {
  local module="$1"
  mkdir -p "$app/src/$app_name.Domain/$module/Events"
  cat > "$app/src/$app_name.Domain/$module/Events/RoomInspected.cs" <<EOF
namespace $app_name.Domain.$module.Events;

public sealed class RoomInspected : IDomainEvent
{
    public Guid RoomId { get; } = Guid.NewGuid();
}
EOF
  expect_failure "HS009: domain event 'RoomInspected' is a class. Domain events are records." "docs/rules/HS009.md" "a domain event of $app_name declared as a class" check.sh check.ps1
  rm "$app/src/$app_name.Domain/$module/Events/RoomInspected.cs"
}

# Seeds a domain event of module <module> named as a command. HS019 is a suggestion of the All mode: with the shipped
# configuration, both check scripts still pass, and the suggestion is in the SARIF log of the compiler of the domain.
probe_domain_event_name() {
  local module="$1"
  local script
  local check_output
  local build_output
  local sarif="$work/hs019.sarif"
  mkdir -p "$app/src/$app_name.Domain/$module/Events"
  cat > "$app/src/$app_name.Domain/$module/Events/InspectRoom.cs" <<EOF
namespace $app_name.Domain.$module.Events;

public sealed record InspectRoom(Guid RoomId) : IDomainEvent;
EOF
  if [[ ! -f "$app/docs/rules/HS019.md" ]]; then
    echo "error: docs/rules/HS019.md does not exist from the generated solution root." >&2
    exit 1
  fi
  for script in check.sh check.ps1; do
    if ! check_output="$(run_check "$script" 2>&1)"; then
      printf '%s\n' "$check_output" >&2
      echo "error: scripts/$script failed on a domain event of $app_name not named as a past fact: HS019 never blocks." >&2
      exit 1
    fi
  done
  rm -f "$sarif"
  if ! build_output="$(dotnet build "$app/src/$app_name.Domain/$app_name.Domain.csproj" --no-restore --no-incremental "-p:ErrorLog=$sarif" 2>&1)"; then
    printf '%s\n' "$build_output" >&2
    echo "error: the domain of $app_name does not build with a domain event not named as a past fact." >&2
    exit 1
  fi
  if ! grep -Fq '"ruleId": "HS019"' "$sarif" ||
    ! grep -Fq "domain event 'InspectRoom' is not named as a past fact. Domain events are named in the past tense." "$sarif" ||
    ! grep -Fq "Skill: add-domain-event. Doc: 'docs/rules/HS019.md'." "$sarif"; then
    cat "$sarif" >&2 || true
    echo "error: the compiler log of $app_name.Domain does not hold the HS019 suggestion on InspectRoom." >&2
    exit 1
  fi
  echo "    HS019: domain event 'InspectRoom' is not named as a past fact, a suggestion of the compiler log; both scripts pass"
  rm "$app/src/$app_name.Domain/$module/Events/InspectRoom.cs" "$sarif"
}

# Seeds suppressions of HardSlice rules without justification in a slice of module <module>, in its domain and in a unit test
# class: HS000 fails both check scripts on each, test projects included. A justified suppression builds without HardSlice
# diagnostic and still turns its rule off; a suppression of HS000 itself fails even justified.
probe_suppression_justification() {
  local module="$1"
  local build_output
  mkdir -p "$app_src/Features/$module/ExpireProbes"
  cat > "$app_src/Features/$module/ExpireProbes/ExpireProbes.cs" <<EOF
#pragma warning disable HS010
namespace $app_name.Features.$module.ExpireProbes;

internal sealed class ExpireProbesHandler
{
    public bool Handle(DateTimeOffset end) => end < DateTimeOffset.UtcNow;
}
EOF
  expect_failure "HS000: '#pragma warning disable HS010' in 'ExpireProbes.cs' has no justification." "docs/rules/HS000.md" "a slice of $app_name that suppresses HS010 without justification" check.sh check.ps1
  rm -r "$app_src/Features/$module/ExpireProbes"

  mkdir -p "$app/tests/$app_name.Tests/Probes"
  cat > "$app/tests/$app_name.Tests/Probes/SuppressionProbeTests.cs" <<EOF
namespace $app_name.Tests.Probes;

[System.Diagnostics.CodeAnalysis.SuppressMessage("HardSlice.Architecture", "HS016", Justification = "A probe.")]
public sealed class SuppressionProbeTests;
EOF
  expect_failure "HS000: '\\[SuppressMessage(\"HardSlice.Architecture\", \"HS016\")]' in 'SuppressionProbeTests.cs' has no justification." "docs/rules/HS000.md" "a test class of $app_name that suppresses HS016 without justification" check.sh check.ps1
  rm -r "$app/tests/$app_name.Tests/Probes"

  mkdir -p "$app/src/$app_name.Domain/$module"
  cat > "$app/src/$app_name.Domain/$module/RoomOpening.cs" <<EOF
// hardslice-justification: probe of scripts/test-template.sh, approved by the maintainer
#pragma warning disable HS010
namespace $app_name.Domain.$module;

public static class RoomOpening
{
    public static bool IsOpenToday() => DateTime.Today.DayOfWeek != DayOfWeek.Sunday;
}
EOF
  if ! build_output="$(dotnet build "$app/src/$app_name.Domain/$app_name.Domain.csproj" --no-restore 2>&1)" || grep -Eq '(error|warning) HS[0-9]{3}' <<< "$build_output"; then
    printf '%s\n' "$build_output" >&2
    echo "error: the domain of $app_name does not build without HardSlice diagnostic with a justified suppression of HS010." >&2
    exit 1
  fi
  echo "    a justified '#pragma warning disable HS010' in the domain builds without HardSlice diagnostic"

  sed -i.bak 's|^#pragma warning disable HS010$|#pragma warning disable HS000, HS010|' "$app/src/$app_name.Domain/$module/RoomOpening.cs"
  rm "$app/src/$app_name.Domain/$module/RoomOpening.cs.bak"
  expect_failure "HS000: '#pragma warning disable HS000' in 'RoomOpening.cs' suppresses HS000, which no justification allows." "docs/rules/HS000.md" "a domain type of $app_name that suppresses HS000" check.sh check.ps1
  rm "$app/src/$app_name.Domain/$module/RoomOpening.cs"
}

# Seeds a slice handler of module <module>, then a domain type of it, that read the system clock: the analyzer of the web project
# reports HS010 in the slice, the analyzer of the domain in its own compilation, which it recognizes by the entity contract.
probe_system_clock() {
  local module="$1"
  mkdir -p "$app_src/Features/$module/ExpireProbes"
  cat > "$app_src/Features/$module/ExpireProbes/ExpireProbes.cs" <<EOF
namespace $app_name.Features.$module.ExpireProbes;

internal sealed class ExpireProbesHandler
{
    public bool Handle(DateTimeOffset end) => end < DateTimeOffset.UtcNow;
}
EOF
  expect_failure "HS010: 'ExpireProbesHandler.Handle' in slice '$module/ExpireProbes' reads 'DateTimeOffset.UtcNow'." "docs/rules/HS010.md" "a slice handler of $app_name that reads the system clock" check.sh check.ps1
  # PB-068: a delay on the system clock, which no test can advance. The one on the injected TimeProvider passes.
  cat > "$app_src/Features/$module/ExpireProbes/ExpireProbes.cs" <<EOF
namespace $app_name.Features.$module.ExpireProbes;

internal sealed class ExpireProbesHandler(TimeProvider timeProvider)
{
    public async Task Handle(CancellationToken cancellationToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(1), timeProvider, cancellationToken);
        await Task.Delay(TimeSpan.FromSeconds(1));
    }
}
EOF
  expect_failure "HS010: 'ExpireProbesHandler.Handle' in slice '$module/ExpireProbes' waits on the system clock with 'Task.Delay(TimeSpan)'." "docs/rules/HS010.md" "a slice handler of $app_name that waits on the system clock" check.sh check.ps1
  rm -r "$app_src/Features/$module/ExpireProbes"

  mkdir -p "$app/src/$app_name.Domain/$module"
  cat > "$app/src/$app_name.Domain/$module/RoomOpening.cs" <<EOF
namespace $app_name.Domain.$module;

public static class RoomOpening
{
    public static bool IsOpenToday() => DateTime.Today.DayOfWeek != DayOfWeek.Sunday;
}
EOF
  expect_failure "HS010: 'RoomOpening.IsOpenToday' in domain project '$app_name.Domain' reads 'DateTime.Today'." "docs/rules/HS010.md" "a domain type of $app_name that reads the system clock" check.sh check.ps1
  rm "$app/src/$app_name.Domain/$module/RoomOpening.cs"
}

# Runs one check script with the given arguments.
run_check_mode() {
  local script="$1"
  shift
  case "$script" in
    check.sh) bash "$app/scripts/check.sh" "$@" ;;
    check.ps1) pwsh -NoProfile -File "$app/scripts/check.ps1" "$@" ;;
  esac
}

# The modes of the check scripts (PB-045), with a domain type of module <module> for HS010 and the TODO(hardslice): markers seeded
# at the end of <code-file> and <test-file>, relative to the root of the solution and restored at the end:
# - any argument but --changed, --build and --commit, the mode of the pre-commit hook, exits with code 2 before building;
# - --build runs the build alone and fails with its errors alone, each line as dotnet build prints it but for the project
#   MSBuild appends, and says that --changed is the check to run before handing back;
# - both modes fail while a marker is left, after their other steps, and name each file and line.
probe_check_modes() {
  local module="$1"
  local code_file="$2"
  local test_file="$3"
  local script
  local check_output
  local status
  local arguments

  for script in check.sh check.ps1; do
    for arguments in "--affected" "--build --build" "build" "--commit --build" "--changed --build"; do
      status=0
      # shellcheck disable=SC2086 # Each case is split into its arguments.
      check_output="$(run_check_mode "$script" $arguments 2>&1)" || status=$?
      if [[ "$status" != 2 || "$check_output" != "error: scripts/$script takes no argument, --changed for the check of what changed, --build for the incremental build alone, or --commit for the check of the pre-commit hook. Unknown arguments: '$arguments'." ]]; then
        printf '%s\n' "$check_output" >&2
        echo "error: scripts/$script $arguments exited with code $status instead of refusing the arguments with code 2." >&2
        exit 1
      fi
    done
  done
  echo "    unknown arguments: code 2, nothing built"

  for script in check.sh check.ps1; do
    if ! check_output="$(run_check_mode "$script" --build 2>&1)"; then
      printf '%s\n' "$check_output" >&2
      echo "error: scripts/$script --build failed on $app_name." >&2
      exit 1
    fi
    if [[ "$check_output" != *"It never decides that the work is done: run 'dotnet hardslice check --changed' or 'scripts/check.sh --changed' before handing back."* ||
      "$check_output" != *"==> Build passed. Tests did not run: check --changed runs them."* ]] ||
      grep -Eq 'Running (unit|architecture|integration) tests|Build succeeded|Restore was successful|Time Elapsed' <<< "$check_output"; then
      printf '%s\n' "$check_output" >&2
      echo "error: scripts/$script --build on $app_name ran more than the build, or did not name the check to run before handing back." >&2
      exit 1
    fi
  done
  echo "    --build passes: the build alone, without tests, banner nor summary"

  mkdir -p "$app/src/$app_name.Domain/$module"
  cat > "$app/src/$app_name.Domain/$module/RoomOpening.cs" <<CODE
namespace $app_name.Domain.$module;

public static class RoomOpening
{
    public static bool IsOpenToday() => DateTime.Today.DayOfWeek != DayOfWeek.Sunday;
}
CODE
  local build_errors
  build_errors="$( (cd "$app" && dotnet build "$app_name.slnx" --no-restore -nologo -tl:off 2>&1) | grep -E ': error [A-Z]+[0-9]+: ' | sed -E 's/ \[[^]]*\.csproj\]$//' | LC_ALL=C sort -u || true)"
  if ! grep -Fq "error HS010: 'RoomOpening.IsOpenToday' in domain project '$app_name.Domain' reads 'DateTime.Today'." <<< "$build_errors"; then
    printf '%s\n' "$build_errors" >&2
    echo "error: dotnet build of $app_name does not report HS010 on RoomOpening." >&2
    exit 1
  fi
  for script in check.sh check.ps1; do
    if check_output="$(run_check_mode "$script" --build 2>&1)"; then
      echo "error: scripts/$script --build passed despite HS010 in the domain of $app_name." >&2
      exit 1
    fi
    if [[ "$(grep -E ': error [A-Z]+[0-9]+: ' <<< "$check_output" | LC_ALL=C sort -u)" != "$build_errors" ]] ||
      grep -Eq 'Running (unit|architecture|integration) tests|Build FAILED|Time Elapsed|TODO\(hardslice\): markers' <<< "$check_output"; then
      printf '%s\n' "$check_output" >&2
      echo "error: scripts/$script --build did not print the errors of dotnet build alone, as the compiler wrote them." >&2
      exit 1
    fi
  done
  rm "$app/src/$app_name.Domain/$module/RoomOpening.cs"
  rmdir "$app/src/$app_name.Domain/$module" 2> /dev/null || true
  echo "    --build fails with the errors of dotnet build alone: ${build_errors##*: error }"

  cp "$app/$code_file" "$work/marker-code.backup"
  cp "$app/$test_file" "$work/marker-test.backup"
  printf '%s\n' "// TODO(hardslice): a marker left in the code." >> "$app/$code_file"
  printf '%s\n' "// TODO(hardslice): a marker left in a test." >> "$app/$test_file"
  local expected_markers
  expected_markers="$code_file:$(grep -c '' "$app/$code_file"): // TODO(hardslice): a marker left in the code.
$test_file:$(grep -c '' "$app/$test_file"): // TODO(hardslice): a marker left in a test."
  for arguments in "" "--build"; do
    for script in check.sh check.ps1; do
      # The full check reaches the markers once every other step passed: they are its only failure, with the code 1 (PB-055).
      status=0
      # shellcheck disable=SC2086 # No argument for the full check.
      check_output="$(run_check_mode "$script" $arguments 2>&1)" || status=$?
      check_output="$(strip_ansi <<< "$check_output")"
      if [[ "$status" != 1 ]]; then
        printf '%s\n' "$check_output" >&2
        echo "error: scripts/$script $arguments exited with code $status instead of 1 despite TODO(hardslice): markers in $code_file and $test_file." >&2
        exit 1
      fi
      if [[ "$check_output" != *"error: 2 TODO(hardslice): markers are left in src/ and tests/: "* ||
        "$(grep -E '^(src|tests)/[^:]+:[0-9]+: ' <<< "$check_output")" != "$expected_markers" ]] ||
        { [[ -z "$arguments" && "$check_output" != *"==> Running integration tests"* ]]; } ||
        grep -Eq '^failed |(error|warning) HS[0-9]{3}' <<< "$check_output"; then
        printf '%s\n' "$check_output" >&2
        echo "error: scripts/$script $arguments did not fail on the TODO(hardslice): markers alone, naming $code_file and $test_file with their lines." >&2
        exit 1
      fi
    done
  done
  mv "$work/marker-code.backup" "$app/$code_file"
  mv "$work/marker-test.backup" "$app/$test_file"
  echo "    TODO(hardslice): markers fail both modes with code 1 after their other steps: ${expected_markers//$'\n'/, }"
}

# PB-151: the solution writes its OpenAPI document at build time, as docs/deploying.md says, with Microsoft.Extensions.ApiDescription.Server,
# and holds what an application of production holds: an option validated at start without a value (Brenier 24) and a hosted service
# that reads the database (Brenier 11). After the edit of <code-file>, scripts/check.sh --build passes without starting the application:
# no document. The build of the full check writes the document, the application started in the environment ApiDocument, without any
# error. Every file is restored at the end.
probe_api_document_at_build() {
  local code_file="$1"
  local project="src/$app_name/$app_name.csproj"
  local document="$app/openapi/$app_name.json"
  local file
  local check_output
  local build_output
  for file in "$project" Directory.Packages.props "src/$app_name/Program.cs" "$code_file"; do
    cp "$app/$file" "$work/api-document.$(basename "$file").backup"
  done
  python3 - "$app" "$app_name" "$code_file" <<'PYTHON'
import pathlib, re, sys
app, name, code_file = pathlib.Path(sys.argv[1]), sys.argv[2], sys.argv[3]
packages = app / "Directory.Packages.props"
text = packages.read_text()
version = re.search(r'Include="Microsoft\.AspNetCore\.OpenApi" Version="([^"]+)"', text).group(1)
packages.write_text(text.replace("</ItemGroup>", f'  <PackageVersion Include="Microsoft.Extensions.ApiDescription.Server" Version="{version}" />\n  </ItemGroup>', 1))
project = app / "src" / name / f"{name}.csproj"
project.write_text(project.read_text().replace("</Project>",
    "  <PropertyGroup>\n    <OpenApiDocumentsDirectory>$(MSBuildProjectDirectory)/../../openapi</OpenApiDocumentsDirectory>\n  </PropertyGroup>\n\n"
    "  <ItemGroup>\n    <PackageReference Include=\"Microsoft.Extensions.ApiDescription.Server\" PrivateAssets=\"all\" />\n  </ItemGroup>\n\n</Project>", 1))
program = app / "src" / name / "Program.cs"
program.write_text(program.read_text().replace("var app = builder.Build();",
    "builder.Services.AddOptions<ForwardedHeadersOptions>().Validate(_ => false, \"Email:Mode is required.\").ValidateOnStart();\n"
    "builder.Services.AddHostedService<KeyRingReader>();\n\nvar app = builder.Build();", 1)
    + "\ninternal sealed class KeyRingReader : IHostedService\n{\n"
    "    public Task StartAsync(CancellationToken cancellationToken) => throw new InvalidOperationException(\"An error occurred while reading the key ring.\");\n\n"
    "    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;\n}\n")
code = app / code_file
code.write_text(code.read_text() + "// An edit.\n")
PYTHON
  rm -rf "$app/openapi"

  if ! check_output="$(run_check_mode check.sh --build 2>&1)"; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/check.sh --build failed on $app_name writing its OpenAPI document at build time." >&2
    exit 1
  fi
  if [[ -e "$document" ]] || grep -Eq 'GenerateOpenApiDocuments|GetDocument' <<< "$check_output"; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/check.sh --build started $app_name to write its OpenAPI document after an edit." >&2
    exit 1
  fi
  echo "    check --build after an edit: no OpenAPI document written, the application not started"

  if ! build_output="$(cd "$app" && dotnet build "$app_name.slnx" -nologo -tl:off 2>&1)"; then
    printf '%s\n' "$build_output" >&2
    echo "error: the build of the full check of $app_name failed while the application wrote its OpenAPI document in the environment ApiDocument." >&2
    exit 1
  fi
  if [[ ! -s "$document" ]] || ! grep -q '"openapi": "3\.' "$document" || ! grep -q '"/bookings' "$document" ||
    grep -Eiq 'Email:Mode|key ring|: error |\bfail:' <<< "$build_output"; then
    printf '%s\n' "$build_output" >&2
    echo "error: the build of the full check of $app_name did not write openapi/$app_name.json without an error, from the environment ApiDocument." >&2
    exit 1
  fi
  echo "    the build of the full check writes openapi/$app_name.json, no option validated, no hosted service started, no error"

  for file in "$project" Directory.Packages.props "src/$app_name/Program.cs" "$code_file"; do
    mv "$work/api-document.$(basename "$file").backup" "$app/$file"
  done
  rm -rf "$app/openapi"
  (cd "$app" && dotnet restore "$app_name.slnx" -v:q)
}

# Runs one hook of an agent in the solution with the payload given on its standard input, as the configuration of the CLI declares it.
# Keeps its standard error in hook_error, its standard output in $work/hook-output, and sets hook_status; extra arguments are environment assignments.
run_hook() {
  local cli="$1" event="$2" payload="$3"
  shift 3
  hook_status=0
  hook_error="$(cd "$app" && printf '%s' "$payload" | env "$@" dotnet hardslice hook "$cli" "$event" 2>&1 > "$work/hook-output")" || hook_status=$?
}

run_claude_hook() {
  local event="$1" payload="$2"
  shift 2
  run_hook claude "$event" "$payload" "$@"
}

claude_payload() {
  local event="$1" file="$2" active="${3:-false}"
  printf '{"session_id":"test-template-%s","cwd":"%s","hook_event_name":"%s","tool_name":"Edit","tool_input":{"file_path":"%s"},"stop_hook_active":%s}' \
    "$$" "$app" "$event" "$file" "$active"
}

# The hooks of Claude Code (PB-046), with a domain type of module <module> for HS010: .claude/settings.json runs
# dotnet hardslice hook claude <event> for each event; the edit of a protected file is refused with code 2, the edit of a .cs file
# that breaks the build hands its errors to the agent with code 2, any other file builds nothing, the end of a turn passes on a
# passing check and is blocked on a failing one, and every hook exits 0 at once under Copilot CLI.
probe_claude_hooks() {
  local module="$1" event
  for event in PreToolUse PostToolUse Stop; do
    if ! grep -Fq "\"command\": \"dotnet hardslice hook claude $event\"" "$app/.claude/settings.json"; then
      echo "error: .claude/settings.json of $app_name does not run dotnet hardslice hook claude $event." >&2
      exit 1
    fi
  done

  run_claude_hook PreToolUse "$(claude_payload PreToolUse "$app/scripts/check.sh")"
  if [[ "$hook_status" != 2 || "$hook_error" != "HardSlice: 'scripts/check.sh' is protected (scripts/)"*"\"Forbidden\" of AGENTS.md"* ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the PreToolUse hook did not refuse the edit of scripts/check.sh with code 2 (code $hook_status)." >&2
    exit 1
  fi
  run_claude_hook PreToolUse "$(claude_payload PreToolUse "$app/src/$app_name/Program.cs")"
  if [[ "$hook_status" != 0 || -n "$hook_error" ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the PreToolUse hook refused the edit of src/$app_name/Program.cs (code $hook_status)." >&2
    exit 1
  fi
  echo "    PreToolUse: scripts/check.sh refused with code 2, src/$app_name/Program.cs allowed"

  mkdir -p "$app/src/$app_name.Domain/$module"
  cat > "$app/src/$app_name.Domain/$module/RoomOpening.cs" <<CODE
namespace $app_name.Domain.$module;

public static class RoomOpening
{
    public static bool IsOpenToday() => DateTime.Today.DayOfWeek != DayOfWeek.Sunday;
}
CODE
  run_claude_hook PostToolUse "$(claude_payload PostToolUse "$app/src/$app_name.Domain/$module/RoomOpening.cs")"
  if [[ "$hook_status" != 2 || "$hook_error" != "HardSlice: the build fails after your edit of 'src/$app_name.Domain/$module/RoomOpening.cs'."* ||
    "$hook_error" != *"error HS010: 'RoomOpening.IsOpenToday' in domain project '$app_name.Domain' reads 'DateTime.Today'."* ]] ||
    grep -Eq 'Running (unit|architecture|integration) tests' <<< "$hook_error"; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the PostToolUse hook did not hand the HS010 error of the build to the agent with code 2 (code $hook_status)." >&2
    exit 1
  fi
  run_claude_hook PostToolUse "$(claude_payload PostToolUse "$app/README.md")"
  if [[ "$hook_status" != 0 || -n "$hook_error" ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the PostToolUse hook failed after the edit of a file other than .cs (code $hook_status)." >&2
    exit 1
  fi
  echo "    PostToolUse: HS010 handed to the agent with code 2, nothing built for a file other than .cs"

  # PB-077: after an edit, the errors of the edited file are shown and those of the other files only counted, while the Stop hook lists them all.
  cat > "$app/src/$app_name.Domain/$module/RoomClosing.cs" <<CODE
namespace $app_name.Domain.$module;

public static class RoomClosing
{
    public static bool IsClosedToday() => DateTime.Today.DayOfWeek == DayOfWeek.Sunday;
}
CODE
  run_claude_hook PostToolUse "$(claude_payload PostToolUse "$app/src/$app_name.Domain/$module/RoomOpening.cs")"
  if [[ "$hook_status" != 2 || "$hook_error" != *"error HS010: 'RoomOpening.IsOpenToday'"* || "$hook_error" == *"RoomClosing.cs("* ]] ||
    ! grep -Eq '^HardSlice: [0-9]+ more errors? in 1 other file, not shown here since the next edits of your change may fix them\.' <<< "$hook_error"; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the PostToolUse hook did not show the errors of the edited file and only count those of src/$app_name.Domain/$module/RoomClosing.cs (code $hook_status)." >&2
    exit 1
  fi
  echo "    PostToolUse: the HS010 of the edited file shown, the one of another file only counted"

  run_claude_hook Stop "$(claude_payload Stop "" false)"
  if [[ "$hook_status" != 2 || "$hook_error" != "HardSlice: the check fails, so the work is not done."*"(relaunch 1 of 3 for this failure)"* ||
    "$hook_error" != *"error HS010: 'RoomOpening.IsOpenToday'"* || "$hook_error" != *"error HS010: 'RoomClosing.IsClosedToday'"* ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the Stop hook did not block the end of the turn on HS010 with code 2, with the errors of every file (code $hook_status)." >&2
    exit 1
  fi
  rm "$app/src/$app_name.Domain/$module/RoomClosing.cs"
  for event in PreToolUse PostToolUse Stop; do
    run_claude_hook "$event" "$(claude_payload "$event" "$app/src/$app_name.Domain/$module/RoomOpening.cs")" COPILOT_CLI=1
    if [[ "$hook_status" != 0 || -n "$hook_error" || -s "$work/hook-output" ]]; then
      printf '%s\n' "$hook_error" >&2
      echo "error: the $event hook did something under Copilot CLI (code $hook_status)." >&2
      exit 1
    fi
  done
  # PB-055: once the build passes, the markers left are work to finish, not errors of the edit.
  cat > "$app/src/$app_name.Domain/$module/RoomOpening.cs" <<CODE
namespace $app_name.Domain.$module;

// TODO(hardslice): give the opening days of a room.
public static class RoomOpening;
CODE
  run_claude_hook PostToolUse "$(claude_payload PostToolUse "$app/src/$app_name.Domain/$module/RoomOpening.cs")"
  if [[ "$hook_status" != 2 || "$hook_error" != "HardSlice: the build passes after your edit of 'src/$app_name.Domain/$module/RoomOpening.cs'. 1 TODO(hardslice): marker is left: "* ||
    "$hook_error" != *"src/$app_name.Domain/$module/RoomOpening.cs:3: // TODO(hardslice): give the opening days of a room."* || "$hook_error" == *"the build fails"* ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the PostToolUse hook did not hand the marker left after a passing build to the agent as work to finish (code $hook_status)." >&2
    exit 1
  fi
  rm "$app/src/$app_name.Domain/$module/RoomOpening.cs"
  rmdir "$app/src/$app_name.Domain/$module" 2> /dev/null || true
  echo "    PostToolUse: a marker left after a passing build reaches the agent as work to finish"

  run_claude_hook Stop "$(claude_payload Stop "" true)"
  if [[ "$hook_status" != 0 || -n "$hook_error" || "$(cat "$work/hook-output")" != '{"systemMessage":"HardSlice: the check passed."}' ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the Stop hook blocked the end of the turn on a passing check, or did not tell the user that it passed (code $hook_status)." >&2
    exit 1
  fi
  echo "    Stop: HS010 blocks the end of the turn with code 2, a passing check lets the agent finish; under Copilot CLI, every hook exits 0"
}

# Runs check --build of both scripts in turn: each must pass, and restore first only for the first <restores> of them, with
# <reason> in its title. Prints the output of a failing one.
expect_build_restores() {
  local restores="$1" reason="$2" description="$3" script check_output count=0
  for script in check.sh check.ps1; do
    if ! check_output="$(run_check_mode "$script" --build 2>&1)"; then
      printf '%s\n' "$check_output" >&2
      echo "error: scripts/$script --build failed on $app_name after $description." >&2
      exit 1
    fi
    count=$((count + 1))
    if (( count <= restores )); then
      if [[ "$check_output" != *"==> Restoring $app_name.slnx: $reason"* ]]; then
        printf '%s\n' "$check_output" >&2
        echo "error: scripts/$script --build did not restore $app_name after $description, saying '$reason'." >&2
        exit 1
      fi
    elif [[ "$check_output" == *"==> Restoring"* ]]; then
      printf '%s\n' "$check_output" >&2
      echo "error: scripts/$script --build restored $app_name again after $description, although no file read by the restore changed since the last one." >&2
      exit 1
    fi
  done
}

# PB-061: a restore that changes no package does not rewrite project.assets.json. check --build records what its restore read,
# so a project file edited without changing a package, as dotnet user-secrets init does, is restored once, by the hook after an
# edit or by the first check --build, then no more. A package added is restored and seen by the build. Without obj/, the project
# has never been restored.
probe_restore_once() {
  local project="src/$app_name/$app_name.csproj" csv_file="tests/$app_name.Tests/CsvProbe.cs"
  cp -p "$app/$project" "$work/restore-project.backup"
  cp -p "$app/Directory.Packages.props" "$work/restore-packages.backup"

  printf '%s\n' "<!-- An edit that changes no package. -->" >> "$app/$project"
  expect_build_restores 1 "$project changed since the last restore of $project" "an edit of $project that changes no package"
  printf '%s\n' "<!-- Another edit that changes no package. -->" >> "$app/$project"
  run_claude_hook PostToolUse "$(claude_payload PostToolUse "$app/src/$app_name/Program.cs")"
  if [[ "$hook_status" != 0 || -n "$hook_error" ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the PostToolUse hook failed after an edit of $project that changes no package (code $hook_status)." >&2
    exit 1
  fi
  expect_build_restores 0 "" "the restore of the PostToolUse hook"
  echo "    $project edited without a package change: restored once, by check --build or the hook after an edit, then no more"

  sed -i.bak 's|<ItemGroup Label="Validation">|<ItemGroup Label="Validation"><PackageVersion Include="CsvHelper" Version="33.1.0" />|' "$app/Directory.Packages.props"
  sed -i.bak 's|<PackageReference Include="FluentValidation" />|<PackageReference Include="FluentValidation" /><PackageReference Include="CsvHelper" />|' "$app/$project"
  rm "$app/Directory.Packages.props.bak" "$app/$project.bak"
  cat > "$app/$csv_file" <<CODE
namespace $app_name.Tests;

internal static class CsvProbe
{
    internal static readonly Type Reader = typeof(CsvHelper.CsvReader);
}
CODE
  expect_build_restores 1 "Directory.Packages.props changed since the last restore of" "CsvHelper added to Directory.Packages.props and $project"
  echo "    CsvHelper added: restored, then built by a test that uses it, then no more restore"
  rm "$app/$csv_file"

  mv "$work/restore-project.backup" "$app/$project"
  mv "$work/restore-packages.backup" "$app/Directory.Packages.props"
  touch "$app/$project" "$app/Directory.Packages.props"
  expect_build_restores 1 "Directory.Packages.props changed since the last restore of" "CsvHelper removed from Directory.Packages.props and $project"
  rm -rf "${app:?}/src/$app_name/obj"
  expect_build_restores 1 "$project has never been restored" "the deletion of src/$app_name/obj"
  echo "    src/$app_name/obj deleted: has never been restored"
}

codex_payload() {
  local event="$1" patch="$2" active="${3:-false}"
  printf '{"session_id":"test-template-codex-%s","cwd":"%s","hook_event_name":"%s","tool_name":"apply_patch","tool_input":{"command":"%s"},"stop_hook_active":%s}' \
    "$$" "$app" "$event" "$patch" "$active"
}

copilot_payload() {
  local tool="$1" file="$2" active="${3:-false}"
  printf '{"sessionId":"test-template-copilot-%s","cwd":"%s","toolName":"%s","toolArgs":{"path":"%s"},"stopReason":"end_turn","stop_hook_active":%s}' \
    "$$" "$app" "$tool" "$file" "$active"
}

# PB-053: the files that would turn the rules off without touching a protected file of v0.2, a .globalconfig in a project folder,
# which overrides HardSlice.All.globalconfig, a Directory.Build.rsp, whose properties are global, and a skill of .agents/, which
# Codex, Gemini CLI and Copilot CLI read: the hook before an edit of Claude Code, Codex and Copilot CLI refuses to create each one.
probe_analyzer_settings_hooks() {
  local file entry
  if [[ ! -f "$app/.agents/skills/add-slice/SKILL.md" ]]; then
    echo "error: $app_name has no .agents/skills/add-slice/SKILL.md, the skill that Codex and Gemini CLI read." >&2
    exit 1
  fi
  for file in "src/$app_name/.globalconfig|.globalconfig" "Directory.Build.rsp|Directory.Build.rsp" ".agents/skills/add-slice/SKILL.md|.agents/" \
    "Directory.HardSlice.props|Directory.HardSlice.props"; do
    entry="${file#*|}"
    file="${file%%|*}"
    run_claude_hook PreToolUse "$(claude_payload PreToolUse "$app/$file")"
    if [[ "$hook_status" != 2 || "$hook_error" != "HardSlice: '$file' is protected ($entry)"*"\"Forbidden\" of AGENTS.md"* ]]; then
      printf '%s\n' "$hook_error" >&2
      echo "error: the PreToolUse hook of Claude Code did not refuse to write $file with code 2 (code $hook_status)." >&2
      exit 1
    fi
    run_hook codex PreToolUse "$(codex_payload PreToolUse "*** Begin Patch\\n*** Add File: $app/$file\\n+x\\n*** End Patch")"
    if [[ "$hook_status" != 2 || "$hook_error" != "HardSlice: '$file' is protected ($entry)"*"\"Forbidden\" of AGENTS.md"* ]]; then
      printf '%s\n' "$hook_error" >&2
      echo "error: the PreToolUse hook of Codex did not refuse a patch that adds $file with code 2 (code $hook_status)." >&2
      exit 1
    fi
    run_hook copilot preToolUse "$(copilot_payload create "$app/$file")"
    if [[ "$hook_status" != 0 || -n "$hook_error" ]] ||
      ! grep -Fq "\"permissionDecision\":\"deny\",\"permissionDecisionReason\":\"HardSlice: \\u0027$file\\u0027 is protected ($entry)" "$work/hook-output"; then
      printf '%s\n' "$hook_error" >&2
      cat "$work/hook-output" >&2
      echo "error: the preToolUse hook of Copilot CLI did not deny the creation of $file in JSON with code 0 (code $hook_status)." >&2
      exit 1
    fi
  done
  echo "    before an edit: Claude Code, Codex and Copilot CLI refuse src/$app_name/.globalconfig, Directory.Build.rsp, .agents/skills/add-slice/SKILL.md and Directory.HardSlice.props"

  # PB-060: the application owns Directory.Packages.props and its project files, where it adds its own packages.
  for file in Directory.Packages.props "src/$app_name/$app_name.csproj"; do
    run_claude_hook PreToolUse "$(claude_payload PreToolUse "$app/$file")"
    if [[ "$hook_status" != 0 || -n "$hook_error" ]]; then
      printf '%s\n' "$hook_error" >&2
      echo "error: the PreToolUse hook of Claude Code refused the edit of $file (code $hook_status)." >&2
      exit 1
    fi
    run_hook codex PreToolUse "$(codex_payload PreToolUse "*** Begin Patch\\n*** Update File: $app/$file\\n@@\\n*** End Patch")"
    if [[ "$hook_status" != 0 || -n "$hook_error" ]]; then
      printf '%s\n' "$hook_error" >&2
      echo "error: the PreToolUse hook of Codex refused a patch of $file (code $hook_status)." >&2
      exit 1
    fi
    run_hook copilot preToolUse "$(copilot_payload edit "$app/$file")"
    if [[ "$hook_status" != 0 || -n "$hook_error" || -s "$work/hook-output" ]]; then
      printf '%s\n' "$hook_error" >&2
      cat "$work/hook-output" >&2
      echo "error: the preToolUse hook of Copilot CLI answered on the edit of $file (code $hook_status)." >&2
      exit 1
    fi
  done
  echo "    before an edit: Claude Code, Codex and Copilot CLI let the agent edit Directory.Packages.props and src/$app_name/$app_name.csproj"
}

# Fails unless <file> of the solution runs dotnet hardslice hook <cli> <event> for each event.
expect_hook_commands() {
  local file="$1" field="$2" cli="$3" event
  shift 3
  for event in "$@"; do
    if ! grep -Fq "\"$field\": \"dotnet hardslice hook $cli $event\"" "$app/$file"; then
      echo "error: $file of $app_name does not run dotnet hardslice hook $cli $event." >&2
      exit 1
    fi
  done
}

# Writes <end of a turn>, a JSON object, in endOfTurn of the hardslice.json of $app_name.
set_end_of_turn() {
  jq --argjson endOfTurn "$1" '.endOfTurn = $endOfTurn' "$app/hardslice.json" > "$work/hardslice.json.end"
  mv "$work/hardslice.json.end" "$app/hardslice.json"
}

# PB-176: dotnet new hardslice-api --end-of-turn writes the level in hardslice.json, standard without it as in $app_name, and changes no
# other file. The solutions of the two other levels pass the full check, whose architecture tests read the level. Without the sample,
# which no level changes.
probe_end_of_turn_option() {
  local level solution output
  if [[ "$(jq --compact-output '.endOfTurn' "$app/hardslice.json")" != '{"level":"standard"}' ]]; then
    echo "error: the hardslice.json of $app_name does not set the end of a turn at the level standard alone." >&2
    exit 1
  fi
  for level in light strict; do
    solution="$work/end-of-turn-$level/Levels"
    dotnet new hardslice-api --name Levels --output "$solution" --no-sample --end-of-turn "$level" --debug:custom-hive "$work/template-hive" > /dev/null
    if [[ "$(jq --compact-output '.endOfTurn' "$solution/hardslice.json")" != "{\"level\":\"$level\"}" ]]; then
      echo "error: --end-of-turn $level did not write its level in hardslice.json." >&2
      exit 1
    fi
    if ! output="$(cd "$solution" && bash scripts/check.sh 2>&1)"; then
      printf '%s\n' "$output" >&2
      echo "error: scripts/check.sh failed on a solution created with --end-of-turn $level." >&2
      exit 1
    fi
    if [[ "$(strip_ansi <<< "$output")" != *"==> Running integration tests"* ]]; then
      printf '%s\n' "$output" >&2
      echo "error: scripts/check.sh did not run every test on a solution created with --end-of-turn $level." >&2
      exit 1
    fi
    rm -rf "$work/end-of-turn-$level"
    echo "    --end-of-turn $level: the level is in hardslice.json, and the full check passes with its integration tests"
  done
}

# Runs the Stop hook of Codex with <state>, and fails unless the agent finishes and the user reads <message> alone.
expect_end_of_turn() {
  local state="$1" message="$2" description="$3"
  shift 3
  run_hook codex Stop "$(codex_payload Stop "" false)" "XDG_DATA_HOME=$state" "$@"
  if [[ "$hook_status" != 0 || -n "$hook_error" || "$(cat "$work/hook-output")" != "{\"systemMessage\":\"HardSlice: $message\"}" ]]; then
    printf '%s\n' "$hook_error" >&2
    cat "$work/hook-output" >&2
    echo "error: the Stop hook of Codex did not let the agent finish with the expected message $description (code $hook_status)." >&2
    exit 1
  fi
}

# PB-174, PB-176: what the end of a turn runs, endOfTurn of hardslice.json, in the git repository of $app_name, with a state of the
# hooks of its own, so that no earlier check measured the integration tests. At the level light, the build and the markers alone: a
# failing unit test and a container runtime that does not answer let the agent finish, HS010 does not, and the level standard then
# refuses the same test without any other change. An unknown level and a limit outside the level standard stop the check. With 0, no
# integration test runs, and the user reads which ones. With a slow test that ignores its cancellation, the run is stopped at the limit:
# the agent finishes, nothing is recorded as passed, no process of the tests is left and Testcontainers removes their containers. The
# next turn runs the tests of the module changed alone, where a test that failed before the limit keeps the agent working and, once the
# slow test is gone, they pass. Last, a limit that holds every test measures the module from the report of xUnit v3.
probe_end_of_turn_limit() {
  local module="$1" state="$work/end-of-turn-state" limit limited started steps session left attempt mode_status mode_output setting
  local domain_file="src/$app_name.Domain/$module/RoomOpening.cs" slow_test="tests/$app_name.IntegrationTests/Features/$module/SlowProbeTests.cs"
  local unit_test="tests/$app_name.Tests/Domain/$module/LevelProbeTests.cs"
  local passed="The build, the unit tests and the architecture tests passed. The integration tests of module $module and those outside every module"
  local run_them="Run scripts/check.sh to run them. The full check runs before the commit."
  local light="The build with its rules passed, and no TODO(hardslice): marker is left. The tests did not run: the end of a turn is at the level light (endOfTurn.level of hardslice.json). $run_them"
  mkdir -p "$state"

  for setting in '{ "level": "fast" }|'"'endOfTurn.level' is \"fast\"" '{ "level": "light", "maxSeconds": 60 }|'"'endOfTurn.maxSeconds' is set at the level \"light\""; do
    set_end_of_turn "${setting%%|*}"
    mode_status=0
    mode_output="$(run_check_mode check.sh --changed 2>&1)" || mode_status=$?
    if [[ "$mode_status" != 1 || "$mode_output" != *"error: hardslice.json: ${setting#*|}"* || "$mode_output" == *"==> Building"* ]]; then
      printf '%s\n' "$mode_output" >&2
      echo "error: scripts/check.sh --changed did not stop before the build on endOfTurn ${setting%%|*} (code $mode_status)." >&2
      exit 1
    fi
  done
  echo "    end of a turn: an unknown level and a limit at the level light stop the check"

  set_end_of_turn '{ "level": "light" }'
  cat > "$app/$unit_test" <<CODE
namespace $app_name.Tests.Domain.$module;

public sealed class LevelProbeTests
{
    [Fact]
    public void Fails_whenever_it_runs() => Assert.Fail("The level probe ran.");
}
CODE
  started=$SECONDS
  expect_end_of_turn "$state" "$light" "at the level light, with a failing unit test" DOCKER_HOST=tcp://127.0.0.1:1
  left=$((SECONDS - started))
  expect_end_of_turn "$state" "nothing that the check reads changed since it last ran. $light" "at the level light, when nothing changed" DOCKER_HOST=tcp://127.0.0.1:1
  mode_status=0
  mode_output="$(XDG_DATA_HOME="$state" run_check_mode check.sh --changed 2>&1)" || mode_status=$?
  if [[ "$mode_status" != 0 || "$mode_output" != *"The tests did not run: the end of a turn is at the level light"* ]]; then
    printf '%s\n' "$mode_output" >&2
    echo "error: scripts/check.sh --changed did not say as the end hook that no test ran at the level light (code $mode_status)." >&2
    exit 1
  fi
  if compgen -G "$state/hardslice/hooks/passed-*" > /dev/null || compgen -G "$state/hardslice/hooks/targeted-*" > /dev/null; then
    echo "error: a check at the level light is recorded as a check that ran the tests." >&2
    exit 1
  fi
  set_end_of_turn '{ "level": "standard", "maxSeconds": 0 }'
  run_hook codex Stop "$(codex_payload Stop "" false)" "XDG_DATA_HOME=$state"
  if [[ "$hook_status" != 2 || "$hook_error" != *"The level probe ran."* ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the Stop hook of Codex did not run the unit tests once the level of the end of a turn went from light to standard (code $hook_status)." >&2
    exit 1
  fi
  rm "${app:?}/${unit_test:?}"
  echo "    end of a turn at the level light: the build and the markers alone in $left s, without container runtime, and the level standard then refuses the unit test that fails"

  started=$SECONDS
  expect_end_of_turn "$state" "$passed did not run: the end of a turn is at the level standard, with endOfTurn.maxSeconds of hardslice.json at 0. $run_them" "with endOfTurn.maxSeconds at 0"
  steps=$((SECONDS - started))
  cat > "$app/$domain_file" <<CODE
namespace $app_name.Domain.$module;

public static class RoomOpening
{
    public static bool IsOpenToday() => DateTime.Today.DayOfWeek != DayOfWeek.Sunday;
}
CODE
  for setting in '{ "level": "standard", "maxSeconds": 0 }' '{ "level": "light" }'; do
    set_end_of_turn "$setting"
    run_hook codex Stop "$(codex_payload Stop "" false)" "XDG_DATA_HOME=$state"
    if [[ "$hook_status" != 2 || "$hook_error" != *"error HS010: 'RoomOpening.IsOpenToday'"* ]]; then
      printf '%s\n' "$hook_error" >&2
      echo "error: the Stop hook of Codex let the agent finish on HS010 with endOfTurn $setting (code $hook_status)." >&2
      exit 1
    fi
  done
  rm "${app:?}/${domain_file:?}"
  echo "    end of a turn limited to 0 s: no integration test runs, the message names them, and HS010 still blocks, as at the level light"

  # The other steps took $steps s: twice as long and 40 s more leave the integration tests the time to start their container.
  limit=$((steps * 2 + 40))
  set_end_of_turn "{ \"level\": \"standard\", \"maxSeconds\": $limit }"
  cat > "$app/$slow_test" <<CODE
namespace $app_name.IntegrationTests.Features.$module;

public sealed class SlowProbeTests
{
    [Fact]
    public async Task Ignores_its_cancellation()
    {
        await File.WriteAllTextAsync("$work/slow-probe-session", DotNet.Testcontainers.Containers.ResourceReaper.DefaultSessionId.ToString("D"), CancellationToken.None);
        await Task.Delay(TimeSpan.FromMinutes(30), CancellationToken.None);
    }
}
CODE
  rm -f "$work/slow-probe-session"
  limited="the end of a turn is at the level standard, limited to $limit s (endOfTurn of hardslice.json). $run_them"
  started=$SECONDS
  expect_end_of_turn "$state" "$passed did not run to their end: $limited" "once the integration tests are stopped at $limit s"
  left=$((SECONDS - started))
  if [[ ! -s "$work/slow-probe-session" ]] || ((left > limit + 5)); then
    cat "$work/hook-output" >&2
    echo "error: the Stop hook of Codex did not stop the integration tests at the limit of $limit s and let the agent finish (code $hook_status, $left s)." >&2
    exit 1
  fi
  if pgrep -f "$app/tests/$app_name.IntegrationTests/bin/.*$app_name.IntegrationTests" > /dev/null; then
    echo "error: the integration tests of $app_name still run after the Stop hook stopped them at its limit." >&2
    exit 1
  fi
  session="$(cat "$work/slow-probe-session")"
  for attempt in $(seq 60); do
    [[ -n "$(docker ps --all --quiet --filter "label=org.testcontainers.session-id=$session")" ]] || break
    if [[ "$attempt" == 60 ]]; then
      docker ps --all --filter "label=org.testcontainers.session-id=$session" >&2
      echo "error: the containers of the integration tests stopped at the limit are still there after 60 s." >&2
      exit 1
    fi
    sleep 1
  done
  if compgen -G "$state/hardslice/hooks/passed-*" > /dev/null || compgen -G "$state/hardslice/hooks/targeted-*" > /dev/null; then
    echo "error: a check whose integration tests were stopped at the limit is recorded as passed." >&2
    exit 1
  fi
  expect_end_of_turn "$state" "nothing that the check reads changed since it last ran. $passed did not run to their end: $limited" "when nothing changed since the integration tests were stopped"
  echo "    end of a turn limited to $limit s: a slow run stopped after $left s, the agent finishes, its processes and containers are gone, nothing is recorded as passed"

  cat >> "$app/$slow_test" <<CODE

public sealed class FailingProbeTests
{
    [Fact]
    public void Fails_at_once() => Assert.Fail("The failing probe ran before the limit.");
}
CODE
  run_hook codex Stop "$(codex_payload Stop "" false)" "XDG_DATA_HOME=$state"
  if [[ "$hook_status" != 2 || "$hook_error" != *"The failing probe ran before the limit."* ||
    "$hook_error" != *"==> Running the integration tests of module $module"$'\n'* ||
    "$hook_error" != *"error: 1 integration test failed before the run was stopped at the limit of the end of a turn, $limit s"* ]]; then
    printf '%s\n' "$hook_error" >&2
    cat "$work/hook-output" >&2
    echo "error: the Stop hook of Codex did not run the integration tests of module $module alone after those that it stopped, or let the agent finish although one failed before the limit (code $hook_status)." >&2
    exit 1
  fi
  cat > "$app/$slow_test" <<CODE
namespace $app_name.IntegrationTests.Features.$module;

public sealed class SlowProbeTests
{
    [Fact]
    public void Is_no_longer_slow() => Assert.True(true);
}
CODE
  expect_end_of_turn "$state" "The build, the unit tests, the architecture tests and the integration tests of module $module passed. The integration tests outside every module did not run: $limited" "with the integration tests of module $module, once none is slow"
  rm "${app:?}/${slow_test:?}"
  echo "    end of a turn limited to $limit s: the next turns run the integration tests of module $module alone, which block when one fails and pass once none is slow"

  set_end_of_turn '{ "level": "standard", "maxSeconds": 1800 }'
  run_hook codex Stop "$(codex_payload Stop "" false)" "XDG_DATA_HOME=$state"
  if [[ "$hook_status" != 0 || "$(cat "$work/hook-output")" != '{"systemMessage":"HardSlice: the check passed."}' ]] ||
    ! grep -Eq "^module [0-9.]+ $module\$" "$state"/hardslice/hooks/durations-*.txt; then
    printf '%s\n' "$hook_error" >&2
    cat "$work/hook-output" "$state"/hardslice/hooks/durations-*.txt >&2
    echo "error: the Stop hook of Codex did not pass within 1800 s, or did not measure the integration tests of $module (code $hook_status)." >&2
    exit 1
  fi
  echo "    end of a turn limited to 1800 s: the check passes and measures the integration tests of $module: $(tr '\n' ' ' < <(tail -n +2 "$state"/hardslice/hooks/durations-*.txt))"
  app_git checkout --quiet -- hardslice.json
  rm -rf "${state:?}"
}

# The hooks of Codex and Copilot CLI (PB-047), with a domain type of module <module> for HS010. Codex reads the files of an
# apply_patch in its patch and answers with code 2, as Claude Code; Copilot CLI reads JSON on the standard output with code 0:
# a denial before an edit, additionalContext after it, a block decision at the end of the turn, and nothing on a passing check.
probe_codex_and_copilot_hooks() {
  local module="$1" domain_file
  expect_hook_commands .codex/hooks.json command codex PreToolUse PostToolUse Stop
  expect_hook_commands .github/hooks/hardslice.json bash copilot preToolUse postToolUse agentStop
  expect_hook_commands .github/hooks/hardslice.json powershell copilot preToolUse postToolUse agentStop

  run_hook codex PreToolUse "$(codex_payload PreToolUse "*** Begin Patch\\n*** Update File: $app/src/$app_name/Program.cs\\n@@\\n*** Update File: $app/scripts/check.sh\\n@@\\n*** End Patch")"
  if [[ "$hook_status" != 2 || "$hook_error" != "HardSlice: 'scripts/check.sh' is protected (scripts/)"*"\"Forbidden\" of AGENTS.md"* ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the PreToolUse hook of Codex did not refuse a patch of scripts/check.sh with code 2 (code $hook_status)." >&2
    exit 1
  fi
  run_hook copilot preToolUse "$(copilot_payload edit "$app/.github/hooks/hardslice.json")"
  if [[ "$hook_status" != 0 || -n "$hook_error" ]] ||
    ! grep -Fq '"permissionDecision":"deny","permissionDecisionReason":"HardSlice: \u0027.github/hooks/hardslice.json\u0027 is protected (.github/hooks/)' "$work/hook-output"; then
    printf '%s\n' "$hook_error" >&2
    cat "$work/hook-output" >&2
    echo "error: the preToolUse hook of Copilot CLI did not deny the edit of .github/hooks/hardslice.json in JSON with code 0 (code $hook_status)." >&2
    exit 1
  fi
  run_hook copilot preToolUse "$(copilot_payload edit "$app/src/$app_name/Program.cs")"
  if [[ "$hook_status" != 0 || -n "$hook_error" || -s "$work/hook-output" ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the preToolUse hook of Copilot CLI answered on the edit of src/$app_name/Program.cs (code $hook_status)." >&2
    exit 1
  fi
  echo "    before an edit: Codex refuses a patch of scripts/check.sh with code 2, Copilot CLI denies .github/hooks/hardslice.json in JSON"

  domain_file="src/$app_name.Domain/$module/RoomOpening.cs"
  mkdir -p "$app/src/$app_name.Domain/$module"
  cat > "$app/$domain_file" <<CODE
namespace $app_name.Domain.$module;

public static class RoomOpening
{
    public static bool IsOpenToday() => DateTime.Today.DayOfWeek != DayOfWeek.Sunday;
}
CODE
  run_hook codex PostToolUse "$(codex_payload PostToolUse "*** Begin Patch\\n*** Add File: $app/$domain_file\\n+code\\n*** End Patch")"
  if [[ "$hook_status" != 2 || "$hook_error" != "HardSlice: the build fails after your edit of '$domain_file'."* ||
    "$hook_error" != *"error HS010: 'RoomOpening.IsOpenToday'"* ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the PostToolUse hook of Codex did not hand the HS010 error of the build to the agent with code 2 (code $hook_status)." >&2
    exit 1
  fi
  run_hook copilot postToolUse "$(copilot_payload create "$app/$domain_file")" COPILOT_CLI=1
  if [[ "$hook_status" != 0 || -n "$hook_error" ]] || ! grep -Fq '"additionalContext":"HardSlice: the build fails after your edit of' "$work/hook-output" ||
    ! grep -Fq 'error HS010: \u0027RoomOpening.IsOpenToday\u0027' "$work/hook-output"; then
    printf '%s\n' "$hook_error" >&2
    cat "$work/hook-output" >&2
    echo "error: the postToolUse hook of Copilot CLI did not hand the HS010 error of the build to the agent as additionalContext (code $hook_status)." >&2
    exit 1
  fi
  run_hook copilot postToolUse "$(copilot_payload view "$app/$domain_file")"
  if [[ "$hook_status" != 0 || -n "$hook_error" || -s "$work/hook-output" ]]; then
    echo "error: the postToolUse hook of Copilot CLI answered after a read (code $hook_status)." >&2
    exit 1
  fi
  echo "    after an edit: HS010 handed to Codex with code 2 and to Copilot CLI as additionalContext, nothing after a read"

  run_hook codex Stop "$(codex_payload Stop "" false)"
  if [[ "$hook_status" != 2 || "$hook_error" != "HardSlice: the check fails, so the work is not done."*"(relaunch 1 of 3 for this failure)"* ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the Stop hook of Codex did not block the end of the turn on HS010 with code 2 (code $hook_status)." >&2
    exit 1
  fi
  run_hook copilot agentStop "$(copilot_payload "" "" false)" COPILOT_CLI=1
  if [[ "$hook_status" != 0 || -n "$hook_error" ]] ||
    ! grep -Fq '{"decision":"block","reason":"HardSlice: the check fails, so the work is not done.' "$work/hook-output"; then
    printf '%s\n' "$hook_error" >&2
    cat "$work/hook-output" >&2
    echo "error: the agentStop hook of Copilot CLI did not block the end of the turn on HS010 in JSON with code 0 (code $hook_status)." >&2
    exit 1
  fi
  rm "$app/$domain_file"
  rmdir "$app/src/$app_name.Domain/$module" 2> /dev/null || true

  run_hook codex Stop "$(codex_payload Stop "" true)"
  if [[ "$hook_status" != 0 || -n "$hook_error" || "$(cat "$work/hook-output")" != '{"systemMessage":"HardSlice: the check passed."}' ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the Stop hook of Codex blocked the end of the turn on a passing check, or did not answer in JSON (code $hook_status)." >&2
    exit 1
  fi
  run_hook copilot agentStop "$(copilot_payload "" "" true)" COPILOT_CLI=1
  if [[ "$hook_status" != 0 || -n "$hook_error" || -s "$work/hook-output" ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the agentStop hook of Copilot CLI blocked the end of the turn on a passing check (code $hook_status)." >&2
    exit 1
  fi
  echo "    end of a turn: HS010 blocks Codex with code 2 and Copilot CLI with a block decision; a passing check lets both finish"
}

# git in the solution, as a user with an identity, without signature.
app_git() {
  git -C "$app" -c user.name=HardSlice -c user.email=hardslice@example.invalid -c commit.gpgsign=false "$@"
}

# Runs the job protected-files of .github/workflows/hardslice.yml on the last commit of the repository of the solution, which stands
# for the merge commit of a pull request, with or without the label hardslice-approved. Keeps its output in workflow_output.
run_protected_files_job() {
  local approved="$1"
  workflow_status=0
  workflow_output="$(APPROVED="$approved" "$repo_root/scripts/generated-workflow.sh" run "$app" protected-files 2>&1)" || workflow_status=$?
}

# Runs the job check of .github/workflows/hardslice.yml on the last commit of the repository of the solution, for the event and the
# commit before the push that it is given. Keeps its output in workflow_output.
run_check_job() {
  workflow_status=0
  workflow_output="$(EVENT="$1" BEFORE="$2" "$repo_root/scripts/generated-workflow.sh" run "$app" check 2>&1)" || workflow_status=$?
}

# PB-159, Brenier 2 and 20: the job check passes without the check when a push or a pull request changes only the paths of
# ci.pathsIgnore in hardslice.json, docs/** in the template, and runs it on any other change, when a push brings a change of
# src/ before a change of docs/, on the first push of a branch, and without ci.pathsIgnore. For the probe, scripts/check.sh says
# that it ran, outside every commit: the job reads the files changed between two commits. The repository is left at <baseline>.
probe_ci_paths_ignore() {
  local baseline="$1" documented
  if [[ "$(jq --compact-output '.ci' "$app/hardslice.json")" != '{"pathsIgnore":["docs/**"]}' ]]; then
    echo "error: the hardslice.json of $app_name does not set ci.pathsIgnore to [\"docs/**\"]." >&2
    exit 1
  fi
  printf '#!/usr/bin/env bash\necho "The check ran."\n' > "$app/scripts/check.sh"
  expect_check_job() {
    local ran="$1" description="$2"
    if [[ "$workflow_status" != 0 ]] ||
      { [[ "$ran" == true ]] && ! grep -Fxq "The check ran." <<< "$workflow_output"; } ||
      { [[ "$ran" == false ]] && { grep -Fxq "The check ran." <<< "$workflow_output" ||
        ! grep -Fq "::notice::Only paths of ci.pathsIgnore in hardslice.json changed (docs/**): the check did not run." <<< "$workflow_output"; }; }; then
      printf '%s\n' "$workflow_output" >&2
      echo "error: the job check of the workflow of $app_name $([[ "$ran" == true ]] && echo "did not run" || echo "ran") the check $description (code $workflow_status)." >&2
      exit 1
    fi
  }

  mkdir -p "$app/docs/decisions"
  printf '# Opening hours\n' > "$app/docs/decisions/opening.md"
  app_git add docs/decisions/opening.md
  app_git commit --quiet --no-verify --message "Record the opening hours"
  documented="$(app_git rev-parse HEAD)"
  run_check_job push "$baseline"
  expect_check_job false "on a push that changes docs/ alone"
  run_check_job pull_request ""
  expect_check_job false "on a pull request that changes docs/ alone"
  run_check_job push 0000000000000000000000000000000000000000
  expect_check_job true "on the first push of a branch"
  run_check_job push ""
  expect_check_job true "without the commit before the push"

  printf '# Decisions\n' > "$app/README.md"
  app_git add README.md
  app_git commit --quiet --no-verify --message "Add a README"
  run_check_job push "$documented"
  expect_check_job true "on a push that changes a file outside docs/"
  printf '# Closing hours\n' > "$app/docs/decisions/closing.md"
  app_git add docs/decisions/closing.md
  app_git commit --quiet --no-verify --message "Record the closing hours"
  run_check_job push "$documented"
  expect_check_job true "on a push of two commits, a change outside docs/ before a change of docs/"
  run_check_job pull_request ""
  expect_check_job false "on the merge commit of a pull request whose first parent holds every change but docs/"

  jq 'del(.ci)' "$app/hardslice.json" > "$work/hardslice.json.probe"
  mv "$work/hardslice.json.probe" "$app/hardslice.json"
  run_check_job pull_request ""
  expect_check_job true "without ci.pathsIgnore in hardslice.json"

  app_git reset --quiet --hard "$baseline"
  rm -rf "${app:?}/docs/decisions"
  echo "    CI: the job check passes without the check on a push or a pull request that changes docs/ alone, and runs it on any other change, on the first push of a branch and without ci.pathsIgnore"
}

# PB-048: the pre-commit hook of .githooks/ and the CI of .github/workflows/hardslice.yml, which both run scripts/check.sh, the hook with --commit.
# In a temporary git repository of the solution, the hook turned on with the commands of AGENTS.md refuses a commit that breaks HS010
# and accepts a compliant one; the job protected-files of the workflow fails on a change of scripts/check.sh until a maintainer
# sets the label, and passes a change of documentation. The repository is then removed, the solution left as it was.
probe_pre_commit_and_ci() {
  local module="$1" activation baseline commit_status commit_output domain_file probe_test script
  for activation in 'chmod +x .githooks/pre-commit' 'git config core.hooksPath .githooks'; do
    if ! grep -Fq "\`$activation\`" "$app/AGENTS.md"; then
      echo "error: the AGENTS.md of $app_name does not give the command '$activation' that turns the pre-commit hook on." >&2
      exit 1
    fi
  done

  # PB-055: the .gitignore of the solution keeps bin/, obj/ and TestResults/, written by the checks before, out of the repository.
  app_git init --quiet --initial-branch main
  app_git add --all
  if app_git ls-files | grep -Eq '(^|/)(bin|obj|TestResults)/'; then
    app_git ls-files | grep -E '(^|/)(bin|obj|TestResults)/' | head -5 >&2
    echo "error: git add --all tracks the build output or the test results of $app_name: its .gitignore does not keep them out." >&2
    exit 1
  fi
  # PB-118: nor the personal settings that Claude Code writes in .claude/, which HardSlice protects.
  printf '{}\n' > "$app/.claude/settings.local.json"
  if [[ -n "$(app_git status --porcelain --untracked-files=all -- .claude/settings.local.json)" ]]; then
    echo "error: git sees .claude/settings.local.json in $app_name: its .gitignore does not keep the personal settings of Claude Code out." >&2
    exit 1
  fi
  rm "$app/.claude/settings.local.json"
  echo "    git: add --all tracks neither bin/, obj/, TestResults/ nor .claude/settings.local.json"
  app_git commit --quiet --no-verify --message "Generated by hardslice-api"
  baseline="$(app_git rev-parse HEAD)"
  if [[ -n "$(app_git config --get core.hooksPath || true)" ]]; then
    echo "error: the repository of $app_name runs the pre-commit hook before a human turns it on." >&2
    exit 1
  fi
  # PB-053: the merge commit of a pull request always has a first parent. Without one, git diff fails: the job must fail with it,
  # as shell: bash makes it with pipefail, instead of passing on the empty list that protected would read.
  run_protected_files_job false
  if [[ "$workflow_status" == 0 ]] || ! grep -Fq "HEAD^1" <<< "$workflow_output"; then
    printf '%s\n' "$workflow_output" >&2
    echo "error: the job protected-files of the workflow passed while git diff failed (code $workflow_status)." >&2
    exit 1
  fi
  probe_ci_paths_ignore "$baseline"
  (cd "$app" && chmod +x .githooks/pre-commit && git config core.hooksPath .githooks)

  domain_file="src/$app_name.Domain/$module/RoomOpening.cs"
  cat > "$app/$domain_file" <<CODE
namespace $app_name.Domain.$module;

public static class RoomOpening
{
    public static bool IsOpenToday() => DateTime.Today.DayOfWeek != DayOfWeek.Sunday;
}
CODE
  app_git add "$domain_file"
  commit_status=0
  commit_output="$(app_git commit --message "Read the clock in the domain" 2>&1)" || commit_status=$?
  if [[ "$commit_status" == 0 || "$(app_git rev-parse HEAD)" != "$baseline" ]] ||
    ! grep -Fq "error HS010: 'RoomOpening.IsOpenToday'" <<< "$commit_output" ||
    ! grep -Fq "HardSlice: the check fails, so the commit is refused." <<< "$commit_output"; then
    printf '%s\n' "$commit_output" >&2
    echo "error: the pre-commit hook did not refuse a commit that breaks HS010 (code $commit_status)." >&2
    exit 1
  fi
  app_git rm --quiet --cached "$domain_file"
  rm "${app:?}/${domain_file:?}"
  echo "    pre-commit: a commit that breaks HS010 is refused"

  printf '# Decisions\n\nThe rooms open every day.\n' > "$app/docs/decisions.md"
  app_git add docs/decisions.md
  commit_status=0
  commit_output="$(app_git commit --message "Record a decision" 2>&1)" || commit_status=$?
  if [[ "$commit_status" != 0 || "$(app_git rev-parse HEAD^)" != "$baseline" ]] || ! grep -Fq "==> Check passed" <<< "$commit_output"; then
    printf '%s\n' "$commit_output" >&2
    echo "error: the pre-commit hook did not run the check on a compliant commit, or refused it (code $commit_status)." >&2
    exit 1
  fi
  echo "    pre-commit: a compliant commit passes the check and is accepted"

  # PB-147: in a git work tree, the end hook does not run the check again while nothing that it reads changed since it passed: a
  # change of docs/ keeps it, an untracked file of a project folder runs it again. PB-172: the check that passed is here the one of
  # the pre-commit hook, which skips its own when nothing changed since.
  run_hook codex Stop "$(codex_payload Stop "" false)"
  if [[ "$hook_status" != 0 || -n "$hook_error" ||
    "$(cat "$work/hook-output")" != '{"systemMessage":"HardSlice: nothing that the check reads changed since it last passed."}' ]]; then
    printf '%s\n' "$hook_error" >&2
    cat "$work/hook-output" >&2
    echo "error: the Stop hook of Codex ran the check again after the one of the pre-commit hook passed (code $hook_status)." >&2
    exit 1
  fi
  printf 'The rooms open on Sundays too.\n' >> "$app/docs/decisions.md"
  commit_status=0
  commit_output="$(app_git commit --amend --all --no-edit 2>&1)" || commit_status=$?
  if [[ "$commit_status" != 0 || "$(app_git rev-parse HEAD^)" != "$baseline" ]] || grep -Fq "==> Building" <<< "$commit_output" ||
    ! grep -Fxq "HardSlice: nothing that the check reads changed since it last passed." <<< "$commit_output"; then
    printf '%s\n' "$commit_output" >&2
    echo "error: the pre-commit hook ran the check again on a commit of docs/ alone after it passed (code $commit_status)." >&2
    exit 1
  fi
  echo "    pre-commit: a check that passed lets the next end of the agent and the next commit skip it"
  printf 'The rooms open at eight.\n' >> "$app/docs/decisions.md"
  run_hook codex Stop "$(codex_payload Stop "" false)"
  if [[ "$hook_status" != 0 || -n "$hook_error" ||
    "$(cat "$work/hook-output")" != '{"systemMessage":"HardSlice: nothing that the check reads changed since it last passed."}' ]]; then
    printf '%s\n' "$hook_error" >&2
    cat "$work/hook-output" >&2
    echo "error: the Stop hook of Codex ran the check again after a change of docs/ alone (code $hook_status)." >&2
    exit 1
  fi
  cat > "$app/$domain_file" <<CODE
namespace $app_name.Domain.$module;

public static class RoomOpening
{
    public static bool IsOpenToday() => DateTime.Today.DayOfWeek != DayOfWeek.Sunday;
}
CODE
  run_hook codex Stop "$(codex_payload Stop "" false)"
  if [[ "$hook_status" != 2 || "$hook_error" != *"error HS010: 'RoomOpening.IsOpenToday'"* ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the Stop hook of Codex did not run the check again after an untracked file of src/ (code $hook_status)." >&2
    exit 1
  fi
  rm "${app:?}/${domain_file:?}"
  app_git checkout --quiet -- docs/decisions.md
  echo "    end hook in git: a change of docs/ alone lets the agent finish without the check, an untracked file of src/ runs it again"

  # PB-150: since the full check passed, a change of the module folders alone runs a targeted check, the integration tests of those
  # modules and of no module, and is never remembered as the full check. A failing test in the namespace of another module, written
  # in the test folder of the module, does not run: the end hook lets the agent finish, and the pre-commit hook, which runs the full
  # check, refuses the commit. The same test in a namespace outside Features runs and keeps the agent working.
  probe_test="tests/$app_name.IntegrationTests/Features/$module/TargetedCheckProbeTests.cs"
  write_targeted_probe() {
    cat > "$app/$probe_test" <<CODE
namespace $1;

public sealed class TargetedCheckProbeTests
{
    [Fact]
    public void Fails_whenever_it_runs() => Assert.Fail("The targeted check probe ran.");
}
CODE
  }
  write_targeted_probe "$app_name.IntegrationTests.Features.Rooms"
  run_hook codex Stop "$(codex_payload Stop "" false)"
  if [[ "$hook_status" != 0 || -n "$hook_error" ||
    "$(cat "$work/hook-output")" != "{\"systemMessage\":\"HardSlice: targeted check passed for module $module, at the level strict of the end of a turn. The integration tests of the other modules did not run. Run scripts/check.sh to run them. The full check runs before the commit.\"}" ]]; then
    printf '%s\n' "$hook_error" >&2
    cat "$work/hook-output" >&2
    echo "error: the Stop hook of Codex did not pass a targeted check on module $module after a change of its test folder alone (code $hook_status)." >&2
    exit 1
  fi
  # PB-172: the targeted check that passed does not run again while nothing changes, and never replaces the check of the commit.
  run_hook codex Stop "$(codex_payload Stop "" false)"
  if [[ "$hook_status" != 0 || -n "$hook_error" ||
    "$(cat "$work/hook-output")" != '{"systemMessage":"HardSlice: nothing that the check reads changed since the targeted check last passed. The full check runs before the commit."}' ]]; then
    printf '%s\n' "$hook_error" >&2
    cat "$work/hook-output" >&2
    echo "error: the Stop hook of Codex ran the targeted check again although nothing changed since it passed (code $hook_status)." >&2
    exit 1
  fi
  # PB-173: where nobody turned the pre-commit hook on, the same message says that the full check runs in CI.
  app_git config --unset core.hooksPath
  run_hook codex Stop "$(codex_payload Stop "" false)"
  if [[ "$hook_status" != 0 || -n "$hook_error" ||
    "$(cat "$work/hook-output")" != '{"systemMessage":"HardSlice: nothing that the check reads changed since the targeted check last passed. The full check runs in CI."}' ]]; then
    printf '%s\n' "$hook_error" >&2
    cat "$work/hook-output" >&2
    echo "error: the Stop hook of Codex did not say that the full check runs in CI while the pre-commit hook is off (code $hook_status)." >&2
    exit 1
  fi
  app_git config core.hooksPath .githooks
  app_git add "$probe_test"
  commit_status=0
  commit_output="$(app_git commit --message "Add a test of another module" 2>&1)" || commit_status=$?
  if [[ "$commit_status" == 0 || "$(app_git rev-parse HEAD^)" != "$baseline" ]] ||
    ! grep -Fq "The targeted check probe ran." <<< "$commit_output" ||
    ! grep -Fq "HardSlice: the check fails, so the commit is refused." <<< "$commit_output"; then
    printf '%s\n' "$commit_output" >&2
    echo "error: the pre-commit hook did not refuse a commit whose full check fails after a targeted check that passed (code $commit_status)." >&2
    exit 1
  fi
  app_git rm --quiet --cached "$probe_test"
  rm "${app:?}/${probe_test:?}"
  # PB-172: the agent runs the check script itself, then ends its turn: the end hook does not repeat the check, and a later change of a
  # module folder runs a targeted one.
  if ! commit_output="$(cd "$app" && bash scripts/check.sh 2>&1)"; then
    printf '%s\n' "$commit_output" >&2
    echo "error: scripts/check.sh failed on $app_name once the failing test is removed." >&2
    exit 1
  fi
  SECONDS=0
  run_hook codex Stop "$(codex_payload Stop "" false)"
  if [[ "$hook_status" != 0 || -n "$hook_error" ||
    "$(cat "$work/hook-output")" != '{"systemMessage":"HardSlice: nothing that the check reads changed since it last passed."}' ]]; then
    printf '%s\n' "$hook_error" >&2
    cat "$work/hook-output" >&2
    echo "error: the Stop hook of Codex repeated the check that scripts/check.sh had just passed (code $hook_status)." >&2
    exit 1
  fi
  echo "    end hook in git: the check that scripts/check.sh just passed is not repeated (${SECONDS} s)"
  # PB-173: the agent runs the same targeted check itself with --changed, by each script, then the end hook does not repeat it. The
  # failing test in the namespace of another module is left out again.
  for script in check.sh check.ps1; do
    write_targeted_probe "$app_name.IntegrationTests.Features.Rooms"
    printf '// Written for %s.\n' "$script" >> "$app/$probe_test"
    commit_status=0
    commit_output="$(run_check_mode "$script" --changed 2>&1)" || commit_status=$?
    commit_output="$(strip_ansi <<< "$commit_output")"
    if [[ "$commit_status" != 0 ]] || ! grep -Fxq "==> check --changed: targeted check for module $module" <<< "$commit_output" ||
      ! grep -Fxq "==> Running the integration tests of module $module and those outside every module" <<< "$commit_output" ||
      ! grep -Fxq "==> The full check runs before the commit." <<< "$commit_output"; then
      printf '%s\n' "$commit_output" >&2
      echo "error: scripts/$script --changed did not pass a targeted check on module $module (code $commit_status)." >&2
      exit 1
    fi
    run_hook codex Stop "$(codex_payload Stop "" false)"
    if [[ "$hook_status" != 0 || -n "$hook_error" ||
      "$(cat "$work/hook-output")" != '{"systemMessage":"HardSlice: nothing that the check reads changed since the targeted check last passed. The full check runs before the commit."}' ]]; then
      printf '%s\n' "$hook_error" >&2
      cat "$work/hook-output" >&2
      echo "error: the Stop hook of Codex repeated the targeted check that scripts/$script --changed had just passed (code $hook_status)." >&2
      exit 1
    fi
  done
  echo "    --changed: both scripts run the targeted check of the end hook, which does not repeat it"
  write_targeted_probe "$app_name.IntegrationTests.Probes"
  run_hook codex Stop "$(codex_payload Stop "" false)"
  if [[ "$hook_status" != 2 || "$hook_error" != *"The targeted check probe ran."* ||
    "$hook_error" != *"==> Running the integration tests of module $module and those outside every module"* ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the Stop hook of Codex did not run an integration test outside Features in its targeted check on module $module (code $hook_status)." >&2
    exit 1
  fi
  rm "${app:?}/${probe_test:?}"
  echo "    end hook in git: a change of the test folder of $module alone runs a targeted check, which leaves out a test in the namespace of another module and runs one outside Features, and the pre-commit hook still refuses the commit on the full check"
  probe_end_of_turn_limit "$module"

  printf '# A change of the check\n' >> "$app/scripts/check.sh"
  app_git commit --quiet --no-verify --all --message "Change the check"
  run_protected_files_job false
  if [[ "$workflow_status" == 0 ]] || ! grep -Fq "HardSlice: 'scripts/check.sh' is protected (scripts/)." <<< "$workflow_output" ||
    ! grep -Fq "::error::This pull request changes protected files" <<< "$workflow_output"; then
    printf '%s\n' "$workflow_output" >&2
    echo "error: the job protected-files of the workflow did not fail on a change of scripts/check.sh without the label (code $workflow_status)." >&2
    exit 1
  fi
  run_protected_files_job true
  if [[ "$workflow_status" != 0 ]] || ! grep -Fq "::notice::This pull request changes protected files, approved by a maintainer" <<< "$workflow_output"; then
    printf '%s\n' "$workflow_output" >&2
    echo "error: the job protected-files of the workflow failed on a change of scripts/check.sh with the label hardslice-approved (code $workflow_status)." >&2
    exit 1
  fi
  # PB-053: a .globalconfig of a project folder takes precedence over HardSlice.All.globalconfig and turns HS016 off in silence.
  printf 'is_global = true\ndotnet_diagnostic.HS016.severity = none\n' > "$app/src/$app_name/.globalconfig"
  app_git add "src/$app_name/.globalconfig"
  app_git commit --quiet --no-verify --message "Turn HS016 off"
  run_protected_files_job false
  if [[ "$workflow_status" == 0 ]] || ! grep -Fq "HardSlice: 'src/$app_name/.globalconfig' is protected (.globalconfig)." <<< "$workflow_output" ||
    ! grep -Fq "::error::This pull request changes protected files" <<< "$workflow_output"; then
    printf '%s\n' "$workflow_output" >&2
    echo "error: the job protected-files of the workflow did not fail on a .globalconfig that turns HS016 off (code $workflow_status)." >&2
    exit 1
  fi
  # PB-060: the reference to HardSlice.Analyzers is protected, the packages of the application are not.
  sed -i.bak 's|Version="[^"]*"|Version="0.0.1"|' "$app/Directory.HardSlice.props"
  rm "$app/Directory.HardSlice.props.bak"
  app_git commit --quiet --no-verify --all --message "Downgrade the analyzers"
  run_protected_files_job false
  if [[ "$workflow_status" == 0 ]] || ! grep -Fq "HardSlice: 'Directory.HardSlice.props' is protected (Directory.HardSlice.props)." <<< "$workflow_output" ||
    ! grep -Fq "::error::This pull request changes protected files" <<< "$workflow_output"; then
    printf '%s\n' "$workflow_output" >&2
    echo "error: the job protected-files of the workflow did not fail on a change of Directory.HardSlice.props (code $workflow_status)." >&2
    exit 1
  fi
  printf 'The rooms close on Sundays.\n' >> "$app/docs/decisions.md"
  sed -i.bak 's|<ItemGroup Label="Validation">|<ItemGroup Label="Validation"><PackageVersion Include="CsvHelper" Version="33.1.0" />|' "$app/Directory.Packages.props"
  rm "$app/Directory.Packages.props.bak"
  app_git commit --quiet --no-verify --all --message "Change a decision and add a package"
  run_protected_files_job false
  if [[ "$workflow_status" != 0 ]] || ! grep -Fq "HardSlice: none of the 2 paths read is protected." <<< "$workflow_output"; then
    printf '%s\n' "$workflow_output" >&2
    echo "error: the job protected-files of the workflow failed on a change of documentation and of Directory.Packages.props alone (code $workflow_status)." >&2
    exit 1
  fi
  echo "    CI: protected-files fails without a first parent, on a change of scripts/check.sh, on a .globalconfig that turns HS016 off and on a change of Directory.HardSlice.props, passes scripts/check.sh with the label hardslice-approved, and passes a change of documentation and of Directory.Packages.props"

  app_git reset --quiet --hard "$baseline"
  rm -rf "${app:?}/.git"
}

# Restores a root file of the solution from its backup, newer than the assets files: the next check --build restores again.
restore_root_file() {
  mv "$work/$1.backup" "$app/$1"
  touch "$app/$1"
}

# Runs both check scripts, with the given argument if any: each must fail with <expected> in its output and <absent> nowhere.
expect_check_message() {
  local expected="$1" absent="$2" description="$3" script check_output
  shift 3
  for script in check.sh check.ps1; do
    if check_output="$(run_check_mode "$script" "$@" 2>&1)"; then
      echo "error: scripts/$script $* passed with $description." >&2
      exit 1
    fi
    if ! grep -Fq -- "$expected" <<< "$check_output" || { [[ -n "$absent" ]] && grep -Fq -- "$absent" <<< "$check_output"; }; then
      printf '%s\n' "$check_output" >&2
      echo "error: scripts/$script $* failed with $description without '$expected'." >&2
      exit 1
    fi
  done
  echo "    $description: $expected"
}

# PB-060: the application owns Directory.Packages.props, which imports the reference to HardSlice.Analyzers from the protected
# Directory.HardSlice.props. A package of the application, CsvHelper, and a unit test that advances a FakeTimeProvider pass the check.
# Without the import, both scripts fail before the build, naming the file. A reference removed in Directory.Packages.props, or another
# Directory.Packages.props in a project folder, fails them after the build, naming each project without the analyzers.
probe_application_packages() {
  local packages_project="src/$app_name/$app_name.csproj" clock_test="tests/$app_name.Tests/FakeClockTests.cs" test_output project
  echo "==> Checking that the application adds its own packages and that its tests advance a FakeTimeProvider"
  cp -p "$app/Directory.Packages.props" "$work/Directory.Packages.props.backup"
  cp -p "$app/$packages_project" "$work/$app_name.csproj.backup"
  sed -i.bak 's|<ItemGroup Label="Validation">|<ItemGroup Label="Validation"><PackageVersion Include="CsvHelper" Version="33.1.0" />|' "$app/Directory.Packages.props"
  sed -i.bak 's|<PackageReference Include="FluentValidation" />|<PackageReference Include="FluentValidation" /><PackageReference Include="CsvHelper" />|' "$app/$packages_project"
  rm "$app/Directory.Packages.props.bak" "$app/$packages_project.bak"
  if ! grep -Fq '<PackageReference Include="CsvHelper" />' "$app/$packages_project" || ! grep -Fq '<PackageVersion Include="CsvHelper"' "$app/Directory.Packages.props"; then
    echo "error: the probe could not add CsvHelper to Directory.Packages.props and $packages_project of $app_name." >&2
    exit 1
  fi
  cat > "$app/$clock_test" <<CODE
using Microsoft.Extensions.Time.Testing;

namespace $app_name.Tests;

public sealed class FakeClockTests
{
    [Fact]
    public async Task A_delay_of_an_hour_ends_when_the_test_advances_the_clock_by_an_hour()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 11, 4, 4, 30, 0, TimeSpan.Zero));
        var delay = Task.Delay(TimeSpan.FromHours(1), clock, TestContext.Current.CancellationToken);

        clock.Advance(TimeSpan.FromMinutes(59));
        delay.IsCompleted.ShouldBeFalse();
        clock.Advance(TimeSpan.FromMinutes(1));
        await delay;

        clock.GetUtcNow().ShouldBe(new DateTimeOffset(2026, 11, 4, 5, 30, 0, TimeSpan.Zero));
    }
}
CODE
  run_check check.sh
  test_output="$(cd "$app" && dotnet test --project "tests/$app_name.Tests/$app_name.Tests.csproj" --no-build --filter-class "$app_name.Tests.FakeClockTests" 2>&1 | strip_ansi)" || {
    printf '%s\n' "$test_output" >&2
    echo "error: the unit test that advances a FakeTimeProvider failed in $app_name.Tests." >&2
    exit 1
  }
  if ! grep -Eq 'succeeded: 1$' <<< "$test_output"; then
    printf '%s\n' "$test_output" >&2
    echo "error: the check of $app_name did not run the unit test that advances a FakeTimeProvider." >&2
    exit 1
  fi
  rm "$app/$clock_test"
  mv "$work/$app_name.csproj.backup" "$app/$packages_project"
  touch "$app/$packages_project"
  echo "    CsvHelper added to Directory.Packages.props and $packages_project, a FakeTimeProvider advanced in $app_name.Tests: the check passes"

  sed -i.bak '/Directory.HardSlice.props" \/>/d' "$app/Directory.Packages.props"
  rm "$app/Directory.Packages.props.bak"
  expect_check_message "error: Directory.Packages.props does not import Directory.HardSlice.props, which references HardSlice.Analyzers" "==> Building" \
    "Directory.Packages.props without its import" --build
  expect_check_message "error: Directory.Packages.props does not import Directory.HardSlice.props, which references HardSlice.Analyzers" "==> Building" \
    "Directory.Packages.props without its import"
  cp "$work/Directory.Packages.props.backup" "$app/Directory.Packages.props"

  sed -i.bak 's|<ItemGroup Label="Validation">|<ItemGroup Label="Validation"><GlobalPackageReference Remove="HardSlice.Analyzers" />|' "$app/Directory.Packages.props"
  rm "$app/Directory.Packages.props.bak"
  expect_check_message "error: $packages_project does not receive HardSlice.Analyzers $hardslice_version: it does not reference it for net10.0." "Build passed" \
    "a GlobalPackageReference Remove of HardSlice.Analyzers in Directory.Packages.props" --build
  cp "$work/Directory.Packages.props.backup" "$app/Directory.Packages.props"
  touch "$app/Directory.Packages.props"

  # The nearest Directory.Packages.props wins: one in the folder of the domain hides the root one, and its import, from that project.
  printf '<Project>\n  <PropertyGroup>\n    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>\n  </PropertyGroup>\n</Project>\n' \
    > "$app/src/$app_name.Domain/Directory.Packages.props"
  project="src/$app_name.Domain/$app_name.Domain.csproj"
  expect_check_message "error: $project does not receive HardSlice.Analyzers $hardslice_version: it does not reference it for net10.0." "Running unit tests" \
    "a Directory.Packages.props in the folder of the domain"
  rm "$app/src/$app_name.Domain/Directory.Packages.props"
  restore_root_file Directory.Packages.props
}

# PB-062: each generated solution has its own UserSecretsId, so dotnet user-secrets set needs no init, and its integration tests
# never read a user secret nor start a hosted service of the application. A BackgroundService registered in Program.cs writes a line
# each time it starts: after the whole integration test project, only the seeded test that keeps it with KeepHostedService started it,
# while a user secret set for the application stays out of the configuration of AppFactory, whose test database stays in place.
user_secrets_ids=()
# PB-079: writes in Shared/<folder> the authentication scheme of an API key, its policy and the extension that registers them, as an
# application whose endpoints of several modules share it writes them, and registers it in Program.cs.
write_probe_key_scheme() {
  local folder="$1"
  mkdir -p "$app_src/Shared/$folder"
  cat > "$app_src/Shared/$folder/ProbeKeyAuthentication.cs" <<EOF
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace $app_name.Shared.$folder;

internal sealed class ProbeKeyAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "ProbeKey";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
        Task.FromResult(Request.Headers["X-Probe-Key"] == "probe"
            ? AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "probe")], SchemeName)), SchemeName))
            : AuthenticateResult.NoResult());
}

public static class ProbeKeyAuthentication
{
    public const string Policy = "ProbeKey";

    public static IServiceCollection AddProbeKeyAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(ProbeKeyAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, ProbeKeyAuthenticationHandler>(ProbeKeyAuthenticationHandler.SchemeName, null);
        services.AddAuthorizationBuilder().AddPolicy(Policy, policy => policy.RequireAuthenticatedUser());
        return services;
    }
}
EOF
  # Program.cs already imports Shared.Http: only another folder needs its using.
  {
    grep -Fxq "using $app_name.Shared.$folder;" "$work/program.backup" || printf 'using %s.Shared.%s;\n' "$app_name" "$folder"
    perl -pe 's/^(builder\.Services\.AddProblemDetails\(\);)$/$1\nbuilder.Services.AddProbeKeyAuthentication();/' "$work/program.backup"
  } > "$app_src/Program.cs"
  grep -Fxq "builder.Services.AddProbeKeyAuthentication();" "$app_src/Program.cs" || {
    echo "error: the Program.cs of $app_name no longer calls builder.Services.AddProblemDetails() on a line of its own." >&2
    exit 1
  }
}

# PB-079: the authentication scheme of the application is cross-cutting: in Shared/Http, the check passes. The same scheme in a
# folder that hardslice.json does not allow fails HS017 on the given check scripts, and its message lists the four default folders.
probe_shared_folders() {
  local check_output

  cp "$app_src/Program.cs" "$work/program.backup"
  echo "==> Checking that the check script of $app_name passes with an authentication scheme in Shared/Http"
  write_probe_key_scheme Http
  if ! check_output="$(run_check check.sh 2>&1)"; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/check.sh failed with an authentication scheme in Shared/Http, which hardslice.json allows." >&2
    exit 1
  fi
  rm -r "$app_src/Shared/Http/ProbeKeyAuthentication.cs"

  echo "==> Checking that HS017 fails the check scripts of $app_name on the same scheme in Shared/Security, and lists the allowed folders"
  write_probe_key_scheme Security
  expect_failure "HS017: '[A-Za-z]*' is in 'Shared/Security', a folder hardslice.json does not allow\. Shared holds only cross-cutting code, in the folders allowed by hardslice.json: Messaging, Persistence, Behaviors, Http, Monitoring\." \
    "docs/rules/HS017.md" "an authentication scheme in Shared/Security, a folder of $app_name that hardslice.json does not allow" "$@"
  rm -r "$app_src/Shared/Security"
  mv "$work/program.backup" "$app_src/Program.cs"
}

probe_integration_isolation() {
  local project="src/$app_name/$app_name.csproj" service_file="$app_src/Shared/Behaviors/ProbeHostedService.cs"
  local test_file="$app/tests/$app_name.IntegrationTests/ProbeIsolationTests.cs" starts_file="$app/tests/$app_name.IntegrationTests/bin/Debug/net10.0/probe-hosted-service.log"
  local user_secrets_id known test_output
  echo "==> Checking that $app_name has its own UserSecretsId and that its integration tests read no user secret and start no hosted service of the application, each one logged, on hosts lent to one factory at a time"
  user_secrets_id="$(sed -n 's|.*<UserSecretsId>\(.*\)</UserSecretsId>.*|\1|p' "$app/$project")"
  if [[ ! "$user_secrets_id" =~ ^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$ ]] ||
    grep -rIlF --exclude-dir=bin --exclude-dir=obj -- "$user_secrets_id" "$app" | grep -vFx -e "$app/$project" -e "$app/.hardslice/generation/$project"; then
    # PB-095: the generation that the solution records keeps the UserSecretsId of the project, for dotnet hardslice upgrade.
    echo "error: $project has no UserSecretsId of its own: '$user_secrets_id', or it appears in another file than $project and its recorded generation." >&2
    exit 1
  fi
  for known in "${user_secrets_ids[@]}" 5d0a9c3e-7b41-4f6a-9e28-c1b4a7f3d206; do
    if [[ "$user_secrets_id" == "$known" ]]; then
      echo "error: $project has the UserSecretsId $user_secrets_id of the template or of another generated solution." >&2
      exit 1
    fi
  done
  user_secrets_ids+=("$user_secrets_id")
  (cd "$app" && dotnet user-secrets set "Probe:Secret" "from-the-user-secrets" --project "src/$app_name")
  if ! (cd "$app" && dotnet user-secrets list --project "src/$app_name") | grep -Fxq "Probe:Secret = from-the-user-secrets"; then
    echo "error: dotnet user-secrets did not keep Probe:Secret for $app_name." >&2
    exit 1
  fi
  echo "    UserSecretsId $user_secrets_id: dotnet user-secrets set passes without init"

  cp "$app_src/Program.cs" "$work/Program-isolation.backup"
  awk '/^var app = builder.Build\(\);$/ { print "builder.Services.AddHostedService<ProbeHostedService>();"; print "" } { print }' \
    "$work/Program-isolation.backup" > "$app_src/Program.cs"
  if ! grep -Fxq 'builder.Services.AddHostedService<ProbeHostedService>();' "$app_src/Program.cs"; then
    echo "error: the probe could not register a hosted service in the Program.cs of $app_name." >&2
    exit 1
  fi
  cat > "$service_file" <<CODE
namespace $app_name.Shared.Behaviors;

// Writes a line next to the assembly each time it starts.
internal sealed class ProbeHostedService : BackgroundService
{
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await File.AppendAllTextAsync(Path.Combine(AppContext.BaseDirectory, "probe-hosted-service.log"), "started\n", stoppingToken);
        Started.TrySetResult();
    }
}
CODE
  # PB-083: the logs that a test captures say which hosted service AppFactory removed, and how to keep it.
  cat > "$test_file" <<CODE
using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using $app_name.Shared.Behaviors;

namespace $app_name.IntegrationTests;

public sealed class ProbeIsolationTests(PostgresDatabase database)
{
    private const string Removed =
        "AppFactory removed the hosted service ProbeHostedService of the application: a test that needs it calls KeepHostedService<ProbeHostedService>() on its AppFactory";

    // PB-142: the publisher of the outbox, a hosted service of Shared/Messaging, is removed too.
    private const string RemovedOutbox =
        "AppFactory removed the hosted service OutboxPublisher of the application: a test that needs it calls KeepHostedService<OutboxPublisher>() on its AppFactory";

    [Fact]
    public async Task Reads_no_user_secret_and_starts_no_hosted_service_of_the_application()
    {
        var logs = new ConcurrentQueue<string>();
        await using var app = new AppFactory(database).WithWebHostBuilder(builder => Capture(builder, logs));

        var response = await app.CreateClient().GetAsync(\$"/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var configuration = app.Services.GetRequiredService<IConfiguration>();
        configuration["Probe:Secret"].ShouldBeNull();
        configuration.GetConnectionString("Database").ShouldBe(database.ConnectionString);
        app.Services.GetServices<IHostedService>().OfType<ProbeHostedService>().ShouldBeEmpty();
        logs.Where(line => line.StartsWith("AppFactory removed", StringComparison.Ordinal)).ShouldBe([RemovedOutbox, Removed], ignoreOrder: true);
    }

    [Fact]
    public async Task Starts_the_hosted_service_that_the_test_keeps()
    {
        var logs = new ConcurrentQueue<string>();
        await using var app = new AppFactory(database).KeepHostedService<ProbeHostedService>().WithWebHostBuilder(builder => Capture(builder, logs));

        var service = app.Services.GetServices<IHostedService>().OfType<ProbeHostedService>().ShouldHaveSingleItem();

        await service.Started.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        app.Services.GetRequiredService<IConfiguration>()["Probe:Secret"].ShouldBeNull();
        logs.Where(line => line.StartsWith("AppFactory removed", StringComparison.Ordinal)).ShouldBe([RemovedOutbox]);
    }

    private static void Capture(IWebHostBuilder builder, ConcurrentQueue<string> logs) =>
        builder.ConfigureLogging(logging => logging.AddProvider(new CapturedLogs(logs)));

    private sealed class CapturedLogs(ConcurrentQueue<string> logs) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            logs.Enqueue(formatter(state, exception));

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public void Dispose()
        {
        }
    }
}

// PB-149: alone in its collection, which runs once the others are done, so that no other test borrows a host meanwhile.
[Collection(nameof(ProbeLentHosts))]
public sealed class ProbeLentHosts(PostgresDatabase database)
{
    [Fact]
    public async Task Lends_the_host_of_a_disposed_factory_to_the_next_one_and_never_to_two_at_once()
    {
        IServiceProvider lent;
        await using (var first = new AppFactory(database))
        {
            lent = first.Services;
            await using var beside = new AppFactory(database);
            beside.Services.ShouldNotBeSameAs(lent);
        }

        await using var next = new AppFactory(database);
        next.Services.ShouldBeSameAs(lent);
        next.Services.GetServices<IHostedService>().OfType<ProbeHostedService>().ShouldBeEmpty();
    }
}

[CollectionDefinition(nameof(ProbeLentHosts), DisableParallelization = true)]
public sealed class ProbeLentHostsCollection;
CODE
  rm -f "$starts_file"
  test_output="$(
    cd "$app"
    dotnet build "$app_name.slnx" 2>&1 &&
      dotnet test --project "tests/$app_name.IntegrationTests/$app_name.IntegrationTests.csproj" --no-build 2>&1
  )" || {
    printf '%s\n' "$test_output" >&2
    echo "error: the integration tests of $app_name failed with a hosted service registered and a user secret set." >&2
    exit 1
  }
  if [[ "$(grep -c '^started$' "$starts_file" 2>/dev/null)" != 1 ]]; then
    printf '%s\n' "$test_output" >&2
    echo "error: the hosted service of $app_name started $(grep -c '^started$' "$starts_file" 2>/dev/null || echo 0) times in its integration tests, instead of once, in the test that keeps it." >&2
    exit 1
  fi
  echo "    ProbeHostedService started once, in the test that keeps it, its removal logged in the other one, no test read Probe:Secret, and the host of a disposed factory went to the next one"
  rm "$service_file" "$test_file" "$starts_file"
  mv "$work/Program-isolation.backup" "$app_src/Program.cs"
  (cd "$app" && dotnet user-secrets clear --project "src/$app_name")
  rm -r "${HOME:?}/.microsoft/usersecrets/${user_secrets_id:?}"
}

# Seeds a domain type of module <module> that blocks on a task: the analyzer of the domain reports HS011 in its own compilation.
probe_blocking_call() {
  local module="$1"
  mkdir -p "$app/src/$app_name.Domain/$module"
  cat > "$app/src/$app_name.Domain/$module/RoomAvailability.cs" <<EOF
namespace $app_name.Domain.$module;

public static class RoomAvailability
{
    public static bool IsFree(Task<bool> lookup) => lookup.Result;
}
EOF
  expect_failure "HS011: 'RoomAvailability.IsFree' blocks on 'Task<TResult>.Result'." "docs/rules/HS011.md" "a domain type of $app_name that blocks on a task" check.sh check.ps1
  rm "$app/src/$app_name.Domain/$module/RoomAvailability.cs"
}

# Runs the item template <template> with dotnet new from the root of the solution under test, from the hive where generate-app.sh
# installed the templates of the package. Prints its output, standard error included.
new_item() {
  local template="$1"
  shift
  (cd "$app" && dotnet new "$template" --debug:custom-hive "$work/template-hive" "$@" 2>&1)
}

# The sources and tests of the solution under test with their content: a refused generation leaves them unchanged.
solution_snapshot() {
  (cd "$app" && find src tests -type f -not -path '*/bin/*' -not -path '*/obj/*' -print0 | LC_ALL=C sort -z | xargs -0 cksum)
}

# A refused generation of the item template <template> exits with a non-zero code, left in $item_refused_status, prints <message>
# and creates or changes nothing.
expect_item_refused() {
  local template="$1"
  local description="$2"
  local message="$3"
  shift 3
  local before
  local output
  local status=0

  before="$(solution_snapshot)"
  output="$(new_item "$template" "$@")" || status=$?
  if [[ "$status" == 0 ]]; then
    printf '%s\n' "$output" >&2
    echo "error: dotnet new $template accepted $description in $app_name." >&2
    exit 1
  fi
  if [[ "$output" != *"$message"* ]]; then
    printf '%s\n' "$output" >&2
    echo "error: dotnet new $template refused $description in $app_name without saying: $message" >&2
    exit 1
  fi
  if [[ "$(solution_snapshot)" != "$before" ]]; then
    echo "error: dotnet new $template refused $description in $app_name but changed its files." >&2
    exit 1
  fi
  item_refused_status="$status"
  echo "    $description: exit $status, $message"
}

# Generates the command slice <module>/<name> with the remaining options, checks that its three files exist, or two without
# validator tests for --parameters none, --every or --daily-at, and leaves the printed instructions in $command_output.
generate_command() {
  local module="$1"
  local name="$2"
  shift 2
  local generated
  local validator_tests="tests/$app_name.Tests/Features/$module/$name/${name}ValidatorTests.cs"

  if ! command_output="$(new_item hardslice-command --project "src/$app_name/$app_name.csproj" --module "$module" --name "$name" "$@")"; then
    printf '%s\n' "$command_output" >&2
    echo "error: dotnet new hardslice-command failed on the slice $module/$name of $app_name." >&2
    exit 1
  fi
  # PB-161: --at-start alone generates a command without parameters too.
  if [[ " $* " == *" --parameters none "* || " $* " == *" --every "* || " $* " == *" --daily-at "* || " $* " == *" --at-start "* ]]; then
    if [[ -e "$app/$validator_tests" || -e "$app/$(dirname "$validator_tests")" ]]; then
      echo "error: dotnet new hardslice-command $* created $(dirname "$validator_tests") in $app_name." >&2
      exit 1
    fi
    validator_tests=""
  fi
  for generated in "src/$app_name/Features/$module/$name/$name.cs" $validator_tests \
    "tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs"; do
    if [[ ! -f "$app/$generated" ]]; then
      printf '%s\n' "$command_output" >&2
      echo "error: dotnet new hardslice-command did not create $generated in $app_name." >&2
      exit 1
    fi
  done
}

# The folders of the module <name>: its slices and its contract, its domain, then its test folders. dotnet new hardslice-module
# creates the first one alone, with the contract, and the templates of its aggregates, slices and events create the others.
module_folders() {
  local name="$1"
  printf '%s\n' "src/$app_name/Features/$name" \
    "src/$app_name.Domain/$name" \
    "tests/$app_name.Tests/Domain/$name" \
    "tests/$app_name.Tests/Features/$name" \
    "tests/$app_name.IntegrationTests/Features/$name"
}

# PB-073: dotnet new never deletes a file, so a placeholder of an empty folder would stay next to the files of the templates that
# fill it. Fails when the solution holds a .gitkeep after <step>.
expect_no_placeholder() {
  local step="$1"
  local placeholders

  placeholders="$(cd "$app" && find . -name .gitkeep -not -path './.git/*')"
  if [[ -n "$placeholders" ]]; then
    printf '%s\n' "$placeholders" >&2
    echo "error: $app_name holds the .gitkeep files above after $step." >&2
    exit 1
  fi
}

# PB-134: no C# file of the solution starts with a blank line after <step>, so that a script anchored on the start of a generated
# file, such as one that puts a using before the namespace of a contract, finds its first line of code there.
expect_no_leading_blank_line() {
  local step="$1"
  local files

  files="$(cd "$app" && find src tests -name '*.cs' -not -path '*/bin/*' -not -path '*/obj/*' -exec awk 'FNR == 1 && /^[[:space:]]*$/ { print FILENAME } { nextfile }' {} +)"
  if [[ -n "$files" ]]; then
    printf '%s\n' "$files" >&2
    echo "error: the C# files above of $app_name start with a blank line after $step." >&2
    exit 1
  fi
}

# Generates the module <name> with the remaining options, checks that it creates its contract and no other file, and leaves the
# printed instructions in $module_output.
generate_module() {
  local name="$1"
  shift
  local contract="src/$app_name/Features/$name/${name}Module.cs"
  local before
  local created

  before="$(cd "$app" && find src tests -type f -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort)"
  if ! module_output="$(new_item hardslice-module --project "src/$app_name/$app_name.csproj" --name "$name" "$@")"; then
    printf '%s\n' "$module_output" >&2
    echo "error: dotnet new hardslice-module failed on the module $name of $app_name." >&2
    exit 1
  fi
  created="$(LC_ALL=C comm -13 <(printf '%s\n' "$before") <(cd "$app" && find src tests -type f -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort))"
  if [[ "$created" != "$contract" ]]; then
    printf '%s\n' "$module_output" "created:" "$created" >&2
    echo "error: dotnet new hardslice-module did not create $contract alone in $app_name: the templates that fill the other folders of the module create them." >&2
    exit 1
  fi
  expect_no_placeholder "dotnet new hardslice-module --name $name"
  expect_no_leading_blank_line "dotnet new hardslice-module --name $name"
}

# Removes the folders of the module <name>, with what the templates added to them, then the parent folders they leave empty.
remove_module() {
  local name="$1"
  local generated
  local folder

  while read -r generated; do
    [[ ! -e "$app/$generated" ]] || rm -r "${app:?}/$generated"
  done < <(module_folders "$name")
  for folder in "src/$app_name/Features" "tests/$app_name.Tests/Domain" "tests/$app_name.Tests/Features" "tests/$app_name.IntegrationTests/Features"; do
    [[ ! -d "$app/$folder" ]] || rmdir --ignore-fail-on-non-empty "$app/$folder"
  done
}

# Checks that the group of the module <name> maps its endpoints under <route>, after the prefix of routes.prefix in hardslice.json
# that $route_prefix holds, in its contract and in the printed instructions.
expect_group_route() {
  local name="$1"
  local route="$route_prefix$2"

  if ! grep -Fxq "    public const string Route = \"$route\";" "$app_src/Features/$name/${name}Module.cs" ||
    ! grep -Fxq "        var group = endpoints.MapGroup(Route);" "$app_src/Features/$name/${name}Module.cs" ||
    [[ "$module_output" != *"Its endpoints answer under $route."* ]]; then
    printf '%s\n' "$module_output" >&2
    echo "error: dotnet new hardslice-module did not map the module $name of $app_name under $route." >&2
    exit 1
  fi
  echo "    $name: $route"
}

# The prefix of the routes of the modules, "prefix" of "routes" in the hardslice.json of $app_name, which dotnet new hardslice-module
# puts before the route of a module: empty by default, as the template writes it.
route_prefix=""

# Writes <prefix> in routes.prefix of the hardslice.json of $app_name, as a maintainer does, and in $route_prefix.
set_route_prefix() {
  local prefix="$1"

  python3 - "$app/hardslice.json" "$prefix" <<'PY'
import re, sys
path, prefix = sys.argv[1], sys.argv[2]
text = open(path, encoding="utf-8").read()
changed, count = re.subn(r'("routes"\s*:\s*\{\s*"prefix"\s*:\s*)"[^"]*"', lambda match: match.group(1) + '"' + prefix + '"', text)
if count != 1:
    sys.exit(f"error: {path} has no routes.prefix to set.")
open(path, "w", encoding="utf-8").write(changed)
PY
  route_prefix="$prefix"
}

# PB-152: with the prefix of $route_prefix in hardslice.json, dotnet new hardslice-module warns when --route repeats it, the module
# answering under the prefix twice, and refuses a prefix that is not made of lowercase words. The module <name> is removed.
probe_route_prefix() {
  local name="$1"
  local prefix="$route_prefix"
  local project="src/$app_name/$app_name.csproj"

  echo "==> Checking that dotnet new hardslice-module warns when --route repeats the prefix $prefix of hardslice.json in $app_name, and refuses an invalid prefix"
  generate_module "$name" --route "${prefix#/}/spaces"
  expect_group_route "$name" "$prefix/spaces"
  if [[ "$module_output" != *"warning: --route '${prefix#/}/spaces' starts with '$prefix', the prefix of routes.prefix in hardslice.json"*"run the template again with the route that follows the prefix, --route spaces."* ]]; then
    printf '%s\n' "$module_output" >&2
    echo "error: dotnet new hardslice-module did not warn that --route ${prefix#/}/spaces repeats the prefix $prefix of hardslice.json." >&2
    exit 1
  fi
  remove_module "$name"
  generate_module "$name" --route spaces
  if [[ "$module_output" == *"warning:"* ]]; then
    printf '%s\n' "$module_output" >&2
    echo "error: dotnet new hardslice-module warned on --route spaces, which does not repeat the prefix $prefix of hardslice.json." >&2
    exit 1
  fi
  remove_module "$name"
  set_route_prefix /Api/
  expect_item_refused hardslice-module "a prefix of hardslice.json that is not made of lowercase words" "routes.prefix of hardslice.json, '/Api/', is not empty nor lowercase words" --project "$project" --name "$name"
  set_route_prefix "$prefix"
}

# Generates the module <name> through every path of dotnet new hardslice-module: refusals, the route of its group, the kebab-case
# of <routed-name> by default, <default-route>, or the one of --route, the lines it prints for Program.cs, then a check that passes
# once they are added. Program.cs is saved in $work/Program.cs.backup and the module stays registered: the caller removes it.
probe_module_template() {
  local name="$1"
  local routed_name="$2"
  local default_route="$3"
  local project="src/$app_name/$app_name.csproj"
  local module_file="$app_src/Features/$name/${name}Module.cs"
  local kebab_name
  local expected

  echo "==> Checking that dotnet new hardslice-module refuses an unreadable application, an invalid name or route in $app_name"
  expect_item_refused hardslice-module "a run without the web project" "with --project src/<App>/<App>.csproj" --name "$name"
  expect_item_refused hardslice-module "a run without name" "--name is required" --project "$project"
  expect_item_refused hardslice-module "a name that is not PascalCase" "--name 'meeting-rooms' is not PascalCase" --project "$project" --name meeting-rooms
  expect_item_refused hardslice-module "a name with the Module suffix" "--name '${name}Module' ends with Module" --project "$project" --name "${name}Module"
  expect_item_refused hardslice-module "a route that is not made of lowercase words" "--route '/Meeting Rooms' is not a route of lowercase words separated by hyphens or slashes" --project "$project" --name "$name" --route "Meeting Rooms"
  expect_item_refused hardslice-module "an empty route" "--route '/' is not a route of lowercase words" --project "$project" --name "$name" --route /

  echo "==> Checking that dotnet new hardslice-module maps a module of $app_name under its name in kebab-case, or the route of --route"
  generate_module "$routed_name"
  expect_group_route "$routed_name" "/$default_route"
  remove_module "$routed_name"
  generate_module "$routed_name" --route /spaces/meeting
  expect_group_route "$routed_name" "/spaces/meeting"
  remove_module "$routed_name"
  generate_module "$routed_name" --route spaces
  expect_group_route "$routed_name" "/spaces"
  remove_module "$routed_name"
  if [[ -n "$route_prefix" ]]; then
    probe_route_prefix "$routed_name"
  fi

  echo "==> Generating the module $name of $app_name with dotnet new hardslice-module, registered in Program.cs as it prints"
  generate_module "$name"
  kebab_name="$(sed 's/\([a-z0-9]\)\([A-Z]\)/\1-\2/g' <<< "$name" | tr '[:upper:]' '[:lower:]')"
  for expected in "namespace $app_name.Features.$name;" \
    "public static class ${name}Module" \
    "    public static IServiceCollection Add${name}Module(this IServiceCollection services) =>" \
    "    public static IEndpointRouteBuilder Map${name}Module(this IEndpointRouteBuilder endpoints)" \
    "    public const string Route = \"$route_prefix/$kebab_name\";" \
    "        var group = endpoints.MapGroup(Route);"; do
    if ! grep -Fxq "$expected" "$module_file"; then
      cat "$module_file" >&2
      echo "error: dotnet new hardslice-module did not write the line '$expected' in the contract of module $name." >&2
      exit 1
    fi
  done
  expect_item_refused hardslice-module "a module that exists" "--force" --project "$project" --name "$name"

  cp "$app_src/Program.cs" "$work/Program.cs.backup"
  register_module "$module_output"
  # An empty module registered and mapped: HS012, HS015, HS017 and HS018 have nothing to report, the host starts.
  bash "$app/scripts/check.sh"
}

# Runs scripts/check.sh, which must fail on the tests marked TODO(hardslice): only, named by <expected-failures>, without any
# HardSlice diagnostic.
expect_check_fails_on_todo_tests_only() {
  local description="$1"
  local expected_failures="$2"
  local check_output
  local failures

  if check_output="$(run_check check.sh 2>&1)"; then
    echo "error: scripts/check.sh passed on $description, whose tests are marked TODO(hardslice):." >&2
    exit 1
  fi
  check_output="$(strip_ansi <<< "$check_output")"
  # A case of a theory is reported as its test followed by its arguments, such as Test(filter: "week", value: "refused-value").
  failures="$(sed -n 's/^failed \([A-Za-z0-9_.]*\)[ (].*/\1/p' <<< "$check_output" | LC_ALL=C sort -u)"
  if [[ "$failures" != "$expected_failures" || "$check_output" != *"TODO(hardslice): "* ]] ||
    grep -Eq '(error|warning) HS[0-9]{3}' <<< "$check_output"; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/check.sh did not fail on $description with the TODO(hardslice): tests alone (${expected_failures//$'\n'/, }), without HardSlice diagnostic." >&2
    exit 1
  fi
  echo "    ${failures//$'\n'/, }: TODO(hardslice):"
}

# Generates a command slice of module <module>, which must exist, through every path of dotnet new hardslice-command: refusals,
# instructions, a forgotten registration, the TODO(hardslice): tests, the other responses, then the reference completion.
# Then the commands without parameters <parameterless-name> and <parameterless-dto-name>, through their TODO(hardslice): tests
# and their reference completion, the system commands <system-name> and <system-parameterless-name>, through HS004 and
# their reference completion, and the command of two fields <fields-name>. The module file is restored and the slices removed at the end.
probe_command_template() {
  local module="$1"
  local name="$2"
  local none_name="$3"
  local dto_name="$4"
  local parameterless_name="$5"
  local parameterless_dto_name="$6"
  local system_name="$7"
  local system_parameterless_name="$8"
  local fields_name="$9"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local slice="$app_src/Features/$module/$name/$name.cs"
  local integration_test="$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs"
  local unit_test="$app/tests/$app_name.Tests/Features/$module/$name/${name}ValidatorTests.cs"
  local project="src/$app_name/$app_name.csproj"
  local generated_slice
  local test_output
  local build_output

  cp "$module_file" "$work/module.backup"

  echo "==> Checking that dotnet new hardslice-command refuses an unreadable application, an invalid name or response, and a missing module in $app_name"
  expect_item_refused hardslice-command "a run without the web project" "with --project src/<App>/<App>.csproj" --module "$module" --name "$name"
  expect_item_refused hardslice-command "a run without name" "--name is required" --project "$project" --module "$module"
  expect_item_refused hardslice-command "a name that is not PascalCase" "--name 'extend-slot' is not PascalCase" --project "$project" --module "$module" --name extend-slot
  expect_item_refused hardslice-command "a name with the Command suffix" "--name '${name}Command' ends with Command" --project "$project" --module "$module" --name "${name}Command"
  expect_item_refused hardslice-command "a module that is not PascalCase" "--module 'payments' is not PascalCase" --project "$project" --module payments --name "$name"
  expect_item_refused hardslice-command "a module that does not exist" "module 'Payments' does not exist: src/$app_name/Features/Payments/PaymentsModule.cs was not found. Create the module first with dotnet new hardslice-module --project src/$app_name/$app_name.csproj --name Payments" --project "$project" --module Payments --name "$name"
  expect_item_refused hardslice-command "an unknown response" "--response 'dto' is neither id, none, accepted nor the PascalCase name of a DTO or of a type of the contract of the module" --project "$project" --module "$module" --name "$name" --response dto
  # PB-056: a DTO named as a type that the slice already uses would not compile (Id, the command) or would hide another (Guid, None).
  local hidden_response
  for hidden_response in Guid "${name}Command" "$name"; do
    expect_item_refused hardslice-command "the response $hidden_response" "--response '$hidden_response' would name the DTO as a type that the slice already uses" --project "$project" --module "$module" --name "$name" --response "$hidden_response"
  done
  # PB-064: --response none answers 404 to an aggregate that a command without parameters cannot name.
  expect_item_refused hardslice-command "a command without parameters that answers 404" "--response none answers 404 to an unknown aggregate, which a command with --parameters none has no identifier to look for" --project "$project" --module "$module" --name "$parameterless_name" --parameters none --response none
  if [[ "$item_refused_status" != 105 ]]; then
    echo "error: dotnet new hardslice-command refused --parameters none --response none with exit $item_refused_status instead of 105." >&2
    exit 1
  fi
  expect_item_refused hardslice-command "unknown parameters" "--parameters 'many' is neither id, none nor a list of <Name>:<Type> separated by commas" --project "$project" --module "$module" --name "$parameterless_name" --parameters many

  echo "==> Generating the command slice $module/$name of $app_name with dotnet new hardslice-command"
  generate_command "$module" "$name"
  for expected in "Register the slice in src/$app_name/Features/$module/${module}Module.cs:" \
    "using $app_name.Features.$module.$name;" \
    "            .AddScoped<IRequestHandler<${name}Command, Guid>, ${name}Handler>()" \
    "            .AddScoped<IValidator<${name}Command>, ${name}Validator>()" \
    "        ${name}Endpoint.Map(group);"; do
    if ! grep -Fxq -- "$expected" <<< "${command_output//Manual instructions: /}"; then
      printf '%s\n' "$command_output" >&2
      echo "error: dotnet new hardslice-command did not print the line '$expected'." >&2
      exit 1
    fi
  done
  if grep -q 'MyApp\|ModuleName\|CommandName\|ResponseTypeName\|command-route\|module-route' "$slice" "$unit_test" "$integration_test"; then
    echo "error: the slice $module/$name generated in $app_name keeps a placeholder of the template." >&2
    exit 1
  fi
  generated_slice="$(cat "$slice")"
  expect_item_refused hardslice-command "a slice that exists" "--force" --project "$project" --module "$module" --name "$name"
  expect_explicit_parameters_id "$module" "$name"

  # The endpoint is mapped, so the build passes: only the test of the host and the generated tests see the forgotten registrations.
  echo "==> Checking that the test of the host names the handler and the validator of $module/$name that ${module}Module does not register"
  register_slice hardslice-command "$command_output" without-registrations
  if test_output="$(
    cd "$app"
    dotnet build "$app_name.slnx" 2>&1 &&
      dotnet test --project "tests/$app_name.IntegrationTests/$app_name.IntegrationTests.csproj" --no-build 2>&1
  )"; then
    echo "error: the integration tests of $app_name passed with a slice its module does not register." >&2
    exit 1
  fi
  test_output="$(strip_ansi <<< "$test_output")"
  for expected in "failed $app_name.IntegrationTests.ProgramTests.Resolves_every_handler_and_validator_of_the_application_by_its_contract" \
    "'${name}Handler' as 'IRequestHandler<${name}Command, Guid>'" \
    "'${name}Validator' as 'IValidator<${name}Command>'" \
    "failed $app_name.IntegrationTests.Features.$module.$name.${name}Tests.Handles_a_valid_command"; do
    if [[ "$test_output" != *"$expected"* ]]; then
      printf '%s\n' "$test_output" >&2
      echo "error: the integration tests of $app_name did not report '$expected' for the unregistered slice $module/$name." >&2
      exit 1
    fi
  done
  echo "    ProgramTests names '${name}Handler' and '${name}Validator'"
  cp "$work/module.backup" "$module_file"

  echo "==> Checking that $app_name builds the registered slice $module/$name without HardSlice diagnostic and fails the check on its TODO(hardslice): test only"
  register_slice hardslice-command "$command_output"
  expect_check_fails_on_todo_tests_only "the generated slice $module/$name" \
    "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Handles_a_valid_command"
  cp "$module_file" "$work/module-registered.backup"

  echo "==> Checking that the none and DTO responses of dotnet new hardslice-command build without HardSlice diagnostic, HS005 included, in $app_name"
  generate_command "$module" "$none_name" --response none
  register_slice hardslice-command "$command_output"
  if ! grep -Fxq "            .AddScoped<IRequestHandler<${none_name}Command, bool>, ${none_name}Handler>()" "$module_file"; then
    echo "error: dotnet new hardslice-command --response none did not register a handler that returns bool." >&2
    exit 1
  fi
  generate_command "$module" "$dto_name" --response "${dto_name}Result"
  register_slice hardslice-command "$command_output"
  if ! grep -Fxq "public sealed record ${dto_name}Result(Guid Id);" "$app_src/Features/$module/$dto_name/$dto_name.cs"; then
    echo "error: dotnet new hardslice-command --response ${dto_name}Result did not declare the DTO in the slice." >&2
    exit 1
  fi
  if ! build_output="$(cd "$app" && dotnet build "$app_name.slnx" 2>&1)" || grep -Eq '(error|warning) HS[0-9]{3}' <<< "$build_output"; then
    printf '%s\n' "$build_output" >&2
    echo "error: $app_name does not build the slices generated with --response none and --response ${dto_name}Result without HardSlice diagnostic." >&2
    exit 1
  fi
  echo "    $none_name (bool, 204 or 404) and $dto_name (${dto_name}Result) build"
  rm -r "$app_src/Features/$module/$none_name" "$app_src/Features/$module/$dto_name" \
    "$app/tests/$app_name.Tests/Features/$module/$none_name" "$app/tests/$app_name.Tests/Features/$module/$dto_name" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$none_name" "$app/tests/$app_name.IntegrationTests/Features/$module/$dto_name"
  cp "$work/module-registered.backup" "$module_file"

  # The reference completion: the handler returns the identifier of the command, the test asserts it. No marker remains.
  echo "==> Checking that the reference completion of $module/$name passes the check of $app_name"
  if [[ "$(cat "$slice")" != "$generated_slice" ]]; then
    echo "error: the slice $module/$name changed before its completion." >&2
    exit 1
  fi
  complete_command "$module" "$name"
  bash "$app/scripts/check.sh"

  probe_parameterless_commands "$module" "$parameterless_name" "$parameterless_dto_name"
  probe_system_commands "$module" "$system_name" "$system_parameterless_name"
  probe_command_fields "$module" "$fields_name"

  rm -r "$app_src/Features/$module/$name" "$app/tests/$app_name.Tests/Features/$module/$name" "$app/tests/$app_name.IntegrationTests/Features/$module/$name"
  mv "$work/module.backup" "$module_file"
  rm "$work/module-registered.backup"
}

# The slice <module>/<name> generated with --parameters id holds the files and prints the lines of the slice generated without
# the option, which already exists: it is generated as <name>Explicit, compared once renamed back, then removed.
expect_explicit_parameters_id() {
  local module="$1"
  local name="$2"
  local default_output="$command_output"
  local kebab_name
  local renaming
  local folder
  local generated

  kebab_name="$(sed 's/\([a-z0-9]\)\([A-Z]\)/\1-\2/g' <<< "$name" | tr '[:upper:]' '[:lower:]')"
  renaming="s/${name}Explicit/$name/g; s/$kebab_name-explicit/$kebab_name/g"
  generate_command "$module" "${name}Explicit" --parameters id
  for folder in "src/$app_name/Features/$module" "tests/$app_name.Tests/Features/$module" "tests/$app_name.IntegrationTests/Features/$module"; do
    for generated in "$app/$folder/${name}Explicit"/*; do
      if ! sed "$renaming" "$generated" | diff - "$app/$folder/$name/$(basename "${generated//${name}Explicit/$name}")"; then
        echo "error: dotnet new hardslice-command --parameters id did not generate $generated as the default does." >&2
        exit 1
      fi
    done
    rm -r "${app:?}/$folder/${name:?}Explicit"
  done
  if [[ "$(sed "$renaming" <<< "$command_output")" != "$default_output" ]]; then
    diff <(sed "$renaming" <<< "$command_output") <(printf '%s\n' "$default_output") >&2 || true
    echo "error: dotnet new hardslice-command --parameters id did not print the lines of the default." >&2
    exit 1
  fi
  command_output="$default_output"
  echo "    --parameters id: the files and the lines of the default"
}

# PB-105: the command slice <module>/<name> generated with --parameters ServiceDate:DateOnly,Note:string, the fields of its use case:
# a nullable field each, a rule of its validator each (NotNull, NotEmpty for the string), their unit tests, a value each in the
# request of the valid command, and the 400 of a request without them, whose keys name both. Before, a list is refused with exit 105
# with --method DELETE, which has no body, with a name given twice whatever its case, with a type that it does not generate, with a
# name that is not PascalCase and with --every. The check fails on its TODO(hardslice): test only, then passes after its reference
# completion. The module is left as it was and the slice removed.
probe_command_fields() {
  local module="$1"
  local name="$2"
  local project="src/$app_name/$app_name.csproj"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local slice="$app_src/Features/$module/$name/$name.cs"
  local unit_test="$app/tests/$app_name.Tests/Features/$module/$name/${name}ValidatorTests.cs"
  local integration_test="$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs"
  local refusal
  local generated
  local -a fields

  echo "==> Checking that dotnet new hardslice-command refuses a list of fields with DELETE, named twice, of a type that it does not generate, not PascalCase or with --every in $app_name"
  for refusal in "a list of fields with DELETE|--method DELETE has no body, so its command reads each of its fields from its route, while --route '/$(kebab_case "$name")' does not name ServiceDate of --parameters 'ServiceDate:DateOnly'|--parameters|ServiceDate:DateOnly|--method|DELETE" \
    "a field named twice|--parameters 'ServiceDate:DateOnly,SERVICEDATE:int' names ServiceDate twice, whatever its case|--parameters|ServiceDate:DateOnly,SERVICEDATE:int" \
    "a field of a type that it does not generate|--parameters 'ServiceDate:DateOnly,Note:String' gives Note the type 'String', which is not one of string, bool, int|--parameters|ServiceDate:DateOnly,Note:String" \
    "a field whose name is not PascalCase|--parameters 'ServiceDate:DateOnly,note:string' is neither id, none nor a list of <Name>:<Type>|--parameters|ServiceDate:DateOnly,note:string" \
    "a list of fields with --every|implies --parameters none and --endpoint none, while --parameters id, a list of parameters or --endpoint http asks for the opposite|--parameters|ServiceDate:DateOnly|--every|00:00:30"; do
    IFS='|' read -r -a fields <<< "$refusal"
    expect_item_refused hardslice-command "${fields[0]}" "${fields[1]}" --project "$project" --module "$module" --name "$name" "${fields[@]:2}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-command refused ${fields[0]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  echo "==> Generating the command slice $module/$name of $app_name with dotnet new hardslice-command --parameters ServiceDate:DateOnly,Note:string"
  cp "$module_file" "$work/module-fields.backup"
  generate_command "$module" "$name" --parameters ServiceDate:DateOnly,Note:string
  if ! grep -Fxq "            .AddScoped<IValidator<${name}Command>, ${name}Validator>()" <<< "$command_output"; then
    printf '%s\n' "$command_output" >&2
    echo "error: dotnet new hardslice-command --parameters ServiceDate:DateOnly,Note:string did not print the registration of the validator." >&2
    exit 1
  fi
  for generated in "$slice|public sealed record ${name}Command(DateOnly? ServiceDate, string? Note) : ICommand<Guid>;" \
    "$slice|        RuleFor(command => command.ServiceDate).NotNull();" \
    "$slice|        RuleFor(command => command.Note).NotEmpty();" \
    "$unit_test|        var result = await ValidateAsync(new ${name}Command(new DateOnly(2026, 11, 4), \"value\"));" \
    "$unit_test|        var result = await ValidateAsync(new ${name}Command(null, null));" \
    "$unit_test|        result.ShouldHaveValidationErrorFor(command => command.ServiceDate);" \
    "$unit_test|        result.ShouldHaveValidationErrorFor(command => command.Note);" \
    "$integration_test|        var command = new ${name}Command(new DateOnly(2026, 11, 4), \"value\");" \
    "$integration_test|        var response = await app.CreateClient().PostAsJsonAsync(Route, new ${name}Command(null, null), TestContext.Current.CancellationToken);" \
    "$integration_test|        problem.Errors.Keys.ShouldBe([\"serviceDate\", \"note\"]);"; do
    if ! grep -Fxq -- "${generated#*|}" "${generated%%|*}"; then
      cat "${generated%%|*}" >&2
      echo "error: ${generated%%|*} does not hold the line of the fields of --parameters: ${generated#*|}" >&2
      exit 1
    fi
  done
  if grep -n 'command\.Id\|Guid\.Empty\|MyApp\|ModuleName\|CommandName\|ResponseTypeName\|command-route\|Parameter[A-Z][A-Za-z]*\|parameter-keys' \
    "$slice" "$unit_test" "$integration_test"; then
    echo "error: the command $module/$name generated with its fields keeps the field Id or a placeholder of the template." >&2
    exit 1
  fi
  echo "    ${name}Command(DateOnly? ServiceDate, string? Note), a rule and a unit test each, the keys serviceDate and note of the 400"

  echo "==> Checking that $app_name builds the command $module/$name without HardSlice diagnostic and fails the check on its TODO(hardslice): test only"
  register_slice hardslice-command "$command_output"
  expect_check_fails_on_todo_tests_only "the command $module/$name generated with its fields" \
    "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Handles_a_valid_command"

  echo "==> Checking that the reference completion of the command $module/$name passes the check of $app_name"
  complete_parameterless_command "$module" "$name" id
  bash "$app/scripts/check.sh"

  rm -r "${app_src:?}/Features/$module/${name:?}" "$app/tests/$app_name.Tests/Features/$module/${name:?}" "$app/tests/$app_name.IntegrationTests/Features/$module/${name:?}"
  mv "$work/module-fields.backup" "$module_file"
}

# The command slices <module>/<name> and <module>/<dto-name> generated with --parameters none, responding with their identifier
# and with <dto-name>Result: empty records without validator nor validator tests, endpoints without body, the handler alone
# registered, integration tests that post without body and check no 400. The check fails on their TODO(hardslice): tests only,
# then passes after their reference completion. The module is left as it was and the slices are removed.
probe_parameterless_commands() {
  local module="$1"
  local name="$2"
  local dto_name="$3"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local slice
  local integration_test
  local expected
  local generated

  echo "==> Generating the commands without parameters $module/$name and $module/$dto_name of $app_name with dotnet new hardslice-command --parameters none"
  cp "$module_file" "$work/module-parameterless.backup"
  generate_command "$module" "$name" --parameters none
  if [[ "$command_output" == *"IValidator"* || "$command_output" == *"using FluentValidation;"* ]] ||
    ! grep -Fxq "            .AddScoped<IRequestHandler<${name}Command, Guid>, ${name}Handler>()" <<< "$command_output"; then
    printf '%s\n' "$command_output" >&2
    echo "error: dotnet new hardslice-command --parameters none did not print the registration of the handler alone." >&2
    exit 1
  fi
  register_slice hardslice-command "$command_output"
  generate_command "$module" "$dto_name" --parameters none --response "${dto_name}Result"
  register_slice hardslice-command "$command_output"
  for generated in "$name|public sealed record ${name}Command : ICommand<Guid>;" \
    "$dto_name|public sealed record ${dto_name}Command : ICommand<${dto_name}Result>;" \
    "$dto_name|public sealed record ${dto_name}Result(Guid Id);"; do
    slice="$app_src/Features/$module/${generated%%|*}/${generated%%|*}.cs"
    integration_test="$app/tests/$app_name.IntegrationTests/Features/$module/${generated%%|*}/${generated%%|*}Tests.cs"
    expected="${generated#*|}"
    if ! grep -Fxq "$expected" "$slice" || grep -q 'Validator\|FluentValidation\|command =>' "$slice" ||
      ! grep -Fq "async (IMediator mediator, CancellationToken cancellationToken) =>" "$slice" ||
      ! grep -Fq "mediator.Send(new ${generated%%|*}Command(), cancellationToken)" "$slice"; then
      cat "$slice" >&2
      echo "error: dotnet new hardslice-command --parameters none did not generate an empty command, without validator, sent by an endpoint without body: $expected" >&2
      exit 1
    fi
    if ! grep -Fq "PostAsync(Route, content: null, " "$integration_test" || grep -q 'BadRequest\|Rejects_\|PostAsJsonAsync' "$integration_test"; then
      cat "$integration_test" >&2
      echo "error: the integration test of $module/${generated%%|*} generated with --parameters none does not post without body, or checks a 400." >&2
      exit 1
    fi
  done
  if grep -q 'MyApp\|ModuleName\|CommandName\|ResponseTypeName\|command-route\|module-route' \
    "$app_src/Features/$module/$name/$name.cs" "$app_src/Features/$module/$dto_name/$dto_name.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs" "$app/tests/$app_name.IntegrationTests/Features/$module/$dto_name/${dto_name}Tests.cs"; then
    echo "error: a command without parameters generated in $app_name keeps a placeholder of the template." >&2
    exit 1
  fi

  # HS013 asks no validator of them, HS014 sees their integration tests: only the markers fail.
  echo "==> Checking that $app_name builds the commands without parameters without HardSlice diagnostic and fails the check on their TODO(hardslice): tests only"
  expect_check_fails_on_todo_tests_only "the commands without parameters $module/$name and $module/$dto_name" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$dto_name.${dto_name}Tests.Handles_the_command" \
      "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Handles_the_command" | LC_ALL=C sort)"

  echo "==> Checking that the reference completion of the commands without parameters $module/$name and $module/$dto_name passes the check of $app_name"
  complete_parameterless_command "$module" "$name" id
  complete_parameterless_command "$module" "$dto_name" "${dto_name}Result"
  bash "$app/scripts/check.sh"

  rm -r "$app_src/Features/$module/$name" "$app_src/Features/$module/$dto_name" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$name" "$app/tests/$app_name.IntegrationTests/Features/$module/$dto_name"
  mv "$work/module-parameterless.backup" "$module_file"
}

# The system commands <module>/<name> and <module>/<parameterless-name> generated with --endpoint none, the first with its
# identifier and its validator, the second with --parameters none and the DTO <parameterless-name>Result: commands that implement
# ISystemCommand<TResponse>, without endpoint, registered without the call of Map, with integration tests that send them through
# IMediator. The check fails with HS004 while no type of the module sends them, then passes after their reference completion,
# whose hosted service sends each one. --route and --method are refused with them. The module is left as it was and the slices removed.
probe_system_commands() {
  local module="$1"
  local name="$2"
  local parameterless_name="$3"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local project="src/$app_name/$app_name.csproj"
  local refusal
  local generated
  local slice
  local integration_test
  local check_output

  echo "==> Checking that dotnet new hardslice-command --endpoint none refuses the options of an endpoint in $app_name"
  for refusal in "a system command with a route|--route|versions" "a system command with a method|--method|PUT"; do
    expect_item_refused hardslice-command "${refusal%%|*}" "--endpoint none generates a system command, which only the application sends and which has no endpoint, while --route and --method choose its endpoint" \
      --project "$project" --module "$module" --name "$name" --endpoint none "$(cut -d'|' -f2 <<< "$refusal")" "$(cut -d'|' -f3 <<< "$refusal")"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-command refused ${refusal%%|*} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done
  expect_item_refused hardslice-command "an unknown endpoint" "'grpc' is not a valid value for --endpoint" --project "$project" --module "$module" --name "$name" --endpoint grpc

  echo "==> Generating the system commands $module/$name and $module/$parameterless_name of $app_name with dotnet new hardslice-command --endpoint none"
  cp "$module_file" "$work/module-system.backup"
  generate_command "$module" "$name" --endpoint none
  if [[ "$command_output" == *"Endpoint.Map(group);"* || "$command_output" != *"HS004 fails the build until a type of the module sends it."* ]] ||
    ! grep -Fxq "            .AddScoped<IValidator<${name}Command>, ${name}Validator>()" <<< "$command_output"; then
    printf '%s\n' "$command_output" >&2
    echo "error: dotnet new hardslice-command --endpoint none did not print the registrations without the call of Map, and how HS004 expects the command to be sent." >&2
    exit 1
  fi
  register_slice hardslice-command "$command_output"
  generate_command "$module" "$parameterless_name" --endpoint none --parameters none --response "${parameterless_name}Result"
  register_slice hardslice-command "$command_output"
  for generated in "$name|public sealed record ${name}Command(Guid Id) : ISystemCommand<Guid>;" \
    "$parameterless_name|public sealed record ${parameterless_name}Command : ISystemCommand<${parameterless_name}Result>;"; do
    slice="$app_src/Features/$module/${generated%%|*}/${generated%%|*}.cs"
    integration_test="$app/tests/$app_name.IntegrationTests/Features/$module/${generated%%|*}/${generated%%|*}Tests.cs"
    if ! grep -Fxq "${generated#*|}" "$slice" || grep -q 'Endpoint\|Map[A-Z][a-z]*(\|HttpResults' "$slice"; then
      cat "$slice" >&2
      echo "error: dotnet new hardslice-command --endpoint none did not generate a system command without endpoint: ${generated#*|}" >&2
      exit 1
    fi
    if ! grep -Fq "await scope.ServiceProvider.GetRequiredService<IMediator>().Send(" "$integration_test" || grep -q 'CreateClient\|Route\|HttpStatusCode' "$integration_test"; then
      cat "$integration_test" >&2
      echo "error: the integration test of $module/${generated%%|*} generated with --endpoint none does not send the command through IMediator, or sends an HTTP request." >&2
      exit 1
    fi
  done
  if ! grep -Fq "await Should.ThrowAsync<ValidationException>(" "$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs"; then
    echo "error: the integration test of the system command $module/$name does not check that an invalid one throws ValidationException." >&2
    exit 1
  fi
  if grep -q 'MyApp\|ModuleName\|CommandName\|ResponseTypeName\|command-route\|ISystemCommandX' \
    "$app_src/Features/$module/$name/$name.cs" "$app_src/Features/$module/$parameterless_name/$parameterless_name.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs" "$app/tests/$app_name.IntegrationTests/Features/$module/$parameterless_name/${parameterless_name}Tests.cs"; then
    echo "error: a system command generated in $app_name keeps a placeholder of the template." >&2
    exit 1
  fi

  # PB-067: nothing sends them yet, so HS004 fails the build on each, at the end of the compilation.
  echo "==> Checking that HS004 fails the check of $app_name while no type of module $module sends the system commands"
  if check_output="$(run_check check.sh 2>&1)"; then
    echo "error: scripts/check.sh passed with system commands that no type of module $module sends." >&2
    exit 1
  fi
  check_output="$(strip_ansi <<< "$check_output")"
  for generated in "$name" "$parameterless_name"; do
    if [[ "$check_output" != *"HS004: system command '${generated}Command' of slice '$module/$generated' is sent by no type of module '$module'."* ]]; then
      printf '%s\n' "$check_output" >&2
      echo "error: scripts/check.sh did not report HS004 on the system command $module/$generated that nothing sends." >&2
      exit 1
    fi
  done
  echo "    HS004: ${name}Command and ${parameterless_name}Command are sent by no type of module $module"

  echo "==> Checking that the reference completion of the system commands $module/$name and $module/$parameterless_name, sent by hosted services of their slices, passes the check of $app_name"
  complete_system_command "$module" "$name" id id
  complete_system_command "$module" "$parameterless_name" none "${parameterless_name}Result"
  bash "$app/scripts/check.sh"

  rm -r "$app_src/Features/$module/$name" "$app_src/Features/$module/$parameterless_name" \
    "$app/tests/$app_name.Tests/Features/$module/$name" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$name" "$app/tests/$app_name.IntegrationTests/Features/$module/$parameterless_name"
  mv "$work/module-system.backup" "$module_file"
}

# Seeds a system command of module <module> that nothing sends, then one with an endpoint sent by a type of its slice: the analyzer
# of the web project reports HS004 on each.
probe_system_command_rule() {
  local module="$1"
  local slice="$app_src/Features/$module/RefreshProbes/RefreshProbes.cs"
  mkdir -p "$app_src/Features/$module/RefreshProbes"
  cat > "$slice" <<PROBE
using $app_name.Shared.Messaging;

namespace $app_name.Features.$module.RefreshProbes;

public sealed record RefreshProbesCommand : ISystemCommand<int>;

internal sealed class RefreshProbesHandler : IRequestHandler<RefreshProbesCommand, int>
{
    public Task<int> Handle(RefreshProbesCommand command, CancellationToken cancellationToken) => Task.FromResult(0);
}
PROBE
  expect_failure "HS004: system command 'RefreshProbesCommand' of slice '$module/RefreshProbes' is sent by no type of module '$module'." "docs/rules/HS004.md" "a system command of $app_name that nothing sends" check.sh check.ps1
  cat >> "$slice" <<PROBE

internal sealed class RefreshProbesRunner(IMediator mediator)
{
    public Task<int> RunAsync(CancellationToken cancellationToken) => mediator.Send(new RefreshProbesCommand(), cancellationToken);
}

internal static class RefreshProbesEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/refresh", () => TypedResults.NoContent());
}
PROBE
  expect_failure "HS004: slice '$module/RefreshProbes' of system command 'RefreshProbesCommand' declares endpoint 'RefreshProbesEndpoint'." "docs/rules/HS004.md" "a system command of $app_name with an endpoint" check.sh check.ps1
  rm -r "$app_src/Features/$module/RefreshProbes"
}

# The recurring commands <module>/<name> and <module>/<dto-name> generated with --every, the second with --parameters none
# --endpoint none written out and the DTO <dto-name>Result: system commands without parameter, without validator nor endpoint,
# whose printed registrations hold AddRecurringCommand, with an integration test that runs three cycles on a FakeTimeProvider.
# The check fails on their TODO(hardslice): tests only, then passes after their reference completion, whose second test checks
# that a test that does not keep them never starts them. An invalid interval, --parameters id, --endpoint http and --response none
# are refused with exit 105. The module is left as it was and the slices are removed.
probe_recurring_commands() {
  local module="$1"
  local name="$2"
  local dto_name="$3"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local project="src/$app_name/$app_name.csproj"
  local refusal
  local generated
  local slice
  local integration_test
  local -a parts

  echo "==> Checking that dotnet new hardslice-command --every refuses an invalid interval and the options it contradicts in $app_name"
  for refusal in \
    "an interval of zero|is not an interval of the form [d.]hh:mm:ss|--every|00:00:00" \
    "an interval in seconds|is not an interval of the form [d.]hh:mm:ss|--every|30s" \
    "an interval of 49 days|is not an interval of the form [d.]hh:mm:ss|--every|49.00:00:00" \
    "a recurring command with parameters|--every sends a new command at regular intervals, built without parameter|--every|00:00:30|--parameters|id" \
    "a recurring command with an endpoint|--every sends a new command at regular intervals, built without parameter|--every|00:00:30|--endpoint|http" \
    "a recurring command that answers 404|--response none answers 404 to an unknown aggregate|--every|00:00:30|--response|none"; do
    IFS='|' read -r -a parts <<< "$refusal"
    expect_item_refused hardslice-command "${parts[0]}" "${parts[1]}" --project "$project" --module "$module" --name "$name" "${parts[@]:2}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-command refused ${parts[0]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  echo "==> Generating the recurring commands $module/$name and $module/$dto_name of $app_name with dotnet new hardslice-command --every"
  cp "$module_file" "$work/module-recurring.backup"
  generate_command "$module" "$name" --every 00:00:30
  if [[ "$command_output" == *"Endpoint.Map(group);"* || "$command_output" == *"IValidator"* ]] ||
    ! grep -Fxq "            .AddScoped<IRequestHandler<${name}Command, Guid>, ${name}Handler>()" <<< "$command_output" ||
    ! grep -Fxq "            .AddRecurringCommand<${name}Command, Guid>(\"$module:$name\", TimeSpan.Parse(\"00:00:30\", CultureInfo.InvariantCulture))" <<< "$command_output"; then
    printf '%s\n' "$command_output" >&2
    echo "error: dotnet new hardslice-command --every did not print the registration of the handler and of AddRecurringCommand, without validator nor call of Map." >&2
    exit 1
  fi
  register_slice hardslice-command "$command_output"
  generate_command "$module" "$dto_name" --every 1.00:00:00 --parameters none --endpoint none --response "${dto_name}Result"
  register_slice hardslice-command "$command_output"
  for generated in "$name|public sealed record ${name}Command : ISystemCommand<Guid>;|RecurringCommandCycles<${name}Command, Guid>" \
    "$dto_name|public sealed record ${dto_name}Command : ISystemCommand<${dto_name}Result>;|RecurringCommandCycles<${dto_name}Command, ${dto_name}Result>"; do
    IFS='|' read -r -a parts <<< "$generated"
    slice="$app_src/Features/$module/${parts[0]}/${parts[0]}.cs"
    integration_test="$app/tests/$app_name.IntegrationTests/Features/$module/${parts[0]}/${parts[0]}Tests.cs"
    if ! grep -Fxq "${parts[1]}" "$slice" || grep -q 'Endpoint\|Map[A-Z][a-z]*(\|Validator' "$slice"; then
      cat "$slice" >&2
      echo "error: dotnet new hardslice-command --every did not generate a system command without parameter, validator nor endpoint: ${parts[1]}" >&2
      exit 1
    fi
    if ! grep -Fq "var cycles = new ${parts[2]}(app);" "$integration_test" || ! grep -Fq "for (var cycle = 1; cycle <= 3; cycle++)" "$integration_test" ||
      grep -q 'CreateClient\|GetRequiredService<IMediator>' "$integration_test"; then
      cat "$integration_test" >&2
      echo "error: the integration test of $module/${parts[0]} generated with --every does not run three cycles with RecurringCommandCycles." >&2
      exit 1
    fi
  done
  if grep -q 'MyApp\|ModuleName\|CommandName\|ResponseTypeName\|RecurringInterval' \
    "$app_src/Features/$module/$name/$name.cs" "$app_src/Features/$module/$dto_name/$dto_name.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs" "$app/tests/$app_name.IntegrationTests/Features/$module/$dto_name/${dto_name}Tests.cs"; then
    echo "error: a recurring command generated in $app_name keeps a placeholder of the template." >&2
    exit 1
  fi

  # AddRecurringCommand sends them, so HS004 is satisfied: only the markers fail, the first one through the NotImplementedException
  # of the handler, thrown by the first cycle.
  echo "==> Checking that $app_name builds the recurring commands without HardSlice diagnostic and fails the check on their TODO(hardslice): tests only"
  expect_check_fails_on_todo_tests_only "the recurring commands $module/$name and $module/$dto_name" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$dto_name.${dto_name}Tests.Runs_a_cycle_at_each_interval" \
      "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Runs_a_cycle_at_each_interval" | LC_ALL=C sort)"

  echo "==> Checking that the reference completion of the recurring commands $module/$name and $module/$dto_name passes the check of $app_name"
  complete_recurring_command "$module" "$name" id
  complete_recurring_command "$module" "$dto_name" "${dto_name}Result"
  # The second one waits a day between its cycles: its test moves the clock by three days, never the real one.
  sed 's/TestInstants\.Start\.AddSeconds(90)/TestInstants.Start.AddDays(3)/' \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$dto_name/${dto_name}Tests.cs" > "$work/test.cs"
  mv "$work/test.cs" "$app/tests/$app_name.IntegrationTests/Features/$module/$dto_name/${dto_name}Tests.cs"
  bash "$app/scripts/check.sh"

  rm -r "$app_src/Features/$module/$name" "$app_src/Features/$module/$dto_name" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$name" "$app/tests/$app_name.IntegrationTests/Features/$module/$dto_name"
  mv "$work/module-recurring.backup" "$module_file"
}

# PB-082: the scheduled commands of module <module>, generated by dotnet new hardslice-command: <daily-name> every day at 04:30 in
# America/Toronto with three retries an hour apart, <retry-name> every 30 seconds with two retries 5 seconds apart and the DTO
# <retry-name>Result, and <utc-name> every day at 23:05 without --time-zone, so in UTC. Each prints its AddRecurringCommand with
# its RecurringSchedule, and its integration tests run two days, or three intervals, of cycles and its retries on a
# FakeTimeProvider. Then the command <endpoint-name>, generated with its endpoint and --parameters none, registered on a daily
# schedule by one line of its module: its endpoint and its schedule both send it, HS004 unchanged, and a test of its cycles
# configures the instance that runs them with a setting. The check fails on their TODO(hardslice): tests only, then passes after
# their reference completion. The combinations that the options refuse exit with 105 and create nothing. The module is left as
# it was and the slices are removed.
probe_scheduled_commands() {
  local module="$1"
  local daily_name="$2"
  local retry_name="$3"
  local utc_name="$4"
  local endpoint_name="$5"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local project="src/$app_name/$app_name.csproj"
  local tests="$app/tests/$app_name.IntegrationTests/Features/$module"
  local refusal
  local slice
  local -a parts

  echo "==> Checking that dotnet new hardslice-command refuses an invalid daily time, time zone or retries, and the options they contradict, in $app_name"
  for refusal in \
    "a time of day without its leading zero|--daily-at '4:30' is not a time of day of the form hh:mm on 24 hours|--daily-at|4:30" \
    "a time of day past midnight|--daily-at '24:00' is not a time of day of the form hh:mm on 24 hours|--daily-at|24:00" \
    "a Windows time zone|--time-zone is not the IANA id of a time zone|--daily-at|04:30|--time-zone|Eastern Standard Time" \
    "a time zone without a daily time|--time-zone is the time zone of the time of day of --daily-at, which is missing|--time-zone|America/Toronto" \
    "retries without a count|--retry '01:00:00' is not <delay>x<count>|--daily-at|04:30|--retry|01:00:00" \
    "no retry|--retry '01:00:00x0' is not <delay>x<count>|--daily-at|04:30|--retry|01:00:00x0" \
    "retries without delay|--retry '00:00:00x3' is not <delay>x<count>|--every|00:00:30|--retry|00:00:00x3" \
    "retries without a schedule|--retry sends a recurring command again after a failed cycle, while the slice has no schedule|--retry|01:00:00x3" \
    "an interval and a daily time|--every sends the command at regular intervals and --daily-at every day at a time: pass one of them|--every|00:00:30|--daily-at|04:30" \
    "a daily command with parameters|--daily-at sends a new command every day, built without parameter|--daily-at|04:30|--parameters|id" \
    "a daily command with an endpoint|--daily-at sends a new command every day, built without parameter|--daily-at|04:30|--endpoint|http" \
    "a daily command that answers 404|--response none answers 404 to an unknown aggregate|--daily-at|04:30|--response|none" \
    "a policy for a daily command|--require protects the endpoint of the slice with an authorization policy, while --endpoint none, --every and --daily-at generate a system command|--daily-at|04:30|--require|ProbeKey"; do
    IFS='|' read -r -a parts <<< "$refusal"
    expect_item_refused hardslice-command "${parts[0]}" "${parts[1]}" --project "$project" --module "$module" --name "$daily_name" "${parts[@]:2}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-command refused ${parts[0]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  echo "==> Generating the scheduled commands $module/$daily_name, $module/$retry_name and $module/$utc_name of $app_name with --daily-at, --time-zone and --retry"
  cp "$module_file" "$work/module-scheduled.backup"
  for slice in \
    "$daily_name|            .AddRecurringCommand<${daily_name}Command, Guid>(\"$module:$daily_name\", RecurringSchedule.DailyAt(new TimeOnly(4, 30), \"America/Toronto\").WithRetries(TimeSpan.Parse(\"01:00:00\", CultureInfo.InvariantCulture), 3))|using System.Globalization;|--daily-at|04:30|--time-zone|America/Toronto|--retry|01:00:00x3" \
    "$retry_name|            .AddRecurringCommand<${retry_name}Command, ${retry_name}Result>(\"$module:$retry_name\", RecurringSchedule.Every(TimeSpan.Parse(\"00:00:30\", CultureInfo.InvariantCulture)).WithRetries(TimeSpan.Parse(\"00:00:05\", CultureInfo.InvariantCulture), 2))|using System.Globalization;|--every|00:00:30|--retry|00:00:05x2|--response|${retry_name}Result" \
    "$utc_name|            .AddRecurringCommand<${utc_name}Command, Guid>(\"$module:$utc_name\", RecurringSchedule.DailyAt(new TimeOnly(23, 5), \"UTC\"))|no globalization|--daily-at|23:05"; do
    IFS='|' read -r -a parts <<< "$slice"
    generate_command "$module" "${parts[0]}" "${parts[@]:3}"
    if [[ "$command_output" == *"Endpoint.Map(group);"* || "$command_output" == *"IValidator"* ]] || ! grep -Fxq "${parts[1]}" <<< "$command_output" ||
      { [[ "${parts[2]}" == "using System.Globalization;" ]] && ! grep -Fxq "${parts[2]}" <<< "$command_output"; } ||
      { [[ "${parts[2]}" != "using System.Globalization;" ]] && grep -Fxq "using System.Globalization;" <<< "$command_output"; }; then
      printf '%s\n' "$command_output" >&2
      echo "error: dotnet new hardslice-command ${parts[*]:3} did not print the registration of the handler and of: ${parts[1]}" >&2
      exit 1
    fi
    register_slice hardslice-command "$command_output"
    if ! grep -Fq "public sealed record ${parts[0]}Command : ISystemCommand<" "$app_src/Features/$module/${parts[0]}/${parts[0]}.cs" ||
      grep -q 'Endpoint\|Map[A-Z][a-z]*(\|Validator' "$app_src/Features/$module/${parts[0]}/${parts[0]}.cs" ||
      grep -q 'MyApp\|ModuleName\|CommandName\|ResponseTypeName\|RecurringInterval\|RecurringDailyAt\|RecurringHour\|RecurringMinute\|RecurringTimeZone\|RecurringRetry\|RecurringDelayOfRetries\|RecurringCountOfRetries' "$app_src/Features/$module/${parts[0]}/${parts[0]}.cs" "$tests/${parts[0]}/${parts[0]}Tests.cs"; then
      cat "$app_src/Features/$module/${parts[0]}/${parts[0]}.cs" "$tests/${parts[0]}/${parts[0]}Tests.cs" >&2
      echo "error: dotnet new hardslice-command ${parts[*]:3} did not generate a system command without parameter, validator nor endpoint, or kept a placeholder of the template." >&2
      exit 1
    fi
  done
  for slice in "$daily_name|Runs_a_cycle_every_day_at_its_local_time|Sends_a_failed_cycle_again_at_each_retry_then_waits_for_its_next_instant" \
    "$retry_name|Runs_a_cycle_at_each_interval|Sends_a_failed_cycle_again_at_each_retry_then_waits_for_its_next_instant" \
    "$utc_name|Runs_a_cycle_every_day_at_its_local_time|"; do
    IFS='|' read -r -a parts <<< "$slice"
    if ! grep -Fxq "    public async Task ${parts[1]}()" "$tests/${parts[0]}/${parts[0]}Tests.cs" ||
      { [[ -n "${parts[2]:-}" ]] && ! grep -Fxq "    public async Task ${parts[2]}()" "$tests/${parts[0]}/${parts[0]}Tests.cs"; } ||
      { [[ -z "${parts[2]:-}" ]] && grep -q 'FailNext' "$tests/${parts[0]}/${parts[0]}Tests.cs"; }; then
      cat "$tests/${parts[0]}/${parts[0]}Tests.cs" >&2
      echo "error: the integration tests of $module/${parts[0]} do not run its cycles, or its retries only when it has some." >&2
      exit 1
    fi
  done

  echo "==> Generating $module/$endpoint_name with its endpoint and registering it on a daily schedule in one line of its module"
  generate_command "$module" "$endpoint_name" --route nightly-feeds --parameters none
  register_slice hardslice-command "$command_output"
  if ! awk -v handler="            .AddScoped<IRequestHandler<${endpoint_name}Command, Guid>, ${endpoint_name}Handler>()" \
      -v schedule="            .AddRecurringCommand<${endpoint_name}Command, Guid>(\"$module:$endpoint_name\", RecurringSchedule.DailyAt(new TimeOnly(4, 30), \"America/Toronto\"))" '
      { line = $0; closed = sub(/;$/, "", line) }
      line == handler && !added { print line; print schedule (closed ? ";" : ""); added = 1; next }
      { print }
      END { if (!added) exit 1 }' "$module_file" > "$work/module.cs"; then
    echo "error: the module of $app_name does not register the handler of $endpoint_name." >&2
    exit 1
  fi
  mv "$work/module.cs" "$module_file"

  # The retries pass as generated: FailNext fails each attempt before the pipeline. HS004 sees the endpoint of $endpoint_name only.
  echo "==> Checking that $app_name builds the scheduled commands without HardSlice diagnostic and fails the check on their TODO(hardslice): tests only"
  expect_check_fails_on_todo_tests_only "the scheduled commands of $module" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$daily_name.${daily_name}Tests.Runs_a_cycle_every_day_at_its_local_time" \
      "$app_name.IntegrationTests.Features.$module.$retry_name.${retry_name}Tests.Runs_a_cycle_at_each_interval" \
      "$app_name.IntegrationTests.Features.$module.$utc_name.${utc_name}Tests.Runs_a_cycle_every_day_at_its_local_time" \
      "$app_name.IntegrationTests.Features.$module.$endpoint_name.${endpoint_name}Tests.Handles_the_command" | LC_ALL=C sort)"

  # Toronto is UTC-5 in January: the second night of $daily_name is at 09:30 UTC the day after TestInstants.Start, 09:00 UTC.
  echo "==> Checking that the reference completion of the scheduled commands of $module passes the check of $app_name"
  complete_scheduled_command "$module" "$daily_name" id "ShouldBe(TestInstants.Start.AddDays(1).AddMinutes(30))"
  complete_scheduled_command "$module" "$retry_name" "${retry_name}Result" "ShouldBe(TestInstants.Start.AddSeconds(90))"
  complete_scheduled_command "$module" "$utc_name" id "ShouldBe(new DateTimeOffset(2100, 1, 5, 23, 5, 0, TimeSpan.Zero))"
  complete_parameterless_command "$module" "$endpoint_name" id
  # The handler returns the setting Probe:Answer when it is set, and the test of its cycles sets it on the instance that runs them.
  sed -e "s/^internal sealed class ${endpoint_name}Handler : /internal sealed class ${endpoint_name}Handler(IConfiguration configuration) : /" \
    -e 's/^        Task\.FromResult(Guid\.NewGuid());$/        Task.FromResult(configuration["Probe:Answer"] is { } answer ? Guid.Parse(answer) : Guid.NewGuid());/' \
    "$app_src/Features/$module/$endpoint_name/$endpoint_name.cs" > "$work/slice.cs"
  mv "$work/slice.cs" "$app_src/Features/$module/$endpoint_name/$endpoint_name.cs"
  if ! grep -Fq 'configuration["Probe:Answer"]' "$app_src/Features/$module/$endpoint_name/$endpoint_name.cs" ||
    ! awk -v name="$endpoint_name" '
      { lines[NR] = $0 }
      END {
        for (i = 1; i < NR; i++) print lines[i]
        print ""
        print "    [Fact]"
        print "    public async Task Is_sent_every_night_by_its_schedule_too_on_an_instance_that_the_test_configures()"
        print "    {"
        print "        await using var app = new AppFactory(database);"
        print "        var answer = Guid.NewGuid();"
        print "        var cycles = new RecurringCommandCycles<" name "Command, Guid>(app, builder => builder.UseSetting(\"Probe:Answer\", answer.ToString()));"
        print ""
        print "        (await cycles.RunNextAsync()).ShouldBe(answer);"
        print "        (await cycles.RunNextAsync()).ShouldBe(answer);"
        print "        cycles.Clock.GetUtcNow().ShouldBe(TestInstants.Start.AddDays(1).AddMinutes(30));"
        print "    }"
        print lines[NR]
        if (lines[NR] != "}") exit 1
      }' "$tests/$endpoint_name/${endpoint_name}Tests.cs" > "$work/test.cs"; then
    echo "error: the slice or the integration test of $module/$endpoint_name is not as dotnet new hardslice-command generates it." >&2
    exit 1
  fi
  mv "$work/test.cs" "$tests/$endpoint_name/${endpoint_name}Tests.cs"
  bash "$app/scripts/check.sh"

  for slice in "$daily_name" "$retry_name" "$utc_name" "$endpoint_name"; do
    rm -r "${app_src:?}/Features/${module:?}/${slice:?}" "${tests:?}/${slice:?}"
  done
  mv "$work/module-scheduled.backup" "$module_file"
}

# PB-083: the recurring command <module>/<name>, generated with --every 00:00:30 and completed, gets a condition in the folder of its
# slice, <name>Condition, which holds it back while the setting Probe:ApiKey is not set. ProgramTests names the condition while its
# module does not register it. Once registered, the generated tests pass on an instance that sets the key, a test sees each cycle
# held back with its reason without the key, and another sends it at start too through the key AtStart of its section. The module
# is left as it was and the slice is removed.
probe_recurring_condition() {
  local module="$1"
  local name="$2"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local slice="$app_src/Features/$module/$name"
  local tests="$app/tests/$app_name.IntegrationTests/Features/$module/$name"
  local test_output
  local expected

  echo "==> Generating the recurring command $module/$name of $app_name and holding it back with a condition of its slice"
  cp "$module_file" "$work/module-condition.backup"
  generate_command "$module" "$name" --every 00:00:30
  register_slice hardslice-command "$command_output"
  complete_recurring_command "$module" "$name" id
  cat > "$slice/${name}Condition.cs" <<CODE
using $app_name.Shared.Messaging;

namespace $app_name.Features.$module.$name;

// Holds ${name}Command back while Probe:ApiKey, the key of the service it reads, is not set: no cycle fails on it.
internal sealed class ${name}Condition(IConfiguration configuration) : IRecurringCommandCondition<${name}Command>
{
    public Task<string?> CheckAsync(RecurringCycle cycle, CancellationToken cancellationToken) =>
        Task.FromResult(string.IsNullOrEmpty(configuration["Probe:ApiKey"]) ? "Probe:ApiKey is not set" : null);
}
CODE
  # The generated tests run their cycles on an instance that sets the key.
  sed -e "s/^        var cycles = new RecurringCommandCycles<${name}Command, Guid>(app);$/        var cycles = new RecurringCommandCycles<${name}Command, Guid>(app, builder => builder.UseSetting(\"Probe:ApiKey\", \"probe-key\"));/" \
    "$tests/${name}Tests.cs" > "$work/test.cs"
  if ! grep -Fq 'builder.UseSetting("Probe:ApiKey", "probe-key")' "$work/test.cs" || ! NAME="$name" MODULE="$module" awk '
      { lines[NR] = $0 }
      END {
        print "using Microsoft.AspNetCore.Hosting;"
        for (i = 1; i < NR; i++) print lines[i]
        print ""
        print "    [Fact]"
        print "    public async Task Is_held_back_with_its_reason_while_its_key_is_not_set()"
        print "    {"
        print "        await using var app = new AppFactory(database);"
        print "        var cycles = new RecurringCommandCycles<" ENVIRON["NAME"] "Command, Guid>(app);"
        print ""
        print "        for (var cycle = 1; cycle <= 2; cycle++)"
        print "            (await Should.ThrowAsync<HeldCycleException>(cycles.RunNextAsync())).Message.ShouldBe(\"Probe:ApiKey is not set\");"
        print ""
        print "        (await cycles.NextDueAsync()).ShouldBe(TestInstants.Start.AddSeconds(90));"
        print "    }"
        print ""
        print "    [Fact]"
        print "    public async Task Is_sent_at_start_too_when_its_section_says_so()"
        print "    {"
        print "        await using var app = new AppFactory(database);"
        print "        var cycles = new RecurringCommandCycles<" ENVIRON["NAME"] "Command, Guid>(app, builder => builder"
        print "            .UseSetting(\"Probe:ApiKey\", \"probe-key\")"
        print "            .UseSetting(\"" ENVIRON["MODULE"] ":" ENVIRON["NAME"] ":AtStart\", \"true\"));"
        print ""
        print "        (await cycles.RunNextAsync()).ShouldNotBe(Guid.Empty);"
        print "        cycles.Clock.GetUtcNow().ShouldBe(TestInstants.Start);"
        print "        (await cycles.RunNextAsync()).ShouldNotBe(Guid.Empty);"
        print "        cycles.Clock.GetUtcNow().ShouldBe(TestInstants.Start.AddSeconds(30));"
        print "    }"
        print lines[NR]
        if (lines[NR] != "}") exit 1
      }' "$work/test.cs" > "$tests/${name}Tests.cs"; then
    echo "error: the integration test of $module/$name is not as dotnet new hardslice-command --every generates it." >&2
    exit 1
  fi

  # The condition compiles without HardSlice diagnostic, but nothing checks it until its module registers it.
  echo "==> Checking that the test of the host names the condition of $module/$name that ${module}Module does not register"
  if test_output="$(
    cd "$app"
    dotnet build "$app_name.slnx" 2>&1 &&
      dotnet test --project "tests/$app_name.IntegrationTests/$app_name.IntegrationTests.csproj" --no-build 2>&1
  )"; then
    echo "error: the integration tests of $app_name passed with a condition its module does not register." >&2
    exit 1
  fi
  test_output="$(strip_ansi <<< "$test_output")"
  for expected in "failed $app_name.IntegrationTests.ProgramTests.Resolves_every_handler_and_validator_of_the_application_by_its_contract" \
    "'${name}Condition' as 'IRecurringCommandCondition<${name}Command>'" \
    ".AddScoped<IRecurringCommandCondition<TCommand>, TCondition>()" \
    "failed $app_name.IntegrationTests.Features.$module.$name.${name}Tests.Is_held_back_with_its_reason_while_its_key_is_not_set"; do
    if [[ "$test_output" != *"$expected"* ]]; then
      printf '%s\n' "$test_output" >&2
      echo "error: the integration tests of $app_name did not report '$expected' for the unregistered condition of $module/$name." >&2
      exit 1
    fi
  done
  echo "    ProgramTests names '${name}Condition'"

  echo "==> Checking that $app_name passes the check once ${module}Module registers the condition of $module/$name"
  if ! awk -v handler="            .AddScoped<IRequestHandler<${name}Command, Guid>, ${name}Handler>()" \
      -v condition="            .AddScoped<IRecurringCommandCondition<${name}Command>, ${name}Condition>()" '
      $0 == handler && !added { print; print condition; added = 1; next }
      { print }
      END { if (!added) exit 1 }' "$module_file" > "$work/module.cs"; then
    echo "error: the module of $app_name does not register the handler of $name." >&2
    exit 1
  fi
  mv "$work/module.cs" "$module_file"
  bash "$app/scripts/check.sh"

  rm -r "${slice:?}" "${tests:?}"
  mv "$work/module-condition.backup" "$module_file"
}

# PB-094: the reference completion of the condition <module>/<name> generated by dotnet new hardslice-condition. It holds the command
# back with the value of the setting Probe:Hold of the instance when it is set, and lets it go otherwise: the test that holds a cycle
# back sets the setting and expects its value as the reason, the test that lets one go sets nothing. No marker remains.
complete_condition() {
  local module="$1"
  local name="$2"
  local condition="$app_src/Features/$module/$name/${name}Condition.cs"
  local tests="$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}ConditionTests.cs"

  if ! sed -e "s/^internal sealed class ${name}Condition : IRecurringCommandCondition<${name}Command>$/internal sealed class ${name}Condition(IConfiguration configuration) : IRecurringCommandCondition<${name}Command>/" \
      -e '/^        throw new NotImplementedException($/,/Never write\.");$/c\
        Task.FromResult(configuration["Probe:Hold"] is { Length: > 0 } reason ? reason : null);' "$condition" > "$work/condition.cs" ||
    ! grep -Fq "internal sealed class ${name}Condition(IConfiguration configuration) : IRecurringCommandCondition<${name}Command>" "$work/condition.cs" ||
    ! grep -Fq 'Task.FromResult(configuration["Probe:Hold"]' "$work/condition.cs"; then
    cat "$condition" >&2
    echo "error: the condition $module/$name is not as dotnet new hardslice-condition generates it." >&2
    exit 1
  fi
  mv "$work/condition.cs" "$condition"
  if ! NAME="$name" awk '
      /^    public async Task Holds_a_cycle_back_with_its_reason\(\)$/ { test = "held" }
      /^    public async Task Lets_a_cycle_go_and_sends_the_command\(\)$/ { test = "sent" }
      /^        \/\/ TODO\(hardslice\): set up the state in which / { replaced++; next }
      $0 == "        // " ENVIRON["NAME"] "Condition throws its NotImplementedException until it is replaced by its rule." { next }
      test == "held" && /^        var cycles = (new RecurringCommandCycles<.*>\(app|RecurringCommandCycles\.Of\(app, \(.*Command command\) => command)\);$/ {
        sub(/\);$/, ", builder => builder.UseSetting(\"Probe:Hold\", \"held by the probe\"));")
        replaced++
      }
      /^        held\.Message\.ShouldBe\("TODO\(hardslice\): / { print "        held.Message.ShouldBe(\"held by the probe\");"; replaced++; next }
      { print }
      END { if (replaced != 4) exit 1 }' "$tests" > "$work/test.cs"; then
    cat "$tests" >&2
    echo "error: the tests of the condition $module/$name are not as dotnet new hardslice-condition generates them." >&2
    exit 1
  fi
  { echo "using Microsoft.AspNetCore.Hosting;"; cat "$work/test.cs"; } > "$tests"
  if grep -l 'TODO(hardslice):' "$condition" "$tests"; then
    echo "error: the reference completion of the condition $module/$name leaves TODO(hardslice): markers." >&2
    exit 1
  fi
}

# PB-158: the reference completion of the condition <module>/<name> generated by dotnet new hardslice-condition --never-holds-back,
# which lets every cycle go at once: its test sends a cycle as generated. No marker remains.
complete_condition_never_holding_back() {
  local module="$1"
  local name="$2"
  local condition="$app_src/Features/$module/$name/${name}Condition.cs"
  local tests="$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}ConditionTests.cs"

  sed '/^        throw new NotImplementedException($/,/Never write\.");$/c\
        Task.FromResult<string?>(null);' "$condition" > "$work/condition.cs"
  mv "$work/condition.cs" "$condition"
  sed '/^        \/\/ TODO(hardslice): set up the state in which /d' "$tests" > "$work/test.cs"
  mv "$work/test.cs" "$tests"
  if grep -l 'TODO(hardslice):' "$condition" "$tests"; then
    echo "error: the reference completion of the condition $module/$name leaves TODO(hardslice): markers." >&2
    exit 1
  fi
}

# PB-094: the reference completion of the command <module>/<name> generated by dotnet new hardslice-command --at-start with --every
# 00:00:30, or --daily-at 04:30 --time-zone America/Toronto: the handler returns a new identifier, each cycle asserts it, the test of
# the cycles asserts that the clock stands where <clock-assertion> says, and the test of the cycle at start asserts its response.
# No marker remains.
complete_command_at_start() {
  local module="$1"
  local name="$2"
  local clock_assertion="$3"
  local slice="$app_src/Features/$module/$name/$name.cs"
  local integration_test="$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs"

  sed '/throw new NotImplementedException(/,/Never call SaveChangesAsync\.");/c\
        Task.FromResult(Guid.NewGuid());' "$slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$slice"
  if ! NAME="$name" CLOCK="$clock_assertion" awk '
      /^    public async Task Runs_a_cycle_at_start_before_the_first_instant_of_its_schedule\(\)$/ { test = "start" }
      /^    public async Task Runs_a_cycle_(at_each_interval|every_day_at_its_local_time)\(\)$/ { test = "cycles" }
      $0 ~ "^ *// " ENVIRON["NAME"] "Handler throws its NotImplementedException" { next }
      test == "cycles" && /^            var response = await cycles\.RunNextAsync\(\);$/ { print "            (await cycles.RunNextAsync()).ShouldNotBe(Guid.Empty);"; replaced++; next }
      test == "cycles" && /^        Assert\.Fail\("TODO\(hardslice\): / { print "        cycles.Clock.GetUtcNow()." ENVIRON["CLOCK"] ";"; replaced++; next }
      test == "start" && /^        Assert\.Fail\("TODO\(hardslice\): / { print "        response.ShouldNotBe(Guid.Empty);"; replaced++; next }
      { print }
      END { if (replaced != 3) exit 1 }' "$integration_test" > "$work/test.cs"; then
    cat "$integration_test" >&2
    echo "error: the integration tests of $module/$name are not as dotnet new hardslice-command --at-start generates them." >&2
    exit 1
  fi
  mv "$work/test.cs" "$integration_test"
  if grep -l 'TODO(hardslice):' "$slice" "$integration_test"; then
    echo "error: the reference completion of $module/$name leaves TODO(hardslice): markers." >&2
    exit 1
  fi
}

# PB-161: the reference completion of the command <module>/<name> generated by dotnet new hardslice-command --at-start alone: the
# handler returns a new identifier, and the test of the two starts asserts that the second one answered another one. No marker
# remains.
complete_command_at_start_only() {
  local module="$1"
  local name="$2"
  local slice="$app_src/Features/$module/$name/$name.cs"
  local integration_test="$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs"

  sed '/throw new NotImplementedException(/,/Never call SaveChangesAsync\.");/c\
        Task.FromResult(Guid.NewGuid());' "$slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$slice"
  if ! NAME="$name" awk '
      $0 ~ "^ *// " ENVIRON["NAME"] "Handler throws its NotImplementedException" { next }
      /^        Assert\.Fail\("TODO\(hardslice\): assert what the first start of / { print "        again.ShouldNotBe(created);"; replaced++; next }
      { print }
      END { if (replaced != 1) exit 1 }' "$integration_test" > "$work/test.cs"; then
    cat "$integration_test" >&2
    echo "error: the integration tests of $module/$name are not as dotnet new hardslice-command --at-start generates them alone." >&2
    exit 1
  fi
  mv "$work/test.cs" "$integration_test"
  if grep -l 'TODO(hardslice):' "$slice" "$integration_test"; then
    echo "error: the reference completion of $module/$name leaves TODO(hardslice): markers." >&2
    exit 1
  fi
}

# Adds <line> to the module of <module> right after the registration of the handler of <name>, whose response is <response>.
register_after_handler() {
  local module="$1"
  local name="$2"
  local response="$3"
  local line="$4"
  local module_file="$app_src/Features/$module/${module}Module.cs"

  if ! awk -v handler="            .AddScoped<IRequestHandler<${name}Command, $response>, ${name}Handler>()" -v added_line="$line" '
      { text = $0; closed = sub(/;$/, "", text) }
      text == handler && !added { print text; print added_line (closed ? ";" : ""); added = 1; next }
      { print }
      END { if (!added) exit 1 }' "$module_file" > "$work/module.cs"; then
    echo "error: the module of $app_name does not register the handler of $name." >&2
    exit 1
  fi
  mv "$work/module.cs" "$module_file"
}

# PB-094: dotnet new hardslice-condition, through each of its refusals, on the recurring command <module>/<every-name> generated with
# --every, then on the command <module>/<endpoint-name> that keeps its endpoint and returns a DTO, to which the probe adds a daily
# schedule after its handler. Then hardslice-command --at-start, refused without a schedule, on <module>/<every-start-name> with
# --every and <module>/<daily-start-name> with --daily-at and --retry, the second one also tested at start on the evening before
# in its time zone through the start of RecurringCommandCycles. The check lists the markers and fails on the tests of the conditions
# and of the cycles alone, then passes after the reference completion. The module is left as it was and the slices are removed.
# PB-158 (Brenier 63 and 69): the condition of <every-name> names its response with --response id, the one of <endpoint-name> reads
# its DTO from the declaration of the command, without --response, and <every-start-name> gets a condition --never-holds-back, whose
# tests let a cycle go without the test of a cycle held back.
# PB-161 (Brenier 44): hardslice-command --at-start alone, refused with parameters or an endpoint, generates <start-only-name>, sent
# at start only with RecurringSchedule.AtStart() and retried, whose test runs two starts on the same database and fails on its
# marker alone, then passes after the reference completion, its retries and their end too.
probe_condition_template() {
  local module="$1"
  local every_name="$2"
  local endpoint_name="$3"
  local every_start_name="$4"
  local daily_start_name="$5"
  local start_only_name="$6"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local project="src/$app_name/$app_name.csproj"
  local tests="$app/tests/$app_name.IntegrationTests/Features/$module"
  local condition_output
  local expected
  local expected_cycles
  local refusal
  local slice
  local -a parts

  cp "$module_file" "$work/module-condition-template.backup"
  echo "==> Checking that dotnet new hardslice-command refuses --at-start alone with parameters or an endpoint in $app_name"
  for refusal in "a command at start only with parameters|--at-start without --every nor --daily-at sends a new command once when the application starts, built without parameter|--at-start|--parameters|id" \
    "a command at start only with an endpoint|--at-start without --every nor --daily-at sends a new command once when the application starts, built without parameter|--at-start|--endpoint|http"; do
    IFS='|' read -r -a parts <<< "$refusal"
    expect_item_refused hardslice-command "${parts[0]}" "${parts[1]}" --project "$project" --module "$module" --name "$every_start_name" "${parts[@]:2}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-command refused ${parts[0]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  echo "==> Generating the recurring command $module/$every_name of $app_name, then checking that dotnet new hardslice-condition refuses an unreadable application, an invalid or unknown module, command or slice, and an invalid response"
  generate_command "$module" "$every_name" --every 00:00:30
  register_slice hardslice-command "$command_output"
  complete_recurring_command "$module" "$every_name" id
  mkdir "$app_src/Features/$module/${every_name}Notes"
  printf 'namespace %s.Features.%s.%sNotes;\n' "$app_name" "$module" "$every_name" > "$app_src/Features/$module/${every_name}Notes/Notes.cs"
  expect_item_refused hardslice-condition "a run without the web project" "with --project src/<App>/<App>.csproj" --module "$module" --command "$every_name"
  for refusal in "a module that is not PascalCase|--module 'payments' is not PascalCase|--module|payments|--command|$every_name" \
    "a module that does not exist|module 'Payments' does not exist: src/$app_name/Features/Payments/PaymentsModule.cs was not found|--module|Payments|--command|$every_name" \
    "a command that is not PascalCase|--command 'collect' is not PascalCase|--module|$module|--command|collect" \
    "a command with its suffix|--command '${every_name}Command' ends with Command or Condition|--module|$module|--command|${every_name}Command" \
    "a slice that does not exist|slice 'Unknown$every_name' does not exist in module '$module': src/$app_name/Features/$module/Unknown$every_name/ holds no source file|--module|$module|--command|Unknown$every_name" \
    "a slice without the file of its command|the slice ${every_name}Notes of module '$module' has no command file: neither src/$app_name/Features/$module/${every_name}Notes/${every_name}Notes.cs|--module|$module|--command|${every_name}Notes" \
    "an unknown response|--response 'dto' is neither id, none nor the PascalCase name of the DTO that the command returns|--module|$module|--command|$every_name|--response|dto"; do
    IFS='|' read -r -a parts <<< "$refusal"
    expect_item_refused hardslice-condition "${parts[0]}" "${parts[1]}" --project "$project" "${parts[@]:2}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-condition refused ${parts[0]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done
  rm -r "${app_src:?}/Features/${module:?}/${every_name:?}Notes"

  echo "==> Generating the condition of $module/$every_name, then the one of $module/$endpoint_name, which keeps its endpoint and gets a daily schedule, with dotnet new hardslice-condition"
  generate_command "$module" "$endpoint_name" --route held-feeds --parameters none --response "${endpoint_name}Result"
  register_slice hardslice-command "$command_output"
  complete_parameterless_command "$module" "$endpoint_name" "${endpoint_name}Result"
  register_after_handler "$module" "$endpoint_name" "${endpoint_name}Result" \
    "            .AddRecurringCommand<${endpoint_name}Command, ${endpoint_name}Result>(\"$module:$endpoint_name\", RecurringSchedule.DailyAt(new TimeOnly(4, 30), \"America/Toronto\"))"
  for slice in "$every_name|Guid|--response|id" "$endpoint_name|${endpoint_name}Result"; do
    IFS='|' read -r -a parts <<< "$slice"
    if [[ "${parts[2]:-}" == --response ]]; then
      expected_cycles="        var cycles = new RecurringCommandCycles<${parts[0]}Command, ${parts[1]}>(app);"
    else
      expected_cycles="        var cycles = RecurringCommandCycles.Of(app, (${parts[0]}Command command) => command);"
    fi
    if ! condition_output="$(new_item hardslice-condition --project "$project" --module "$module" --command "${parts[0]}" "${parts[@]:2}")"; then
      printf '%s\n' "$condition_output" >&2
      echo "error: dotnet new hardslice-condition failed on the command $module/${parts[0]} of $app_name." >&2
      exit 1
    fi
    for expected in "Manual instructions: Register the condition in src/$app_name/Features/$module/${module}Module.cs:" \
      "using $app_name.Features.$module.${parts[0]};" \
      "using $app_name.Shared.Messaging;" \
      "            .AddScoped<IRecurringCommandCondition<${parts[0]}Command>, ${parts[0]}Condition>()"; do
      if ! grep -Fxq -- "$expected" <<< "$condition_output"; then
        printf '%s\n' "$condition_output" >&2
        echo "error: dotnet new hardslice-condition did not print the line '$expected'." >&2
        exit 1
      fi
    done
    if [[ ! -f "$app_src/Features/$module/${parts[0]}/${parts[0]}Condition.cs" || ! -f "$tests/${parts[0]}/${parts[0]}ConditionTests.cs" ]] ||
      ! grep -Fxq "internal sealed class ${parts[0]}Condition : IRecurringCommandCondition<${parts[0]}Command>" "$app_src/Features/$module/${parts[0]}/${parts[0]}Condition.cs" ||
      [[ "$(grep -Fxc "$expected_cycles" "$tests/${parts[0]}/${parts[0]}ConditionTests.cs")" != 2 ]] ||
      grep -q 'MyApp\|ModuleName\|CommandName\|ResponseTypeName\|ResponseOption' "$app_src/Features/$module/${parts[0]}/${parts[0]}Condition.cs" "$tests/${parts[0]}/${parts[0]}ConditionTests.cs"; then
      cat "$app_src/Features/$module/${parts[0]}/${parts[0]}Condition.cs" "$tests/${parts[0]}/${parts[0]}ConditionTests.cs" >&2
      echo "error: dotnet new hardslice-condition did not generate the condition of $module/${parts[0]} and its tests, on the cycles of ${parts[0]}Command and ${parts[1]}, or kept a placeholder of the template." >&2
      exit 1
    fi
    register_after_handler "$module" "${parts[0]}" "${parts[1]}" "            .AddScoped<IRecurringCommandCondition<${parts[0]}Command>, ${parts[0]}Condition>()"
  done
  expect_item_refused hardslice-condition "a condition that exists" "the command ${every_name}Command already has its condition: src/$app_name/Features/$module/$every_name/${every_name}Condition.cs exists" \
    --project "$project" --module "$module" --command "$every_name"
  if [[ "$item_refused_status" != 105 ]]; then
    echo "error: dotnet new hardslice-condition refused a condition that exists with exit $item_refused_status instead of 105." >&2
    exit 1
  fi

  echo "==> Generating $module/$every_start_name and $module/$daily_start_name of $app_name with dotnet new hardslice-command --at-start"
  for slice in \
    "$every_start_name|            .AddRecurringCommand<${every_start_name}Command, Guid>(\"$module:$every_start_name\", RecurringSchedule.Every(TimeSpan.Parse(\"00:00:30\", CultureInfo.InvariantCulture)).AlsoAtStart())|--every|00:00:30|--at-start" \
    "$daily_start_name|            .AddRecurringCommand<${daily_start_name}Command, Guid>(\"$module:$daily_start_name\", RecurringSchedule.DailyAt(new TimeOnly(4, 30), \"America/Toronto\").AlsoAtStart().WithRetries(TimeSpan.Parse(\"01:00:00\", CultureInfo.InvariantCulture), 2))|--daily-at|04:30|--time-zone|America/Toronto|--retry|01:00:00x2|--at-start"; do
    IFS='|' read -r -a parts <<< "$slice"
    generate_command "$module" "${parts[0]}" "${parts[@]:2}"
    if ! grep -Fxq "${parts[1]}" <<< "$command_output" || [[ "$command_output" != *"and once when the application starts, before the first instant of its schedule, or as $module:${parts[0]}:AtStart of the configuration says:"* ]]; then
      printf '%s\n' "$command_output" >&2
      echo "error: dotnet new hardslice-command ${parts[*]:2} did not print the registration of AddRecurringCommand with AlsoAtStart: ${parts[1]}" >&2
      exit 1
    fi
    register_slice hardslice-command "$command_output"
    if ! grep -Fxq "    public async Task Runs_a_cycle_at_start_before_the_first_instant_of_its_schedule()" "$tests/${parts[0]}/${parts[0]}Tests.cs" ||
      ! grep -Fxq "        var cycles = new RecurringCommandCycles<${parts[0]}Command, Guid>(app, start: TestInstants.Start);" "$tests/${parts[0]}/${parts[0]}Tests.cs"; then
      cat "$tests/${parts[0]}/${parts[0]}Tests.cs" >&2
      echo "error: the integration tests of $module/${parts[0]} do not run its cycle at start at TestInstants.Start." >&2
      exit 1
    fi
  done

  echo "==> Generating $module/$start_only_name of $app_name, sent at start only, with dotnet new hardslice-command --at-start alone"
  generate_command "$module" "$start_only_name" --at-start --retry 00:05:00x2
  expected="            .AddRecurringCommand<${start_only_name}Command, Guid>(\"$module:$start_only_name\", RecurringSchedule.AtStart().WithRetries(TimeSpan.Parse(\"00:05:00\", CultureInfo.InvariantCulture), 2))"
  if ! grep -Fxq "$expected" <<< "$command_output" || [[ "$command_output" != *"send the command once when the application starts, and never again until the next start"* ]]; then
    printf '%s\n' "$command_output" >&2
    echo "error: dotnet new hardslice-command --at-start --retry 00:05:00x2 did not print the registration of AddRecurringCommand with AtStart: $expected" >&2
    exit 1
  fi
  register_slice hardslice-command "$command_output"
  if ! grep -Fxq "    public async Task Creates_at_start_what_is_missing_then_never_writes_it_again()" "$tests/$start_only_name/${start_only_name}Tests.cs" ||
    ! grep -Fxq "        var second = new RecurringCommandCycles<${start_only_name}Command, Guid>(app, start: TestInstants.Start.AddDays(1));" "$tests/$start_only_name/${start_only_name}Tests.cs" ||
    ! grep -Fxq "public sealed record ${start_only_name}Command : ISystemCommand<Guid>;" "$app_src/Features/$module/$start_only_name/$start_only_name.cs"; then
    cat "$tests/$start_only_name/${start_only_name}Tests.cs" >&2
    echo "error: dotnet new hardslice-command --at-start did not generate the system command $module/$start_only_name with its test of two starts." >&2
    exit 1
  fi

  echo "==> Generating the condition of $module/$every_start_name, which never holds it back, with dotnet new hardslice-condition --never-holds-back"
  if ! condition_output="$(new_item hardslice-condition --project "$project" --module "$module" --command "$every_start_name" --never-holds-back)"; then
    printf '%s\n' "$condition_output" >&2
    echo "error: dotnet new hardslice-condition --never-holds-back failed on the command $module/$every_start_name of $app_name." >&2
    exit 1
  fi
  if grep -q 'Holds_a_cycle_back' "$tests/$every_start_name/${every_start_name}ConditionTests.cs" ||
    ! grep -Fxq "    public async Task Lets_a_cycle_go_and_sends_the_command()" "$tests/$every_start_name/${every_start_name}ConditionTests.cs" ||
    ! grep -Fxq "        var cycles = RecurringCommandCycles.Of(app, (${every_start_name}Command command) => command);" "$tests/$every_start_name/${every_start_name}ConditionTests.cs"; then
    cat "$tests/$every_start_name/${every_start_name}ConditionTests.cs" >&2
    echo "error: dotnet new hardslice-condition --never-holds-back generated the test of a cycle held back, or no test that lets a cycle go." >&2
    exit 1
  fi
  register_after_handler "$module" "$every_start_name" Guid "            .AddScoped<IRecurringCommandCondition<${every_start_name}Command>, ${every_start_name}Condition>()"

  # The conditions throw until their rule is written, which fails every cycle of their command. The handlers of the commands at start
  # throw too. The retries of $daily_start_name pass as generated, and so does the endpoint of $endpoint_name, which no condition checks.
  echo "==> Checking that $app_name builds the conditions and the commands at start without HardSlice diagnostic and fails the check on their TODO(hardslice): tests only"
  expect_check_fails_on_todo_tests_only "the conditions and the commands at start of $module" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$every_name.${every_name}ConditionTests.Holds_a_cycle_back_with_its_reason" \
      "$app_name.IntegrationTests.Features.$module.$every_name.${every_name}ConditionTests.Lets_a_cycle_go_and_sends_the_command" \
      "$app_name.IntegrationTests.Features.$module.$every_name.${every_name}Tests.Runs_a_cycle_at_each_interval" \
      "$app_name.IntegrationTests.Features.$module.$endpoint_name.${endpoint_name}ConditionTests.Holds_a_cycle_back_with_its_reason" \
      "$app_name.IntegrationTests.Features.$module.$endpoint_name.${endpoint_name}ConditionTests.Lets_a_cycle_go_and_sends_the_command" \
      "$app_name.IntegrationTests.Features.$module.$every_start_name.${every_start_name}ConditionTests.Lets_a_cycle_go_and_sends_the_command" \
      "$app_name.IntegrationTests.Features.$module.$every_start_name.${every_start_name}Tests.Runs_a_cycle_at_each_interval" \
      "$app_name.IntegrationTests.Features.$module.$every_start_name.${every_start_name}Tests.Runs_a_cycle_at_start_before_the_first_instant_of_its_schedule" \
      "$app_name.IntegrationTests.Features.$module.$daily_start_name.${daily_start_name}Tests.Runs_a_cycle_every_day_at_its_local_time" \
      "$app_name.IntegrationTests.Features.$module.$daily_start_name.${daily_start_name}Tests.Runs_a_cycle_at_start_before_the_first_instant_of_its_schedule" \
      "$app_name.IntegrationTests.Features.$module.$start_only_name.${start_only_name}Tests.Creates_at_start_what_is_missing_then_never_writes_it_again" | LC_ALL=C sort)"

  # The cycle at start of $every_start_name comes at TestInstants.Start, its three cycles 30, 60 and 90 seconds after it. Toronto is
  # UTC-5 in January: the nights of $daily_start_name are at 09:30 UTC, the second one the day after TestInstants.Start. Started at
  # 02:00 UTC on the day after, 21:00 the evening before in Toronto, its cycle at start comes then, and its next night at 09:30 UTC.
  echo "==> Checking that the reference completion of the conditions and of the commands at start of $module passes the check of $app_name"
  complete_condition "$module" "$every_name"
  complete_condition "$module" "$endpoint_name"
  complete_condition_never_holding_back "$module" "$every_start_name"
  complete_command_at_start "$module" "$every_start_name" "ShouldBe(TestInstants.Start.AddSeconds(90))"
  complete_command_at_start "$module" "$daily_start_name" "ShouldBe(TestInstants.Start.AddDays(1).AddMinutes(30))"
  complete_command_at_start_only "$module" "$start_only_name"
  if ! NAME="$daily_start_name" awk '
      { lines[NR] = $0 }
      END {
        for (i = 1; i < NR; i++) print lines[i]
        print ""
        print "    [Fact]"
        print "    public async Task Runs_its_cycle_at_start_on_the_evening_before_in_its_time_zone()"
        print "    {"
        print "        await using var app = new AppFactory(database);"
        print "        var start = new DateTimeOffset(2100, 1, 5, 2, 0, 0, TimeSpan.Zero);"
        print "        var cycles = new RecurringCommandCycles<" ENVIRON["NAME"] "Command, Guid>(app, start: start);"
        print ""
        print "        (await cycles.NextDueAsync()).ShouldBe(start);"
        print "        (await cycles.RunNextAsync()).ShouldNotBe(Guid.Empty);"
        print "        (await cycles.NextDueAsync()).ShouldBe(new DateTimeOffset(2100, 1, 5, 9, 30, 0, TimeSpan.Zero));"
        print "    }"
        print lines[NR]
        if (lines[NR] != "}") exit 1
      }' "$tests/$daily_start_name/${daily_start_name}Tests.cs" > "$work/test.cs"; then
    echo "error: the integration test of $module/$daily_start_name does not end with the closing brace of its class." >&2
    exit 1
  fi
  mv "$work/test.cs" "$tests/$daily_start_name/${daily_start_name}Tests.cs"
  bash "$app/scripts/check.sh"

  for slice in "$every_name" "$endpoint_name" "$every_start_name" "$daily_start_name" "$start_only_name"; do
    rm -r "${app_src:?}/Features/${module:?}/${slice:?}" "${tests:?}/${slice:?}"
  done
  mv "$work/module-condition-template.backup" "$module_file"
}

# The DTO that dotnet new hardslice-query names after the slice <name>: the name without its first word, the verb of the use case,
# followed by Dto, such as BookingSummaryDto for GetBookingSummary. A name of one word, or whose first word is a single capital,
# is kept whole.
query_dto() {
  printf '%sDto\n' "$(sed -E 's/^[A-Z][a-z0-9]+([A-Z])/\1/' <<< "$1")"
}

# Generates the query slice <module>/<name> with the remaining options, checks that its two files exist, and the unit tests of
# its validator with --result filtered, --result page, --result summary, or --parameters with any other result, such as the keys of a single
# result or the filters of a computed one, and leaves the printed instructions in $query_output.
generate_query() {
  local module="$1"
  local name="$2"
  shift 2
  local generated
  local unit_test="tests/$app_name.Tests/Features/$module/$name/${name}ValidatorTests.cs"

  if ! query_output="$(new_item hardslice-query --project "src/$app_name/$app_name.csproj" --module "$module" --name "$name" "$@")"; then
    printf '%s\n' "$query_output" >&2
    echo "error: dotnet new hardslice-query failed on the slice $module/$name of $app_name." >&2
    exit 1
  fi
  for generated in "src/$app_name/Features/$module/$name/$name.cs" \
    "tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs"; do
    if [[ ! -f "$app/$generated" ]]; then
      printf '%s\n' "$query_output" >&2
      echo "error: dotnet new hardslice-query did not create $generated in $app_name." >&2
      exit 1
    fi
  done
  if [[ " $* " == *" --result filtered "* || " $* " == *" --result page "* || " $* " == *" --result summary "* ||
    " $* " == *" --parameters "* ]]; then
    if [[ ! -f "$app/$unit_test" ]]; then
      echo "error: dotnet new hardslice-query $* did not create $unit_test in $app_name." >&2
      exit 1
    fi
  elif [[ -e "$app/tests/$app_name.Tests/Features/$module/$name" ]]; then
    echo "error: dotnet new hardslice-query created unit tests for the slice $module/$name of $app_name, which has no validator." >&2
    exit 1
  fi
}

# The reference completion of the integration tests <test-file>... of query slices generated by dotnet new hardslice-query: each
# stores an aggregate of type <aggregate> created by <create> and asserts the identifier it reads.
complete_query_tests() {
  local aggregate="$1"
  local create="$2"
  shift 2
  local test_file

  for test_file in "$@"; do
    CREATE="$create" AGGREGATE="$aggregate" awk '
      /^        Assert\.Fail\("TODO\(hardslice\): / { next }
      /^        throw new NotImplementedException\($/ { skipping = 1; next }
      skipping {
        if ($0 ~ /and return its identifier\."\);$/) {
          print "        var stored = " ENVIRON["CREATE"] ";"
          print "        db.Set<" ENVIRON["AGGREGATE"] ">().Add(stored);"
          print "        await db.SaveChangesAsync(TestContext.Current.CancellationToken);"
          print "        return stored.Id.Value;"
          skipping = 0
        }
        next
      }
      { print }' "$test_file" > "$work/test.cs"
    mv "$work/test.cs" "$test_file"
  done
}

# PB-154: the reference completion of the command slice <module>/<name> whose fields come from its route: its handler returns
# <returned>, an expression of the fields of the command, and the TODO(hardslice): line of its test becomes <asserted>.
complete_route_command() {
  local module="$1"
  local name="$2"
  local returned="$3"
  local asserted="$4"
  local slice="$app_src/Features/$module/$name/$name.cs"
  local integration_test="$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs"

  sed '/throw new NotImplementedException(/,/Never call SaveChangesAsync\.");/c\
        '"$returned"';' "$slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$slice"
  sed 's/^        Assert\.Fail("TODO(hardslice): .*/        '"$asserted"'/' "$integration_test" > "$work/test.cs"
  mv "$work/test.cs" "$integration_test"
  if grep -l 'TODO(hardslice):' "$slice" "$integration_test"; then
    echo "error: the reference completion of $module/$name leaves TODO(hardslice): markers." >&2
    exit 1
  fi
}

# PB-154: the reference completion of the query <module>/<name> of <aggregate>, read by the text key Code: the key is the
# identifier of the aggregate written as text, which the validator requires, so the tests send it, a fixed one when no aggregate
# is stored, and the test of the format refuses not-a-guid.
complete_key_query() {
  local module="$1"
  local name="$2"
  local aggregate="$3"
  local create="$4"
  local slice="$app_src/Features/$module/$name/$name.cs"
  local integration_test="$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs"
  local unit_test="$app/tests/$app_name.Tests/Features/$module/$name/${name}ValidatorTests.cs"
  local known=0f8fad5b-d9cb-469f-a165-70867728950e

  complete_query_tests "$aggregate" "$create" "$integration_test"
  sed -e "s|^            // TODO(hardslice): keep the $aggregate that the keys of the query name, .*|            .Where(aggregate => aggregate.Id == new ${aggregate}Id(Guid.Parse(query.Code!)))|" \
    -e 's|^        RuleFor(query => query.Code).NotEmpty();$|        RuleFor(query => query.Code).NotEmpty().Must(code => Guid.TryParse(code, out _));|' "$slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$slice"
  sed -e "s|filter == \"code\" ? value : \"value\"|filter == \"code\" ? value : \"$known\"|" \
    -e '0,/GetAsync(RouteWith(), /s//GetAsync(RouteWith("code", id.ToString()), /' \
    -e 's|\[InlineData("code", "refused-value")\]|[InlineData("code", "not-a-guid")]|' "$integration_test" > "$work/test.cs"
  mv "$work/test.cs" "$integration_test"
  sed "s|Query(\"value\")|Query(\"$known\")|" "$unit_test" > "$work/test.cs"
  mv "$work/test.cs" "$unit_test"
  if grep -l 'TODO(hardslice):' "$slice" "$integration_test" "$unit_test"; then
    echo "error: the reference completion of $module/$name leaves TODO(hardslice): markers." >&2
    exit 1
  fi
}

# Generates a query slice of module <module>, which must exist, reading <aggregate>, an aggregate of the domain of the module
# whose identifier is an <aggregate>Id, through every path of dotnet new hardslice-query: refusals, instructions, a forgotten
# registration, the TODO(hardslice): tests of the three results (<name> single, <many-name> many, <filtered-name> filtered by a
# date, whose request without date is answered 400), an unknown aggregate, then the reference completion, in which <create> is
# the expression that creates an aggregate to store. The module file is restored and the slices removed at the end.
probe_query_template() {
  local module="$1"
  local name="$2"
  local many_name="$3"
  local filtered_name="$4"
  local aggregate="$5"
  local create="$6"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local project="src/$app_name/$app_name.csproj"
  local slice_name
  local test_output
  local build_output
  local test_file
  local refusal
  local -a fields
  local dto="$(query_dto "$name")"
  local many_dto="$(query_dto "$many_name")"
  local filtered_dto="$(query_dto "$filtered_name")"
  local filtered_slice="$app_src/Features/$module/$filtered_name/$filtered_name.cs"

  cp "$module_file" "$work/module.backup"

  echo "==> Checking that dotnet new hardslice-query refuses an unreadable application, an invalid name, module or aggregate, and a missing module or aggregate in $app_name"
  expect_item_refused hardslice-query "a run without the web project" "with --project src/<App>/<App>.csproj" --module "$module" --name "$name" --aggregate "$aggregate"
  expect_item_refused hardslice-query "a run without name" "--name is required" --project "$project" --module "$module" --aggregate "$aggregate"
  expect_item_refused hardslice-query "a name that is not PascalCase" "--name 'list-slots' is not PascalCase" --project "$project" --module "$module" --name list-slots --aggregate "$aggregate"
  expect_item_refused hardslice-query "a name with the Query suffix" "--name '${name}Query' ends with Query" --project "$project" --module "$module" --name "${name}Query" --aggregate "$aggregate"
  expect_item_refused hardslice-query "a module that is not PascalCase" "--module 'payments' is not PascalCase" --project "$project" --module payments --name "$name" --aggregate "$aggregate"
  expect_item_refused hardslice-query "a module that does not exist" "module 'Payments' does not exist: src/$app_name/Features/Payments/PaymentsModule.cs was not found. Create the module first with dotnet new hardslice-module --project src/$app_name/$app_name.csproj --name Payments" --project "$project" --module Payments --name "$name" --aggregate "$aggregate"
  expect_item_refused hardslice-query "a run without aggregate" "error: --aggregate is required: the aggregate root that the query reads, a type of src/$app_name.Domain/$module/, such as --aggregate Booking. A query that computes its DTO from the services of its module, without stored aggregate, takes --result computed instead, or --result computed-many for a list of DTOs." --project "$project" --module "$module" --name "$name"
  expect_item_refused hardslice-query "an aggregate that is not PascalCase" "--aggregate 'room-slot' is not PascalCase" --project "$project" --module "$module" --name "$name" --aggregate room-slot
  # 'list' is not a value: dotnet new would read '--result list' as its list command.
  expect_item_refused hardslice-query "an unknown result" "'list' is not a valid value for --result" --project "$project" --module "$module" --name "$name" --aggregate "$aggregate" --result=list

  echo "==> Checking that dotnet new hardslice-query refuses a filtered result without its filters, filters without filtered result, and filters it cannot generate in $app_name"
  for refusal in "a filtered result without --parameters|--result filtered needs --parameters <Name>:<Type>[,<Name>:<Type>...]|--result|filtered" \
    "a key of a single result that its route does not name|--result single reads one $aggregate by the keys of --parameters 'Date:DateOnly', which --route|--parameters|Date:DateOnly" \
    "a filter of a list of every aggregate|--parameters 'Date:DateOnly' lists the filters of --result filtered|--result|many|--parameters|Date:DateOnly" \
    "a filter without type|--parameters 'Date' is not a list of <Name>:<Type>|--result|filtered|--parameters|Date" \
    "a filter whose name is not PascalCase|--parameters 'Date:DateOnly,roomId:Guid' is not a list of <Name>:<Type>|--result|filtered|--parameters|Date:DateOnly,roomId:Guid" \
    "a filter of a type it does not generate|--parameters 'Date:DateTime' gives Date the type 'DateTime', which is not one of string, bool, int, long, decimal, double, Guid, DateOnly, TimeOnly and DateTimeOffset|--result|filtered|--parameters|Date:DateTime" \
    "a filter named twice|--parameters 'Date:DateOnly,DATE:string' names Date twice, whatever its case|--result|filtered|--parameters|Date:DateOnly,DATE:string"; do
    IFS='|' read -r -a fields <<< "$refusal"
    expect_item_refused hardslice-query "${fields[0]}" "${fields[1]}" --project "$project" --module "$module" --name "$filtered_name" --aggregate "$aggregate" "${fields[@]:2}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-query refused ${fields[0]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done
  # PB-105 keeps no compatibility: the former option is unknown to dotnet new, which refuses it before the template.
  expect_item_refused hardslice-query "the former --parameter" "'--parameter' is not a valid option" --project "$project" --module "$module" --name "$filtered_name" \
    --aggregate "$aggregate" --result filtered --parameter Date:DateOnly

  echo "==> Generating the query slice $module/$name of $app_name with dotnet new hardslice-query"
  generate_query "$module" "$name" --aggregate "$aggregate"
  for expected in "Register the slice in src/$app_name/Features/$module/${module}Module.cs:" \
    "using $app_name.Features.$module.$name;" \
    "            .AddScoped<IRequestHandler<${name}Query, ${dto}?>, ${name}Handler>()" \
    "        ${name}Endpoint.Map(group);"; do
    if ! grep -Fxq -- "$expected" <<< "${query_output//Manual instructions: /}"; then
      printf '%s\n' "$query_output" >&2
      echo "error: dotnet new hardslice-query did not print the line '$expected'." >&2
      exit 1
    fi
  done
  if ! grep -Fxq "public sealed record $dto(Guid Id);" "$app_src/Features/$module/$name/$name.cs"; then
    echo "error: dotnet new hardslice-query did not name the DTO of $module/$name $dto, the name of the slice without its verb." >&2
    exit 1
  fi
  if grep -q 'MyApp\|ModuleName\|QueryName\|AggregateName\|ResultDtoName\|query-route\|module-route' \
    "$app_src/Features/$module/$name/$name.cs" "$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs"; then
    echo "error: the slice $module/$name generated in $app_name keeps a placeholder of the template." >&2
    exit 1
  fi
  if ! grep -Fq "db.Set<$aggregate>()" "$app_src/Features/$module/$name/$name.cs" ||
    ! grep -Fxq "            .AsNoTracking()" "$app_src/Features/$module/$name/$name.cs"; then
    echo "error: the handler of $module/$name does not read $aggregate with AsNoTracking()." >&2
    exit 1
  fi
  expect_item_refused hardslice-query "a slice that exists" "--force" --project "$project" --module "$module" --name "$name" --aggregate "$aggregate"

  # The endpoint is mapped, so the build passes: only the test of the host and the generated tests see the forgotten registration.
  echo "==> Checking that the test of the host names the handler of $module/$name that ${module}Module does not register"
  register_slice hardslice-query "$query_output" without-registrations
  if test_output="$(
    cd "$app"
    dotnet build "$app_name.slnx" 2>&1 &&
      dotnet test --project "tests/$app_name.IntegrationTests/$app_name.IntegrationTests.csproj" --no-build 2>&1
  )"; then
    echo "error: the integration tests of $app_name passed with a query slice its module does not register." >&2
    exit 1
  fi
  test_output="$(strip_ansi <<< "$test_output")"
  for expected in "failed $app_name.IntegrationTests.ProgramTests.Resolves_every_handler_and_validator_of_the_application_by_its_contract" \
    "'${name}Handler' as 'IRequestHandler<${name}Query, ${dto}>'" \
    "failed $app_name.IntegrationTests.Features.$module.$name.${name}Tests.Returns_404_for_an_unknown_aggregate"; do
    if [[ "$test_output" != *"$expected"* ]]; then
      printf '%s\n' "$test_output" >&2
      echo "error: the integration tests of $app_name did not report '$expected' for the unregistered slice $module/$name." >&2
      exit 1
    fi
  done
  echo "    ProgramTests names '${name}Handler'"
  cp "$work/module.backup" "$module_file"

  # The three results at once: each fails the check on its TODO(hardslice): test only, the 404 of the single result passes, and
  # so do the validator tests of the filtered result and its 400 on a request without date.
  echo "==> Checking that $app_name builds the registered query slices $module/$name, $module/$many_name (--result many) and $module/$filtered_name (--result filtered --parameters Date:DateOnly) without HardSlice diagnostic, HS006 included, and fails the check on their TODO(hardslice): tests only"
  register_slice hardslice-query "$query_output"
  generate_query "$module" "$many_name" --aggregate "$aggregate" --result many
  if ! grep -Fxq "            .AddScoped<IRequestHandler<${many_name}Query, IReadOnlyList<${many_dto}>>, ${many_name}Handler>()" <<< "${query_output//Manual instructions: /}"; then
    printf '%s\n' "$query_output" >&2
    echo "error: dotnet new hardslice-query --result many did not register a handler that returns a list." >&2
    exit 1
  fi
  register_slice hardslice-query "$query_output"
  generate_query "$module" "$filtered_name" --aggregate "$aggregate" --result filtered --parameters Date:DateOnly
  for expected in "using FluentValidation;" \
    "            .AddScoped<IRequestHandler<${filtered_name}Query, IReadOnlyList<${filtered_dto}>>, ${filtered_name}Handler>()" \
    "            .AddScoped<IValidator<${filtered_name}Query>, ${filtered_name}Validator>()"; do
    if ! grep -Fxq -- "$expected" <<< "${query_output//Manual instructions: /}"; then
      printf '%s\n' "$query_output" >&2
      echo "error: dotnet new hardslice-query --result filtered did not print the line '$expected'." >&2
      exit 1
    fi
  done
  for expected in "public sealed record ${filtered_name}Query(DateOnly? Date) : IQuery<IReadOnlyList<${filtered_dto}>>;" \
    "public sealed record ${filtered_dto}(Guid Id);" \
    "        RuleFor(query => query.Date).NotNull();" \
    "        group.MapGet(\"/$(sed 's/\([a-z0-9]\)\([A-Z]\)/\1-\2/g' <<< "$filtered_name" | tr '[:upper:]' '[:lower:]')\", async ([AsParameters] ${filtered_name}Query query, IMediator mediator, CancellationToken cancellationToken) =>"; do
    if ! grep -Fxq -- "$expected" "$filtered_slice"; then
      cat "$filtered_slice" >&2
      echo "error: the slice $module/$filtered_name does not hold the line: $expected" >&2
      exit 1
    fi
  done
  if ! grep -Fxq "public sealed record $many_dto(Guid Id);" "$app_src/Features/$module/$many_name/$many_name.cs" ||
    ! grep -Fxq '    private const string QueryString = "?date=2026-11-04";' "$app/tests/$app_name.IntegrationTests/Features/$module/$filtered_name/${filtered_name}Tests.cs" ||
    ! grep -Fxq '        problem.Errors.Keys.ShouldBe(["date"]);' "$app/tests/$app_name.IntegrationTests/Features/$module/$filtered_name/${filtered_name}Tests.cs"; then
    echo "error: dotnet new hardslice-query did not name the DTO of $module/$many_name $many_dto, or the tests of $module/$filtered_name do not read ?date=." >&2
    exit 1
  fi
  register_slice hardslice-query "$query_output"
  expect_check_fails_on_todo_tests_only "the generated query slices $module/$name, $module/$many_name and $module/$filtered_name" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$many_name.${many_name}Tests.Lists_a_stored_aggregate_as_its_dto" \
      "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Reads_a_stored_aggregate_as_its_dto" \
      "$app_name.IntegrationTests.Features.$module.$filtered_name.${filtered_name}Tests.Lists_the_stored_aggregates_that_its_filters_select" | LC_ALL=C sort)"
  cp "$module_file" "$work/module-registered.backup"

  # A registered slice, so that HS015 has nothing to report: the compiler alone names the aggregate it does not find.
  echo "==> Checking that an unknown aggregate fails the build of $app_name with a compiler error that names it, without HardSlice diagnostic"
  for result in single many; do
    slice_name="Read${result^}Unknown${aggregate}"
    generate_query "$module" "$slice_name" --aggregate "Unknown$aggregate" --result "$result"
    register_slice hardslice-query "$query_output"
  done
  if build_output="$(cd "$app" && dotnet build "$app_name.slnx" 2>&1)"; then
    echo "error: $app_name builds query slices that read the unknown aggregate Unknown$aggregate." >&2
    exit 1
  fi
  if ! grep -Eq "Features/$module/ReadSingleUnknown$aggregate/ReadSingleUnknown$aggregate\.cs\([0-9]+,[0-9]+\): error CS0246: The type or namespace name 'Unknown$aggregate' could not be found" <<< "$build_output" ||
    ! grep -Eq "Features/$module/ReadManyUnknown$aggregate/ReadManyUnknown$aggregate\.cs\([0-9]+,[0-9]+\): error CS0246: The type or namespace name 'Unknown$aggregate' could not be found" <<< "$build_output" ||
    grep -Eq '(error|warning) HS[0-9]{3}' <<< "$build_output"; then
    printf '%s\n' "$build_output" >&2
    echo "error: the build of $app_name did not name the unknown aggregate Unknown$aggregate with CS0246 alone." >&2
    exit 1
  fi
  echo "    error CS0246: The type or namespace name 'Unknown$aggregate' could not be found"
  for result in Single Many; do
    rm -r "$app_src/Features/$module/Read${result}Unknown$aggregate" "$app/tests/$app_name.IntegrationTests/Features/$module/Read${result}Unknown$aggregate"
  done
  cp "$work/module-registered.backup" "$module_file"

  # The reference completion: each test stores an aggregate created by <create> and asserts the identifier it reads, and the
  # filtered handler keeps every aggregate, the stored one included. No marker remains.
  echo "==> Checking that the reference completion of $module/$name, $module/$many_name and $module/$filtered_name passes the check of $app_name"
  complete_query_tests "$aggregate" "$create" "$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$many_name/${many_name}Tests.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$filtered_name/${filtered_name}Tests.cs"
  sed '/^            \/\/ TODO(hardslice): keep the /d' "$filtered_slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$filtered_slice"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of $module/$name, $module/$many_name and $module/$filtered_name leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  for slice_name in "$name" "$many_name" "$filtered_name"; do
    rm -r "$app_src/Features/$module/$slice_name" "$app/tests/$app_name.IntegrationTests/Features/$module/$slice_name"
  done
  rm -r "$app/tests/$app_name.Tests/Features/$module/${filtered_name:?}"
  mv "$work/module.backup" "$module_file"
  rm "$work/module-registered.backup"
}

# PB-155: a field or a filter of --parameters followed by ? is optional, and --result page reads one page of the aggregates that its
# filters select, with their total. In module <module>, the command <command-name> (--parameters
# Name:string,Address:string?,ContactId:Guid?), and in module <query-module>, the queries of <aggregate> <filtered-name> (--result
# filtered --parameters From:DateOnly,Status:string?) and <page-name> (--result page --parameters Status:string?). Before, a type
# followed by ?? and a filter named Page with --result page are refused with exit 105. The optional field and filters have no rule
# of presence nor key in the test of the 400, an optional Guid refuses Guid.Empty, and the page holds its size in its handler. Their
# TODO(hardslice): tests are those of the integration tests that the caller expects to fail.
generate_optional_parameters() {
  local module="$1"
  local command_name="$2"
  local query_module="$3"
  local filtered_name="$4"
  local page_name="$5"
  local aggregate="$6"
  local project="src/$app_name/$app_name.csproj"
  local page_type
  local generated
  local expected

  echo "==> Checking that dotnet new hardslice-command and hardslice-query refuse a type followed by ?? and a filter named Page with --result page in $app_name"
  expect_item_refused hardslice-command "a type followed by ??" "--parameters 'Name:string??' gives Name the type 'string??'" \
    --project "$project" --module "$module" --name "$command_name" --parameters 'Name:string??'
  expect_item_refused hardslice-query "a filter named Page with --result page" "--result page adds the filter Page, the number of the page, while --parameters 'Status:string?,Page:int' names it too" \
    --project "$project" --module "$query_module" --name "$page_name" --aggregate "$aggregate" --result page --parameters 'Status:string?,Page:int'
  expect_item_refused hardslice-query "--result page without --aggregate" "--aggregate is required" \
    --project "$project" --module "$query_module" --name "$page_name" --result page

  echo "==> Generating $module/$command_name, $query_module/$filtered_name and $query_module/$page_name with optional parameters in $app_name"
  generate_command "$module" "$command_name" --parameters 'Name:string,Address:string?,ContactId:Guid?'
  register_slice hardslice-command "$command_output"
  generate_query "$query_module" "$filtered_name" --aggregate "$aggregate" --result filtered --parameters 'From:DateOnly,Status:string?'
  register_slice hardslice-query "$query_output"
  generate_query "$query_module" "$page_name" --aggregate "$aggregate" --result page --parameters 'Status:string?'
  register_slice hardslice-query "$query_output"
  page_type="$(sed -E 's/^[A-Z][a-z0-9]+([A-Z])/\1/' <<< "$page_name")Page"
  for generated in "src/$app_name/Features/$module/$command_name/$command_name.cs|public sealed record ${command_name}Command(string? Name, string? Address, Guid? ContactId) : ICommand<Guid>;" \
    "src/$app_name/Features/$module/$command_name/$command_name.cs|        RuleFor(command => command.Name).NotEmpty();" \
    "src/$app_name/Features/$module/$command_name/$command_name.cs|        RuleFor(command => command.ContactId).NotEqual(Guid.Empty).When(command => command.ContactId is not null, ApplyConditionTo.CurrentValidator);" \
    "tests/$app_name.Tests/Features/$module/$command_name/${command_name}ValidatorTests.cs|        (await ValidateAsync(new ${command_name}Command(\"value\", null, null)))" \
    "tests/$app_name.Tests/Features/$module/$command_name/${command_name}ValidatorTests.cs|        result.Errors.Select(error => error.PropertyName).ShouldBe([\"ContactId\"]);" \
    "tests/$app_name.IntegrationTests/Features/$module/$command_name/${command_name}Tests.cs|        problem.Errors.Keys.ShouldBe([\"name\"]);" \
    "src/$app_name/Features/$query_module/$filtered_name/$filtered_name.cs|public sealed record ${filtered_name}Query(DateOnly? From, string? Status) : IQuery<IReadOnlyList<$(query_dto "$filtered_name")>>;" \
    "src/$app_name/Features/$query_module/$filtered_name/$filtered_name.cs|        RuleFor(query => query.From).NotNull();" \
    "tests/$app_name.Tests/Features/$query_module/$filtered_name/${filtered_name}ValidatorTests.cs|        (await ValidateAsync(new ${filtered_name}Query(new DateOnly(2026, 11, 4), null)))" \
    "tests/$app_name.IntegrationTests/Features/$query_module/$filtered_name/${filtered_name}Tests.cs|    private const string QueryString = \"?from=2026-11-04&status=value\";" \
    "tests/$app_name.IntegrationTests/Features/$query_module/$filtered_name/${filtered_name}Tests.cs|        problem.Errors.Keys.ShouldBe([\"from\"]);" \
    "src/$app_name/Features/$query_module/$page_name/$page_name.cs|public sealed record ${page_name}Query(string? Status, int? Page) : IQuery<$page_type>;" \
    "src/$app_name/Features/$query_module/$page_name/$page_name.cs|public sealed record $page_type(IReadOnlyList<$(query_dto "$page_name")> Items, int Total, int Page, int PageSize);" \
    "src/$app_name/Features/$query_module/$page_name/$page_name.cs|    internal const int PageSize = 20;" \
    "tests/$app_name.Tests/Features/$query_module/$page_name/${page_name}ValidatorTests.cs|    public async Task Refuses_a_page_out_of_range(int page)" \
    "tests/$app_name.IntegrationTests/Features/$query_module/$page_name/${page_name}Tests.cs|        \$\"{Route}?page={page}\";" \
    "tests/$app_name.IntegrationTests/Features/$query_module/$page_name/${page_name}Tests.cs|    public async Task Reads_the_first_page_when_the_request_gives_none()"; do
    expected="${generated#*|}"
    if ! grep -Fxq -- "$expected" "$app/${generated%%|*}"; then
      cat "$app/${generated%%|*}" >&2
      echo "error: ${generated%%|*} does not hold the line, for its optional parameters or its page: $expected" >&2
      exit 1
    fi
  done
  if grep -n 'RuleFor(command => command\.Address)\|RuleFor(query => query\.Status)\|Names_every_missing_filter\|Rejects_a_request_without_its_filters' \
    "$app_src/Features/$module/$command_name/$command_name.cs" "$app_src/Features/$query_module/$filtered_name/$filtered_name.cs" \
    "$app_src/Features/$query_module/$page_name/$page_name.cs" "$app/tests/$app_name.Tests/Features/$query_module/$page_name/${page_name}ValidatorTests.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$query_module/$page_name/${page_name}Tests.cs"; then
    echo "error: an optional field or filter has a rule of presence, or a page without required filter tests their absence." >&2
    exit 1
  fi
  if grep -n 'ValuesWith\|OptionalGuidNames\|FirstOptional\|ResultPageName\|page-query-string\|required-query-string\|Parameter[A-Z][A-Za-z]*\|parameter-keys' \
    "$app_src/Features/$module/$command_name/$command_name.cs" "$app_src/Features/$query_module/$filtered_name/$filtered_name.cs" \
    "$app_src/Features/$query_module/$page_name/$page_name.cs" \
    "$app/tests/$app_name.Tests/Features/$module/$command_name/${command_name}ValidatorTests.cs" \
    "$app/tests/$app_name.Tests/Features/$query_module/$filtered_name/${filtered_name}ValidatorTests.cs" \
    "$app/tests/$app_name.Tests/Features/$query_module/$page_name/${page_name}ValidatorTests.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$command_name/${command_name}Tests.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$query_module/$filtered_name/${filtered_name}Tests.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$query_module/$page_name/${page_name}Tests.cs"; then
    echo "error: a slice with optional parameters or a page keeps a placeholder of the template." >&2
    exit 1
  fi
  echo "    ${command_name}Command without rule of Address, ${filtered_name}Query without rule of Status, $page_type of ${page_name}Query"
}

# PB-155: the reference completion of the slices of generate_optional_parameters: the command returns its optional ContactId, which
# its test sends, and the queries store their aggregates and select every one, the page test reading 21 of them on 2 pages and 1.
complete_optional_parameters() {
  local module="$1"
  local command_name="$2"
  local query_module="$3"
  local filtered_name="$4"
  local page_name="$5"
  local aggregate="$6"
  local create="$7"
  local slice_name

  complete_route_command "$module" "$command_name" 'Task.FromResult(command.ContactId ?? Guid.Empty)' \
    '(await response.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken)).ShouldBe(command.ContactId!.Value);'
  for slice_name in "$filtered_name" "$page_name"; do
    complete_query_tests "$aggregate" "$create" "$app/tests/$app_name.IntegrationTests/Features/$query_module/$slice_name/${slice_name}Tests.cs"
    sed '/^ *\/\/ TODO(hardslice): /d' "$app_src/Features/$query_module/$slice_name/$slice_name.cs" > "$work/slice.cs"
    mv "$work/slice.cs" "$app_src/Features/$query_module/$slice_name/$slice_name.cs"
  done
}

# Removes the query slices of generate_optional_parameters, after the check of the caller: the command goes with its module.
remove_optional_parameters() {
  local query_module="$1"
  local slice_name

  shift
  for slice_name in "$@"; do
    rm -r "${app_src:?}/Features/$query_module/${slice_name:?}" "$app/tests/$app_name.IntegrationTests/Features/$query_module/${slice_name:?}" \
      "$app/tests/$app_name.Tests/Features/$query_module/${slice_name:?}"
  done
}

# PB-065: the slices choose their route under the group of their module and their method. Generates the module <module> with
# --route <group-route>, registered in Program.cs, with the command <name> (--route versions --method PUT) and the command
# <delete-name> (--method DELETE, which reads its Id from its route), and in module <query-module>, the query <query-name> of
# <aggregate> (--route trips). Before, each route or method that a slice could not map is refused with exit 105. The check fails
# on their TODO(hardslice): tests only, the 400 of the PUT and of the DELETE and the 404 of the query passing on their routes, then
# passes after their reference completion, in which <create> creates the aggregate to store. Everything is removed at the end.
# PB-154: each field that a route names is read from the route, whatever the method. In module <module>, the command <role-name>
# (PUT {id:guid}/role --parameters Role:string) reads Id from its route and Role from its body, ignored in its JSON, and its 400
# names role. The command <contact-name> (DELETE {id:guid}/contacts/{contactId:guid}) reads both from its route, without body nor
# test of a 400. The command <template-name> (PUT templates/{key} --parameters Key:string,Subject:string,Body:string --response
# none) reads Key from its route, whose format its validator holds. In module <query-module>, the query <key-name> (--route
# codes/{code} --parameters Code:string) reads one DTO by a text key, answers 404 on a database of its own, and its validator
# refuses a malformed code, a TODO(hardslice): until its rule is written. Before, a field of a body with DELETE and a key of a
# single result that the route does not name are refused with exit 105. Their reference completion returns what the route gave,
# reads the aggregate by its identifier written as text, and refuses a code that is not a Guid.
# PB-155: the slices of generate_optional_parameters, <optional-name> in module <module>, <optional-filtered-name> and
# <optional-page-name> in module <query-module>, go through the same check, without a cycle of their own.
probe_slice_routes() {
  local module="$1"
  local group_route="$2"
  local name="$3"
  local delete_name="$4"
  local query_module="$5"
  local query_name="$6"
  local aggregate="$7"
  local create="$8"
  local role_name="$9"
  local contact_name="${10}"
  local template_name="${11}"
  local key_name="${12}"
  local optional_name="${13}"
  local optional_filtered_name="${14}"
  local optional_page_name="${15}"
  local project="src/$app_name/$app_name.csproj"
  local query_module_file="$app_src/Features/$query_module/${query_module}Module.cs"
  local key_dto
  local delete_route
  local -a fields
  local refusal
  local generated
  local expected

  cp "$app_src/Program.cs" "$work/Program-routes.cs.backup"
  cp "$query_module_file" "$work/query-module-routes.backup"
  delete_route="$(sed 's/\([a-z0-9]\)\([A-Z]\)/\1-\2/g' <<< "$delete_name" | tr '[:upper:]' '[:lower:]')"

  echo "==> Generating the module $module of $app_name under /$group_route with dotnet new hardslice-module --route"
  generate_module "$module" --route "$group_route"
  expect_group_route "$module" "/$group_route"
  register_module "$module_output"

  echo "==> Checking that dotnet new hardslice-command and hardslice-query refuse a route or a method that their slice cannot map in $app_name"
  for refusal in "hardslice-command|a route that is not made of words and route parameters|--route '/Schedule Versions' is not a route of lowercase words separated by hyphens, and route parameters between braces|--route|Schedule Versions" \
    "hardslice-command|a field of a body with DELETE|--method DELETE has no body, so its command reads each of its fields from its route, while --route '/{id:guid}/contacts' does not name Note of --parameters 'Note:string'|--route|{id:guid}/contacts|--method|DELETE|--parameters|Note:string" \
    "hardslice-command|the method of a query|--method GET only reads, while a command changes state|--method|get" \
    "hardslice-command|an unknown method|--method 'FETCH' is not POST, PUT, PATCH or DELETE|--method|FETCH" \
    "hardslice-query|a route that ends with a slash|--route '/trips/' is not a route of lowercase words separated by hyphens, and route parameters between braces|--route|trips/|--aggregate|$aggregate" \
    "hardslice-query|a route that names the id that a single result appends|--route '/{id:guid}' holds a parameter id, which --result single appends to it as /{id:guid}|--route|{id:guid}|--aggregate|$aggregate" \
    "hardslice-query|the method of a command|--method 'POST' is not GET: a query only reads and answers GET|--method|post|--aggregate|$aggregate" \
    "hardslice-query|a key of a single result that the route does not name|--result single reads one $aggregate by the keys of --parameters 'Code:string', which --route '/codes' must name each between braces|--route|codes|--parameters|Code:string|--aggregate|$aggregate"; do
    IFS='|' read -r -a fields <<< "$refusal"
    if [[ "${fields[0]}" == hardslice-command ]]; then
      expect_item_refused "${fields[0]}" "${fields[1]}" "${fields[2]}" --project "$project" --module "$module" --name "$name" "${fields[@]:3}"
    else
      expect_item_refused "${fields[0]}" "${fields[1]}" "${fields[2]}" --project "$project" --module "$query_module" --name "$query_name" "${fields[@]:3}"
    fi
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new ${fields[0]} refused ${fields[1]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  echo "==> Generating $module/$name (--route versions --method PUT), $module/$delete_name (--method DELETE) and $query_module/$query_name (--route trips) in $app_name"
  generate_command "$module" "$name" --route versions --method PUT
  register_slice hardslice-command "$command_output"
  generate_command "$module" "$delete_name" --method delete
  register_slice hardslice-command "$command_output"
  generate_query "$query_module" "$query_name" --aggregate "$aggregate" --route trips
  register_slice hardslice-query "$query_output"
  for generated in "src/$app_name/Features/$module/$name/$name.cs|        group.MapPut(\"/versions\", async (${name}Command command, IMediator mediator, CancellationToken cancellationToken) =>" \
    "tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs|    private const string Route = ${module}Module.Route + \"/versions\";" \
    "tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs|        var response = await app.CreateClient().PutAsJsonAsync(Route, command, TestContext.Current.CancellationToken);" \
    "src/$app_name/Features/$module/$delete_name/$delete_name.cs|        group.MapDelete(\"/$delete_route/{id:guid}\", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>" \
    "src/$app_name/Features/$module/$delete_name/$delete_name.cs|                TypedResults.Ok(await mediator.Send(new ${delete_name}Command(id), cancellationToken)))" \
    "src/$app_name/Features/$module/$delete_name/$delete_name.cs|            .ProducesValidationProblem();" \
    "tests/$app_name.IntegrationTests/Features/$module/$delete_name/${delete_name}Tests.cs|    private const string Route = ${module}Module.Route + \"/$delete_route\";" \
    "tests/$app_name.IntegrationTests/Features/$module/$delete_name/${delete_name}Tests.cs|        var response = await app.CreateClient().DeleteAsync(\$\"{Route}/{command.Id}\", TestContext.Current.CancellationToken);" \
    "tests/$app_name.IntegrationTests/Features/$module/$delete_name/${delete_name}Tests.cs|        var response = await app.CreateClient().DeleteAsync(\$\"{Route}/{Guid.Empty}\", TestContext.Current.CancellationToken);" \
    "src/$app_name/Features/$query_module/$query_name/$query_name.cs|        group.MapGet(\"/trips/{id:guid}\", async Task<Results<Ok<$(query_dto "$query_name")>, NotFound>> (Guid id, IMediator mediator, CancellationToken cancellationToken) =>" \
    "tests/$app_name.IntegrationTests/Features/$query_module/$query_name/${query_name}Tests.cs|    private const string Route = ${query_module}Module.Route + \"/trips\";"; do
    expected="${generated#*|}"
    if ! grep -Fxq -- "$expected" "$app/${generated%%|*}"; then
      cat "$app/${generated%%|*}" >&2
      echo "error: ${generated%%|*} does not hold the line, for its route or its method: $expected" >&2
      exit 1
    fi
  done
  echo "    PUT /$group_route/versions, DELETE /$group_route/$delete_route/{id:guid}, GET trips/{id:guid} of $query_module"

  echo "==> Generating $module/$role_name, $module/$contact_name and $module/$template_name, and $query_module/$key_name, which read the fields that their route names, in $app_name"
  generate_command "$module" "$role_name" --route '{id:guid}/role' --method PUT --parameters Role:string
  register_slice hardslice-command "$command_output"
  generate_command "$module" "$contact_name" --route '{id:guid}/contacts/{contactId:guid}' --method DELETE
  register_slice hardslice-command "$command_output"
  generate_command "$module" "$template_name" --route 'templates/{key}' --method PUT --parameters Key:string,Subject:string,Body:string --response none
  register_slice hardslice-command "$command_output"
  generate_query "$query_module" "$key_name" --aggregate "$aggregate" --route 'codes/{code}' --parameters Code:string
  register_slice hardslice-query "$query_output"
  key_dto="$(query_dto "$key_name")"
  for generated in "src/$app_name/Features/$module/$role_name/$role_name.cs|public sealed record ${role_name}Command([property: JsonIgnore] Guid? Id, string? Role) : ICommand<Guid>;" \
    "src/$app_name/Features/$module/$role_name/$role_name.cs|        group.MapPut(\"/{id:guid}/role\", async (Guid id, ${role_name}Command command, IMediator mediator, CancellationToken cancellationToken) =>" \
    "src/$app_name/Features/$module/$role_name/$role_name.cs|                TypedResults.Ok(await mediator.Send(command with { Id = id }, cancellationToken)))" \
    "src/$app_name/Features/$module/$role_name/$role_name.cs|        RuleFor(command => command.Id).NotNull();" \
    "tests/$app_name.IntegrationTests/Features/$module/$role_name/${role_name}Tests.cs|    private const string Route = ${module}Module.Route + \"/{id:guid}/role\";" \
    "tests/$app_name.IntegrationTests/Features/$module/$role_name/${role_name}Tests.cs|            .Replace(\"{id:guid}\", Uri.EscapeDataString(string.Create(CultureInfo.InvariantCulture, \$\"{command.Id}\")), StringComparison.Ordinal);" \
    "tests/$app_name.IntegrationTests/Features/$module/$role_name/${role_name}Tests.cs|        var response = await app.CreateClient().PutAsJsonAsync(RouteOf(command), command, TestContext.Current.CancellationToken);" \
    "tests/$app_name.IntegrationTests/Features/$module/$role_name/${role_name}Tests.cs|        var command = new ${role_name}Command(Guid.NewGuid(), null);" \
    "tests/$app_name.IntegrationTests/Features/$module/$role_name/${role_name}Tests.cs|        problem.Errors.Keys.ShouldBe([\"role\"]);" \
    "src/$app_name/Features/$module/$contact_name/$contact_name.cs|public sealed record ${contact_name}Command(Guid? Id, Guid? ContactId) : ICommand<Guid>;" \
    "src/$app_name/Features/$module/$contact_name/$contact_name.cs|        group.MapDelete(\"/{id:guid}/contacts/{contactId:guid}\", async (Guid id, Guid contactId, IMediator mediator, CancellationToken cancellationToken) =>" \
    "src/$app_name/Features/$module/$contact_name/$contact_name.cs|                TypedResults.Ok(await mediator.Send(new ${contact_name}Command(id, contactId), cancellationToken)))" \
    "tests/$app_name.IntegrationTests/Features/$module/$contact_name/${contact_name}Tests.cs|        var response = await app.CreateClient().DeleteAsync(RouteOf(command), TestContext.Current.CancellationToken);" \
    "src/$app_name/Features/$module/$template_name/$template_name.cs|public sealed record ${template_name}Command([property: JsonIgnore] string? Key, string? Subject, string? Body) : ICommand<bool>;" \
    "src/$app_name/Features/$module/$template_name/$template_name.cs|// Key, from the route parameter {key}: its binding takes any text, so the validator holds the rules of its format." \
    "src/$app_name/Features/$module/$template_name/$template_name.cs|                await mediator.Send(command with { Key = key }, cancellationToken) ? TypedResults.NoContent() : TypedResults.NotFound())" \
    "tests/$app_name.IntegrationTests/Features/$module/$template_name/${template_name}Tests.cs|            .Replace(\"{key}\", Uri.EscapeDataString(command.Key!), StringComparison.Ordinal);" \
    "tests/$app_name.IntegrationTests/Features/$module/$template_name/${template_name}Tests.cs|        problem.Errors.Keys.ShouldBe([\"subject\", \"body\"]);" \
    "src/$app_name/Features/$query_module/$key_name/$key_name.cs|public sealed record ${key_name}Query(string? Code) : IQuery<$key_dto?>;" \
    "src/$app_name/Features/$query_module/$key_name/$key_name.cs|        group.MapGet(\"/codes/{code}\", async Task<Results<Ok<$key_dto>, NotFound>> ([AsParameters] ${key_name}Query query, IMediator mediator, CancellationToken cancellationToken) =>" \
    "tests/$app_name.IntegrationTests/Features/$query_module/$key_name/${key_name}Tests.cs|    public async Task Returns_404_for_unknown_keys()" \
    "tests/$app_name.IntegrationTests/Features/$query_module/$key_name/${key_name}Tests.cs|    [InlineData(\"code\", \"refused-value\")]"; do
    expected="${generated#*|}"
    if ! grep -Fxq -- "$expected" "$app/${generated%%|*}"; then
      cat "$app/${generated%%|*}" >&2
      echo "error: ${generated%%|*} does not hold the line, for the fields of its route: $expected" >&2
      exit 1
    fi
  done
  if grep -n 'Rejects_an_invalid_command\|HttpValidationProblemDetails\|PostAsJsonAsync\|DeleteAsJsonAsync' \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$contact_name/${contact_name}Tests.cs"; then
    echo "error: the command $module/$contact_name, whose fields all come from its route, sends a body or tests its 400." >&2
    exit 1
  fi
  if grep -n 'replace each route parameter between braces\|RouteField\|RouteValuesAndBodyNulls\|route-field-bindings\|RequireAuthorizationChain\|Parameter[A-Z][A-Za-z]*\|parameter-keys\|command-route\|/{id:guid}/{id:guid}' \
    "$app_src/Features/$module/$role_name/$role_name.cs" "$app_src/Features/$module/$contact_name/$contact_name.cs" \
    "$app_src/Features/$module/$template_name/$template_name.cs" "$app_src/Features/$query_module/$key_name/$key_name.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$role_name/${role_name}Tests.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$contact_name/${contact_name}Tests.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$template_name/${template_name}Tests.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$query_module/$key_name/${key_name}Tests.cs"; then
    echo "error: a slice that reads the fields of its route keeps a placeholder or a marker of a route parameter of the template." >&2
    exit 1
  fi
  echo "    PUT {id:guid}/role (Id from the route, Role from the body), DELETE {id:guid}/contacts/{contactId:guid} without body, PUT templates/{key}, GET codes/{code} of $query_module"
  generate_optional_parameters "$module" "$optional_name" "$query_module" "$optional_filtered_name" "$optional_page_name" "$aggregate"

  # The tests of the 400 of the PUT and of the DELETE, and of the 404 of the query, reach their endpoints on the chosen routes.
  echo "==> Checking that $app_name builds the slices on their routes without HardSlice diagnostic and fails the check on their TODO(hardslice): tests only"
  expect_check_fails_on_todo_tests_only "the slices $module/$name, $module/$delete_name, $module/$role_name, $module/$contact_name, $module/$template_name, $query_module/$query_name and $query_module/$key_name" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$module.$delete_name.${delete_name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$module.$role_name.${role_name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$module.$contact_name.${contact_name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$module.$template_name.${template_name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$query_module.$query_name.${query_name}Tests.Reads_a_stored_aggregate_as_its_dto" \
      "$app_name.IntegrationTests.Features.$query_module.$key_name.${key_name}Tests.Reads_a_stored_aggregate_by_its_keys_as_its_dto" \
      "$app_name.IntegrationTests.Features.$query_module.$key_name.${key_name}Tests.Rejects_a_filter_that_its_validator_refuses_with_a_validation_problem_before_its_handler" \
      "$app_name.IntegrationTests.Features.$module.$optional_name.${optional_name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$query_module.$optional_filtered_name.${optional_filtered_name}Tests.Lists_the_stored_aggregates_that_its_filters_select" \
      "$app_name.IntegrationTests.Features.$query_module.$optional_page_name.${optional_page_name}Tests.Reads_the_selected_aggregates_page_by_page_with_their_total" | LC_ALL=C sort)"

  echo "==> Checking that the reference completion of the slices on their routes passes the check of $app_name"
  complete_command "$module" "$name"
  complete_command "$module" "$delete_name"
  complete_query_tests "$aggregate" "$create" "$app/tests/$app_name.IntegrationTests/Features/$query_module/$query_name/${query_name}Tests.cs"
  # The handlers return what the route gave them: a value that the route did not bind fails the test of the command.
  complete_route_command "$module" "$role_name" 'Task.FromResult(command.Role == "value" ? command.Id!.Value : Guid.Empty)' \
    '(await response.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken)).ShouldBe(command.Id!.Value);'
  complete_route_command "$module" "$contact_name" 'Task.FromResult(command.ContactId!.Value)' \
    '(await response.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken)).ShouldBe(command.ContactId!.Value);'
  complete_route_command "$module" "$template_name" 'Task.FromResult(command.Key == "value" \&\& command.Subject == "value")' \
    'response.IsSuccessStatusCode.ShouldBeTrue("The handler answers false, so 404, unless Key and Subject reach it.");'
  complete_key_query "$query_module" "$key_name" "$aggregate" "$create"
  complete_optional_parameters "$module" "$optional_name" "$query_module" "$optional_filtered_name" "$optional_page_name" "$aggregate" "$create"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of the slices on their routes leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  rm -r "$app_src/Features/$query_module/$query_name" "$app/tests/$app_name.IntegrationTests/Features/$query_module/$query_name"
  rm -r "${app_src:?}/Features/$query_module/${key_name:?}" "$app/tests/$app_name.IntegrationTests/Features/$query_module/${key_name:?}" \
    "$app/tests/$app_name.Tests/Features/$query_module/${key_name:?}"
  remove_optional_parameters "$query_module" "$optional_filtered_name" "$optional_page_name"
  remove_module "$module"
  mv "$work/query-module-routes.backup" "$query_module_file"
  mv "$work/Program-routes.cs.backup" "$app_src/Program.cs"
}

# PB-156: the reference completion of the command <module>/<name> of the singleton <singleton>, generated with --response none:
# its handler creates the row when there is none yet, and its test reads one row on its database of its own.
complete_singleton_command() {
  local module="$1"
  local name="$2"
  local singleton="$3"
  local slice="$app_src/Features/$module/$name/$name.cs"
  local integration_test="$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs"

  {
    printf 'using Microsoft.EntityFrameworkCore;\nusing %s.Domain.%s;\nusing %s.Shared.Persistence;\n' "$app_name" "$module" "$app_name"
    sed -e "s/^internal sealed class ${name}Handler : /internal sealed class ${name}Handler(AppDbContext db) : /" \
      -e "s/^    public Task<bool> Handle(${name}Command command, CancellationToken cancellationToken) =>\$/    public async Task<bool> Handle(${name}Command command, CancellationToken cancellationToken)/" \
      -e '/throw new NotImplementedException(/,/Never call SaveChangesAsync\.");/c\
    {\
        if (await db.Set<'"$singleton"'>().AnyAsync(row => row.Id == '"$singleton"'.SingletonId, cancellationToken))\
            return false;\
        db.Set<'"$singleton"'>().Add('"$singleton"'.Create());\
        return true;\
    }' "$slice"
  } > "$work/slice.cs"
  mv "$work/slice.cs" "$slice"
  {
    printf 'using Microsoft.EntityFrameworkCore;\nusing %s.Domain.%s;\n' "$app_name" "$module"
    sed 's/^        Assert\.Fail("TODO(hardslice): .*/        await using var db = isolated.CreateDbContext();\
        (await db.Set<'"$singleton"'>().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);/' "$integration_test"
  } > "$work/test.cs"
  mv "$work/test.cs" "$integration_test"
  if grep -l 'TODO(hardslice):' "$slice" "$integration_test"; then
    echo "error: the reference completion of $module/$name leaves TODO(hardslice): markers." >&2
    exit 1
  fi
}

# PB-156: the responses that a command lacked, and an aggregate of one row. Generates the module <module>, registered in Program.cs,
# its singleton <singleton> (hardslice-aggregate --singleton), migrated, the query <get-name>, which reads it without identifier,
# the commands <remove-name> (--aggregate --parameters none --response none, DELETE) and <update-name> (--aggregate
# --parameters LegalName:string --response none, PUT), which change it and answer 204, the command <forgot-name> (--parameters
# Email:string --response accepted), which answers 202 whatever its handler returns, and the command <session-name> (--response
# <module>Session), which returns a type of the contract of the module, written by the probe, and leaves its endpoint to write.
# Before, a list and keys of the singleton, --parameters id and --aggregate of an aggregate that is not a singleton, and --response
# accepted on a system command are refused with exit 105. The check fails on their TODO(hardslice): tests only, the values by default
# of the singleton and two first saves at the same time, which store one row, passing, then passes after their reference completion.
# Everything is removed at the end.
probe_command_responses() {
  local module="$1"
  local singleton="$2"
  local get_name="$3"
  local remove_name="$4"
  local update_name="$5"
  local forgot_name="$6"
  local session_name="$7"
  local project="src/$app_name/$app_name.csproj"
  local migrations="$app_src/Shared/Persistence/Migrations"
  local unit_test="$app/tests/$app_name.Tests/Domain/$module/${singleton}Tests.cs"
  local session="${module}Session"
  local dto
  local -a fields
  local refusal
  local generated
  local expected

  cp "$app_src/Program.cs" "$work/Program-responses.cs.backup"
  [[ ! -d "$migrations" ]] || cp -r "$migrations" "$work/responses-migrations.backup"
  dto="$(query_dto "$get_name")"

  echo "==> Generating the module $module of $app_name and its singleton $singleton with dotnet new hardslice-aggregate --singleton"
  generate_module "$module"
  register_module "$module_output"
  generate_aggregate "$module" "$singleton" --singleton
  if [[ ! -f "$app/src/$app_name.Domain/$module/$singleton.Singleton.cs" ]] ||
    ! grep -Eq "^    public static readonly ${singleton}Id SingletonId = new\(new Guid\(\"[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\"\)\);\$" "$app/src/$app_name.Domain/$module/$singleton.Singleton.cs" ||
    ! grep -Fxq "public sealed partial class $singleton : IAggregateRoot" "$app/src/$app_name.Domain/$module/$singleton.cs" ||
    ! grep -Fxq "    public static $singleton Create() => new(SingletonId);" "$app/src/$app_name.Domain/$module/$singleton.cs" ||
    grep -q 'New()' "$app/src/$app_name.Domain/$module/${singleton}Id.cs" ||
    [[ "$aggregate_output" != *"$singleton is a singleton, one row for the whole application under $singleton.SingletonId"* ]]; then
    printf '%s\n' "$aggregate_output" >&2
    cat "$app/src/$app_name.Domain/$module/"*.cs >&2
    echo "error: dotnet new hardslice-aggregate --singleton did not give $singleton its constant identifier SingletonId, in $singleton.Singleton.cs, and a factory method without New." >&2
    exit 1
  fi
  sed '/^        Assert\.Fail("TODO(hardslice): /,/Should\.Throw<DomainException>\.");$/d' "$unit_test" > "$work/test.cs"
  mv "$work/test.cs" "$unit_test"
  cat > "$app_src/Features/$module/$session.cs" <<CODE
namespace $app_name.Features.$module;

// What a command that opens a session returns: the member, and whether the session outlives the browser.
public sealed record $session(Guid MemberId, bool RememberMe);
CODE

  echo "==> Checking that dotnet new hardslice-query and hardslice-command refuse a list or keys of the singleton $singleton, --parameters id on it, an aggregate that is not a singleton, and --response accepted without endpoint in $app_name"
  for refusal in "hardslice-query|a list of a singleton|$singleton is a singleton, one row for the whole application (src/$app_name.Domain/$module/$singleton.Singleton.cs): a query reads it with --result single, by default, without --parameters|--aggregate|$singleton|--result|many" \
    "hardslice-query|keys of a singleton|$singleton is a singleton, one row for the whole application|--aggregate|$singleton|--route|codes/{code}|--parameters|Code:string" \
    "hardslice-command|--parameters id on a singleton|--parameters id names the aggregate that the command changes, while $singleton is a singleton|--aggregate|$singleton|--parameters|id" \
    "hardslice-command|an aggregate that is not a singleton|--aggregate '${module}Draft' is not a singleton of module $module: src/$app_name.Domain/$module/${module}Draft.Singleton.cs, which dotnet new hardslice-aggregate --singleton creates, was not found|--aggregate|${module}Draft" \
    "hardslice-command|--response accepted on a system command|--response accepted makes the endpoint answer 202 whatever the command returns, while a system command of --endpoint none, --every or --daily-at has no endpoint|--response|accepted|--endpoint|none"; do
    IFS='|' read -r -a fields <<< "$refusal"
    expect_item_refused "${fields[0]}" "${fields[1]}" "${fields[2]}" --project "$project" --module "$module" --name "$get_name" "${fields[@]:3}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new ${fields[0]} refused ${fields[1]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  echo "==> Generating $module/$get_name and $module/$remove_name and $module/$update_name on the singleton, $module/$forgot_name (--response accepted) and $module/$session_name (--response $session) in $app_name"
  generate_query "$module" "$get_name" --aggregate "$singleton" --route company
  register_slice hardslice-query "$query_output"
  generate_command "$module" "$remove_name" --aggregate "$singleton" --parameters none --response none --route company/logo --method DELETE
  register_slice hardslice-command "$command_output"
  generate_command "$module" "$update_name" --aggregate "$singleton" --parameters LegalName:string --response none --route company --method PUT
  register_slice hardslice-command "$command_output"
  generate_command "$module" "$forgot_name" --parameters Email:string --response accepted --route password/forgot
  register_slice hardslice-command "$command_output"
  generate_command "$module" "$session_name" --parameters Password:string --response "$session"
  register_slice hardslice-command "$command_output"
  for generated in "src/$app_name/Features/$module/$get_name/$get_name.cs|public sealed record ${get_name}Query : IQuery<$dto>;" \
    "src/$app_name/Features/$module/$get_name/$get_name.cs|        group.MapGet(\"/company\", async (IMediator mediator, CancellationToken cancellationToken) =>" \
    "src/$app_name/Features/$module/$get_name/$get_name.cs|            .Where(aggregate => aggregate.Id == $singleton.SingletonId)" \
    "src/$app_name/Features/$module/$get_name/$get_name.cs|        ?? Default;" \
    "src/$app_name/Features/$module/$remove_name/$remove_name.cs|public sealed record ${remove_name}Command : ICommand<bool>;" \
    "src/$app_name/Features/$module/$remove_name/$remove_name.cs|        group.MapDelete(\"/company/logo\", async Task<NoContent> (IMediator mediator, CancellationToken cancellationToken) =>" \
    "src/$app_name/Features/$module/$remove_name/$remove_name.cs|                return TypedResults.NoContent();" \
    "tests/$app_name.IntegrationTests/Features/$module/$remove_name/${remove_name}Tests.cs|            HttpStatusCode.NoContent," \
    "tests/$app_name.IntegrationTests/Features/$module/$remove_name/${remove_name}Tests.cs|        await using var isolated = await database.CreateIsolatedAsync();" \
    "src/$app_name/Features/$module/$update_name/$update_name.cs|public sealed record ${update_name}Command(string? LegalName) : ICommand<bool>;" \
    "src/$app_name/Features/$module/$update_name/$update_name.cs|        group.MapPut(\"/company\", async Task<NoContent> (${update_name}Command command, IMediator mediator, CancellationToken cancellationToken) =>" \
    "src/$app_name/Features/$module/$forgot_name/$forgot_name.cs|public sealed record ${forgot_name}Command(string? Email) : ICommand<bool>;" \
    "src/$app_name/Features/$module/$forgot_name/$forgot_name.cs|        group.MapPost(\"/password/forgot\", async Task<Accepted> (${forgot_name}Command command, IMediator mediator, CancellationToken cancellationToken) =>" \
    "src/$app_name/Features/$module/$forgot_name/$forgot_name.cs|                return TypedResults.Accepted((string?)null);" \
    "tests/$app_name.IntegrationTests/Features/$module/$forgot_name/${forgot_name}Tests.cs|    public async Task Answers_202_when_its_handler_returns_false()" \
    "src/$app_name/Features/$module/$session_name/$session_name.cs|public sealed record ${session_name}Command(string? Password) : ICommand<$session>;" \
    "src/$app_name/Features/$module/$session_name/$session_name.cs|    // TODO(hardslice): turn the $session that the command returns into the HTTP effect of the endpoint, once the pipeline validated"; do
    expected="${generated#*|}"
    if ! grep -Fxq -- "$expected" "$app/${generated%%|*}"; then
      cat "$app/${generated%%|*}" >&2
      echo "error: ${generated%%|*} does not hold the line, for its singleton or its response: $expected" >&2
      exit 1
    fi
  done
  if grep -n "record $session(\|AggregateName\|FixedResult\|ResponseTypeName\|SingletonIdValue\|ResultDtoName\|command-route\|query-route" \
    "$app_src/Features/$module/$get_name/$get_name.cs" "$app_src/Features/$module/$remove_name/$remove_name.cs" \
    "$app_src/Features/$module/$update_name/$update_name.cs" "$app_src/Features/$module/$forgot_name/$forgot_name.cs" \
    "$app_src/Features/$module/$session_name/$session_name.cs" "$app/tests/$app_name.IntegrationTests/Features/$module/"*/*.cs; then
    echo "error: a slice on the singleton $singleton or with a new response keeps a placeholder of the template, or declares $session again." >&2
    exit 1
  fi
  echo "    GET /company of $singleton, DELETE /company/logo and PUT /company answered 204, POST /password/forgot answered 202, $session of the contract"

  echo "==> Checking that $app_name migrates $singleton and fails the check on the TODO(hardslice): tests of its slices only"
  (
    cd "$app"
    dotnet tool restore > /dev/null
    dotnet ef migrations add "Add$singleton" --project "src/$app_name" --output-dir Shared/Persistence/Migrations > /dev/null
  )
  # The test of two first saves at the same time, and the read of the values by default, pass already.
  expect_check_fails_on_todo_tests_only "the slices of the module $module" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$get_name.${get_name}Tests.Reads_the_values_by_default_then_the_stored_aggregate_as_its_dto" \
      "$app_name.IntegrationTests.Features.$module.$remove_name.${remove_name}Tests.Handles_the_command" \
      "$app_name.IntegrationTests.Features.$module.$update_name.${update_name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$module.$forgot_name.${forgot_name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$module.$forgot_name.${forgot_name}Tests.Answers_202_when_its_handler_returns_false" \
      "$app_name.IntegrationTests.Features.$module.$session_name.${session_name}Tests.Handles_a_valid_command" | LC_ALL=C sort)"

  echo "==> Checking that the reference completion of the slices of the module $module passes the check of $app_name"
  complete_query_tests "$singleton" "$singleton.Create()" "$app/tests/$app_name.IntegrationTests/Features/$module/$get_name/${get_name}Tests.cs"
  complete_singleton_command "$module" "$remove_name" "$singleton"
  complete_singleton_command "$module" "$update_name" "$singleton"
  # The handler answers false to another address: 202 all the same.
  complete_route_command "$module" "$forgot_name" 'Task.FromResult(command.Email == "value")' \
    '(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBeEmpty();'
  awk -v command="new ${forgot_name}Command(\"value\")" '
    /public async Task Answers_202_when_its_handler_returns_false\(\)/ { unknown = 1 }
    unknown && index($0, command) { sub(/\("value"\)/, "(\"unknown\")"); unknown = 0 }
    { print }' "$app/tests/$app_name.IntegrationTests/Features/$module/$forgot_name/${forgot_name}Tests.cs" > "$work/test.cs"
  mv "$work/test.cs" "$app/tests/$app_name.IntegrationTests/Features/$module/$forgot_name/${forgot_name}Tests.cs"
  sed '/^    \/\/ TODO(hardslice): turn the /,/which Handles_a_valid_command expects\.$/d' "$app_src/Features/$module/$session_name/$session_name.cs" > "$work/slice.cs"
  mv "$work/slice.cs" "$app_src/Features/$module/$session_name/$session_name.cs"
  complete_route_command "$module" "$session_name" "Task.FromResult(new $session(Guid.NewGuid(), command.Password == \"value\"))" \
    "(await response.Content.ReadFromJsonAsync<$session>(TestContext.Current.CancellationToken))!.RememberMe.ShouldBeTrue();"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of the slices of the module $module leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  remove_module "$module"
  rm -r "${migrations:?}"
  [[ ! -d "$work/responses-migrations.backup" ]] || mv "$work/responses-migrations.backup" "$migrations"
  mv "$work/Program-responses.cs.backup" "$app_src/Program.cs"
}

# PB-157: the shapes of a query and of a command that serve, write and receive files. In module <module>, with its aggregate
# <aggregate>: GetPhotoFile (--result file), ExportPhotos (--result stream), ExportDayPhotos (--result stream, filtered by the route
# and the query string), PreviewCaption (--result computed --method POST --not-found), GetPhoto and ListPhotoPage (--can
# ProbeSessions.Admin, the policy of write_probe_session_scheme), UploadPhoto (--parameters Content:file), and, in module <reader>,
# GetDeskPhoto, which reads <module>.<aggregate>. Before, the shapes they cannot take are refused with exit 105. The check fails on
# their TODO(hardslice): tests only, the 304, the content type of the OpenAPI document, the 404 and the 400 of a file beyond its
# limit or missing passing as generated, then passes after their reference completion. Program.cs, AppFactory and the migrations
# are restored and the modules removed at the end.
probe_query_shapes() {
  local module="$1"
  local reader="$2"
  local aggregate="$3"
  local project="src/$app_name/$app_name.csproj"
  local migrations="$app_src/Shared/Persistence/Migrations"
  local app_factory="$app/tests/$app_name.IntegrationTests/AppFactory.cs"
  local features="$app_src/Features/$module"
  local tests="$app/tests/$app_name.IntegrationTests/Features/$module"
  local prefix="$app_name.IntegrationTests.Features.$module"
  local refusal
  local generated
  local expected
  local caption_dto
  local -a fields

  cp "$app_src/Program.cs" "$work/program-policy.backup"
  cp "$app_factory" "$work/app-factory-shapes.backup"
  [[ ! -d "$migrations" ]] || cp -r "$migrations" "$work/shapes-migrations.backup"

  echo "==> Generating the modules $module, with its aggregate $aggregate, and $reader in $app_name, whose session scheme is in Shared/Http"
  write_probe_session_scheme
  generate_module "$module"
  register_module "$module_output"
  generate_aggregate "$module" "$aggregate"
  # The aggregate keeps its generated state: the TODO(hardslice): of its unit test is not the subject of the probe.
  sed '/^        Assert\.Fail("TODO(hardslice): /,/");$/d' "$app/tests/$app_name.Tests/Domain/$module/${aggregate}Tests.cs" > "$work/test.cs"
  mv "$work/test.cs" "$app/tests/$app_name.Tests/Domain/$module/${aggregate}Tests.cs"
  generate_module "$reader"
  register_module "$module_output"
  if ! { grep -Fxq "using $app_name.Shared.Http;" "$work/app-factory-shapes.backup" || printf 'using %s.Shared.Http;\n' "$app_name"; awk '
      /^    internal static readonly Dictionary<string, Func<WebApplicationFactory<Program>, Task<HttpClient>>> AuthorizedClients =$/ { declared = 1 }
      { print }
      declared && /^        \{$/ && !added {
        print "            [ProbeSessions.Admin] = async app =>"
        print "            {"
        print "                var client = app.CreateClient();"
        print "                var session = await client.PostAsync(ProbeSessions.Route + \"?role=admin\", content: null, TestContext.Current.CancellationToken);"
        print "                session.EnsureSuccessStatusCode();"
        print "                return client;"
        print "            },"
        added = 1
      }
      END { if (!added) exit 1 }' "$work/app-factory-shapes.backup"; } > "$app_factory"; then
    echo "error: the AppFactory of $app_name has no AuthorizedClients to hold the client of ProbeAdmin." >&2
    exit 1
  fi

  echo "==> Checking that dotnet new hardslice-query and hardslice-command refuse the shapes of a file or of --can that they cannot take in $app_name"
  for refusal in "hardslice-query|--not-found on a list|--not-found answers 404 to the null DTO of --result computed|--aggregate|$aggregate|--result|many|--not-found" \
    "hardslice-query|POST without parameters|--method POST binds the parameters of the query from the JSON body of the request|--result|computed|--method|POST" \
    "hardslice-query|POST with a route parameter|--method POST reads every parameter of the query from the JSON body of the request, while --route '/captions/{text}' holds a route parameter|--result|computed|--method|POST|--parameters|Text:string|--route|captions/{text}" \
    "hardslice-query|a DTO of a stream|--result stream returns the FileStreamDto of Shared/Messaging|--aggregate|$aggregate|--result|stream|--dto|RowDto" \
    "hardslice-query|--can on a stream|--can adds CanAdmin to the one DTO of the response|--aggregate|$aggregate|--result|stream|--can|ProbeSessions.Admin" \
    "hardslice-query|a policy of --can with a space|--can 'probe admin' is not the name of a policy that the template can write|--aggregate|$aggregate|--can|probe admin" \
    "hardslice-query|an aggregate of another module that is not PascalCase|--aggregate '$module.photo' is not PascalCase|--aggregate|$module.photo" \
    "hardslice-command|a file beside another field|--parameters 'Content:file,Caption:string' gives a field the type file, which the command receives alone|--parameters|Content:file,Caption:string" \
    "hardslice-command|a file beside a field of the route|gives a field the type file, which the command receives alone, in a body in multipart/form-data, while it has other fields, from --parameters or from --route '/photos/{id:guid}/content'|--parameters|Content:file|--route|photos/{id:guid}/content" \
    "hardslice-command|a file without endpoint|--parameters 'Content:file' gives a field the type file, which an endpoint reads from its body in multipart/form-data, while the command has no endpoint|--parameters|Content:file|--endpoint|none"; do
    IFS='|' read -r -a fields <<< "$refusal"
    expect_item_refused "${fields[0]}" "${fields[1]}" "${fields[2]}" --project "$project" --module "$module" --name ProbeShape "${fields[@]:3}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new ${fields[0]} refused ${fields[1]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  echo "==> Generating the file, the streams, the computed query by POST, the queries of --can and the command that receives a file in $module, and $reader/GetDeskPhoto of $module.$aggregate, in $app_name"
  generate_query "$module" GetPhotoFile --aggregate "$aggregate" --result file --route photo-files
  register_slice hardslice-query "$query_output"
  generate_query "$module" ExportPhotos --aggregate "$aggregate" --result stream --route photos/export
  register_slice hardslice-query "$query_output"
  generate_query "$module" ExportDayPhotos --aggregate "$aggregate" --result stream --route 'photos/export/{day}' --parameters Day:DateOnly,Label:string?
  register_slice hardslice-query "$query_output"
  generate_query "$module" PreviewCaption --result computed --method POST --not-found --parameters Text:string --route captions/preview
  register_slice hardslice-query "$query_output"
  generate_query "$module" GetPhoto --aggregate "$aggregate" --route photos --can ProbeSessions.Admin
  if [[ "$query_output" != *"The endpoint fills CanAdmin of the DTO through IAuthorizationService with the authorization policy ProbeSessions.Admin"* ]]; then
    printf '%s\n' "$query_output" >&2
    echo "error: dotnet new hardslice-query --can did not say what its policy asks." >&2
    exit 1
  fi
  register_slice hardslice-query "$query_output"
  generate_query "$module" ListPhotoPage --aggregate "$aggregate" --result page --route photos/pages --can ProbeSessions.Admin
  register_slice hardslice-query "$query_output"
  generate_command "$module" UploadPhoto --parameters Content:file --response none --route uploads
  register_slice hardslice-command "$command_output"
  generate_query "$reader" GetDeskPhoto --aggregate "$module.$aggregate" --route photos
  register_slice hardslice-query "$query_output"
  caption_dto="$(query_dto PreviewCaption)"
  for generated in "$features/GetPhotoFile/GetPhotoFile.cs|                return TypedResults.Stream(file.Content, file.ContentType, entityTag: new EntityTagHeaderValue(\$\"\\\"{file.Tag}\\\"\"));" \
    "$features/GetPhotoFile/GetPhotoFile.cs|            .Produces(StatusCodes.Status304NotModified);" \
    "$features/ExportPhotos/ExportPhotos.cs|        Task.FromResult(new FileStreamDto(\"export-photos.csv\", \"text/csv\", async (output, writeCancellation) =>" \
    "$features/ExportDayPhotos/ExportDayPhotos.cs|        group.MapGet(\"/photos/export/{day}\", async ([AsParameters] ExportDayPhotosQuery query, IMediator mediator, CancellationToken cancellationToken) =>" \
    "$features/PreviewCaption/PreviewCaption.cs|public sealed record PreviewCaptionQuery(string? Text) : IQuery<$caption_dto?>;" \
    "$features/PreviewCaption/PreviewCaption.cs|        group.MapPost(\"/captions/preview\", async Task<Results<Ok<$caption_dto>, NotFound>> (PreviewCaptionQuery query, IMediator mediator, CancellationToken cancellationToken) =>" \
    "$features/GetPhoto/GetPhoto.cs|    public bool CanAdmin { get; init; }" \
    "$features/GetPhoto/GetPhoto.cs|            await mediator.Send(new GetPhotoQuery(id), cancellationToken) is { } dto ? TypedResults.Ok(dto with { CanAdmin = (await authorization.AuthorizeAsync(user, ProbeSessions.Admin)).Succeeded }) : TypedResults.NotFound());" \
    "$features/UploadPhoto/UploadPhoto.cs|public sealed record UploadPhotoCommand(byte[]? Content) : ICommand<bool>;" \
    "$features/UploadPhoto/UploadPhoto.cs|            .DisableAntiforgery();" \
    "$app_src/Features/$reader/GetDeskPhoto/GetDeskPhoto.cs|using $app_name.Domain.$module;"; do
    expected="${generated#*|}"
    if ! grep -Fxq -- "$expected" "${generated%%|*}"; then
      cat "${generated%%|*}" >&2
      echo "error: ${generated%%|*} does not hold the line of its shape: $expected" >&2
      exit 1
    fi
  done
  if grep -n "AggregateName\|OwnerOfAggregate\|ResultDtoName\|CanPropertyName\|CanPolicyArgument\|CommandBodyParameter\|SentCommand\|FileEndpointChain\|file-form-name\|query-file-name\|query-route\|command-route" \
    "$features"/*/*.cs "$tests"/*/*.cs "$app_src/Features/$reader"/*/*.cs "$app/tests/$app_name.IntegrationTests/Features/$reader"/*/*.cs; then
    echo "error: a slice of a file, a stream, --can or another module keeps a placeholder of the template." >&2
    exit 1
  fi
  echo "    GET /photo-files/{id} with its tag, GET /photos/export and /photos/export/{day} written as read, POST /captions/preview, CanAdmin, POST /uploads in multipart/form-data, $reader reads $module.$aggregate"

  echo "==> Checking that $app_name migrates $aggregate and fails the check on the TODO(hardslice): tests of $module and $reader only"
  (
    cd "$app"
    dotnet tool restore > /dev/null
    dotnet ef migrations add "Add$aggregate" --project "src/$app_name" --output-dir Shared/Persistence/Migrations > /dev/null
  )
  expect_check_fails_on_todo_tests_only "the slices of files, streams and --can of $module and $reader" \
    "$(printf '%s\n' "$prefix.GetPhotoFile.GetPhotoFileTests.Serves_the_file_of_a_stored_aggregate_under_its_tag" \
      "$prefix.GetPhotoFile.GetPhotoFileTests.Answers_304_to_a_request_that_holds_its_tag" \
      "$prefix.ExportPhotos.ExportPhotosTests.Writes_its_file_with_its_headers" \
      "$prefix.ExportPhotos.ExportPhotosTests.Reads_no_row_before_the_endpoint_writes_the_file" \
      "$prefix.ExportDayPhotos.ExportDayPhotosTests.Writes_its_file_with_its_headers" \
      "$prefix.ExportDayPhotos.ExportDayPhotosTests.Reads_no_row_before_the_endpoint_writes_the_file" \
      "$prefix.PreviewCaption.PreviewCaptionTests.Computes_its_dto_from_its_filters" \
      "$prefix.PreviewCaption.PreviewCaptionTests.Returns_404_when_it_computes_no_dto" \
      "$prefix.GetPhoto.GetPhotoTests.Reads_a_stored_aggregate_as_its_dto" \
      "$prefix.GetPhoto.GetPhotoTests.Tells_each_client_whether_it_satisfies_the_policy_of_CanAdmin" \
      "$prefix.ListPhotoPage.ListPhotoPageTests.Reads_the_selected_aggregates_page_by_page_with_their_total" \
      "$prefix.UploadPhoto.UploadPhotoTests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$reader.GetDeskPhoto.GetDeskPhotoTests.Reads_a_stored_aggregate_as_its_dto" | LC_ALL=C sort)"

  # The reference completion: the stored aggregate of each query, the markers of the handlers that read it as generated, a caption
  # computed from the text, null for an empty one, and a command that receives three bytes.
  echo "==> Checking that the reference completion of the slices of $module and $reader passes the check of $app_name"
  complete_query_tests "$aggregate" "$aggregate.Create()" "$tests/GetPhotoFile/GetPhotoFileTests.cs" "$tests/ExportPhotos/ExportPhotosTests.cs" \
    "$tests/ExportDayPhotos/ExportDayPhotosTests.cs" "$tests/GetPhoto/GetPhotoTests.cs" "$tests/ListPhotoPage/ListPhotoPageTests.cs" \
    "$app/tests/$app_name.IntegrationTests/Features/$reader/GetDeskPhoto/GetDeskPhotoTests.cs"
  sed -i '/^ *\/\/ TODO(hardslice): /d' "$features/GetPhotoFile/GetPhotoFile.cs" "$features/ExportPhotos/ExportPhotos.cs" \
    "$features/ExportDayPhotos/ExportDayPhotos.cs" "$features/GetPhoto/GetPhoto.cs" "$features/ListPhotoPage/ListPhotoPage.cs" \
    "$app_src/Features/$reader/GetDeskPhoto/GetDeskPhoto.cs"
  sed '/throw new NotImplementedException(/,/when there is nothing to compute\.");/c\
        Task.FromResult(query.Text == "value" ? new '"$caption_dto"'(5) : null);' "$features/PreviewCaption/PreviewCaption.cs" > "$work/slice.cs"
  mv "$work/slice.cs" "$features/PreviewCaption/PreviewCaption.cs"
  awk '
    /^        Assert\.Fail\("TODO\(hardslice\): / { print "        dto.Value.ShouldBe(5);"; next }
    /^        \/\/ TODO\(hardslice\): send parameters that match nothing/ { unknown = 1; next }
    unknown && /new PreviewCaptionQuery\("value"\)/ { sub(/\("value"\)/, "(\"unknown\")"); unknown = 0 }
    { print }' "$tests/PreviewCaption/PreviewCaptionTests.cs" > "$work/test.cs"
  mv "$work/test.cs" "$tests/PreviewCaption/PreviewCaptionTests.cs"
  complete_route_command "$module" UploadPhoto 'Task.FromResult(command.Content is { Length: 3 })' \
    '(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBeEmpty();'
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of the slices of $module and $reader leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  remove_module "$reader"
  remove_module "$module"
  rm "$app_src/Shared/Http/ProbeSessions.cs"
  rm -r "${migrations:?}"
  [[ ! -d "$work/shapes-migrations.backup" ]] || mv "$work/shapes-migrations.backup" "$migrations"
  mv "$work/app-factory-shapes.backup" "$app_factory"
  mv "$work/program-policy.backup" "$app_src/Program.cs"
}

# PB-104: a filter of --result filtered that --route names between braces is bound from the route. In module <module>, the queries
# of <aggregate> <date-name> (--route 'day-readings/{date}' --parameters Date:DateOnly), <constrained-name> (--route
# 'dated-readings/{Date:datetime}', the same filter under a route constraint, written with its capital), <string-name> (--route
# 'week-readings/{week}' --parameters Week:string) and, for PB-105, <two-name> (--route 'day-readings/{date}/rooms' --parameters
# Date:DateOnly,RoomId:Guid, one filter of the route and one of the query string). Before, a route parameter that names no filter
# is refused with exit 105. Their tests put a valid value of each filter in place of its route parameter, and test a value that the
# binding refuses (400), that the constraint refuses (404), or, for the string, that the validator refuses, marked TODO(hardslice):,
# and the 400 of a request without the filter of the query string. The check fails on their TODO(hardslice): tests only, then passes
# after their reference completion, in which <create> creates the aggregate to store and the validator of the string gets the rule
# of a week. The module file is restored and the slices removed at the end.
probe_route_filters() {
  local module="$1"
  local date_name="$2"
  local constrained_name="$3"
  local string_name="$4"
  local two_name="$5"
  local aggregate="$6"
  local create="$7"
  local project="src/$app_name/$app_name.csproj"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local tests="$app/tests/$app_name.IntegrationTests/Features/$module"
  local unit_tests="$app/tests/$app_name.Tests/Features/$module"
  local refusal
  local generated
  local expected
  local slice
  local -a fields

  cp "$module_file" "$work/module-route-filters.backup"

  echo "==> Checking that dotnet new hardslice-query refuses a route parameter that names no filter of --result filtered in $app_name"
  for refusal in "a route parameter that names no filter|--route '/day-readings/{day}' holds the route parameter 'day', which names no filter of the query: --result filtered binds from the route each filter of --parameters 'Date:DateOnly' that a route parameter names|--route|day-readings/{day}" \
    "a route parameter beside the filter|--route '/{roomId:guid}/day-readings/{date}' holds the route parameter 'roomId', which names no filter of the query|--route|{roomId:guid}/day-readings/{date}" \
    "a route parameter that starts with the name of the filter|--route '/day-readings/{dateFrom:datetime}' holds the route parameter 'dateFrom', which names no filter of the query|--route|day-readings/{dateFrom:datetime}"; do
    IFS='|' read -r -a fields <<< "$refusal"
    expect_item_refused hardslice-query "${fields[0]}" "${fields[1]}" --project "$project" --module "$module" --name "$date_name" --aggregate "$aggregate" \
      --result filtered --parameters Date:DateOnly "${fields[@]:2}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-query refused ${fields[0]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  echo "==> Generating $module/$date_name, $module/$constrained_name, $module/$string_name and $module/$two_name, filtered by a parameter of their route, in $app_name"
  generate_query "$module" "$date_name" --aggregate "$aggregate" --route 'day-readings/{date}' --result filtered --parameters Date:DateOnly
  register_slice hardslice-query "$query_output"
  generate_query "$module" "$constrained_name" --aggregate "$aggregate" --route 'dated-readings/{Date:datetime}' --result filtered --parameters Date:DateOnly
  register_slice hardslice-query "$query_output"
  generate_query "$module" "$string_name" --aggregate "$aggregate" --route 'week-readings/{week}' --result filtered --parameters Week:string
  register_slice hardslice-query "$query_output"
  generate_query "$module" "$two_name" --aggregate "$aggregate" --route 'day-readings/{date}/rooms' --result filtered --parameters Date:DateOnly,RoomId:Guid
  register_slice hardslice-query "$query_output"
  for generated in "src/$app_name/Features/$module/$date_name/$date_name.cs|    // [AsParameters] binds Date from the parameter {date} of the route," \
    "src/$app_name/Features/$module/$date_name/$date_name.cs|        group.MapGet(\"/day-readings/{date}\", async ([AsParameters] ${date_name}Query query, IMediator mediator, CancellationToken cancellationToken) =>" \
    "src/$app_name/Features/$module/$date_name/$date_name.cs|// Date, from the route parameter {date}: its binding answers 400 to a value that it cannot read as DateOnly, before the validator." \
    "tests/$app_name.IntegrationTests/Features/$module/$date_name/${date_name}Tests.cs|    private const string Route = ${module}Module.Route + \"/day-readings/{date}\";" \
    "tests/$app_name.IntegrationTests/Features/$module/$date_name/${date_name}Tests.cs|    private static string RouteWith(string? filter = null, string? value = null) =>" \
    "tests/$app_name.IntegrationTests/Features/$module/$date_name/${date_name}Tests.cs|            .Replace(\"{date}\", filter == \"date\" ? value : \"2026-11-04\", StringComparison.Ordinal);" \
    "tests/$app_name.IntegrationTests/Features/$module/$date_name/${date_name}Tests.cs|        var response = await app.CreateClient().GetAsync(RouteWith(), TestContext.Current.CancellationToken);" \
    "tests/$app_name.IntegrationTests/Features/$module/$date_name/${date_name}Tests.cs|    [InlineData(\"date\", \"not-a-date\")]" \
    "tests/$app_name.IntegrationTests/Features/$module/$date_name/${date_name}Tests.cs|    public async Task Rejects_a_filter_that_its_binding_cannot_read_before_its_handler(string filter, string value)" \
    "tests/$app_name.IntegrationTests/Features/$module/$date_name/${date_name}Tests.cs|        var response = await app.CreateClient().GetAsync(RouteWith(filter, value), TestContext.Current.CancellationToken);" \
    "src/$app_name/Features/$module/$constrained_name/$constrained_name.cs|    // [AsParameters] binds Date from the parameter {Date:datetime} of the route," \
    "src/$app_name/Features/$module/$constrained_name/$constrained_name.cs|// Date, from the route parameter {Date:datetime}: its constraint lets no value that it refuses reach the endpoint (404)." \
    "tests/$app_name.IntegrationTests/Features/$module/$constrained_name/${constrained_name}Tests.cs|            .Replace(\"{Date:datetime}\", filter == \"date\" ? value : \"2026-11-04\", StringComparison.Ordinal);" \
    "tests/$app_name.IntegrationTests/Features/$module/$constrained_name/${constrained_name}Tests.cs|    public async Task Does_not_match_a_filter_that_its_route_constraint_refuses(string filter, string value)" \
    "src/$app_name/Features/$module/$string_name/$string_name.cs|        RuleFor(query => query.Week).NotEmpty();" \
    "src/$app_name/Features/$module/$string_name/$string_name.cs|// Week, from the route parameter {week}: its binding takes any text, so the validator holds the rules of its format." \
    "tests/$app_name.IntegrationTests/Features/$module/$string_name/${string_name}Tests.cs|            .Replace(\"{week}\", filter == \"week\" ? value : \"value\", StringComparison.Ordinal);" \
    "tests/$app_name.IntegrationTests/Features/$module/$string_name/${string_name}Tests.cs|    [InlineData(\"week\", \"refused-value\")]" \
    "tests/$app_name.IntegrationTests/Features/$module/$string_name/${string_name}Tests.cs|    public async Task Rejects_a_filter_that_its_validator_refuses_with_a_validation_problem_before_its_handler(string filter, string value)" \
    "tests/$app_name.IntegrationTests/Features/$module/$string_name/${string_name}Tests.cs|        Assert.Fail(\"TODO(hardslice): give ${string_name}Validator the rule of the format of each text filter of the route, such as Matches(...), then replace \\\"refused-value\\\" in each case above with a value of its filter that the route matches and that the rule refuses, give the filter a value that the rule accepts in RouteWith, and remove this line.\");" \
    "tests/$app_name.IntegrationTests/Features/$module/$string_name/${string_name}Tests.cs|        problem.Errors.Keys.ShouldBe([filter]);" \
    "src/$app_name/Features/$module/$two_name/$two_name.cs|// Date, from the route parameter {date}: its binding answers 400 to a value that it cannot read as DateOnly, before the validator." \
    "src/$app_name/Features/$module/$two_name/$two_name.cs|// RoomId, from the query string: nullable, so that the validator answers 400 to a request without it." \
    "src/$app_name/Features/$module/$two_name/$two_name.cs|public sealed record ${two_name}Query(DateOnly? Date, Guid? RoomId) : IQuery<IReadOnlyList<$(query_dto "$two_name")>>;" \
    "src/$app_name/Features/$module/$two_name/$two_name.cs|        RuleFor(query => query.Date).NotNull();" \
    "src/$app_name/Features/$module/$two_name/$two_name.cs|        RuleFor(query => query.RoomId).NotNull();" \
    "src/$app_name/Features/$module/$two_name/$two_name.cs|    // and each other parameter of the query from the query string, such as ?roomId=0f8fad5b-d9cb-469f-a165-70867728950e." \
    "tests/$app_name.IntegrationTests/Features/$module/$two_name/${two_name}Tests.cs|    private const string QueryString = \"?roomId=0f8fad5b-d9cb-469f-a165-70867728950e\";" \
    "tests/$app_name.IntegrationTests/Features/$module/$two_name/${two_name}Tests.cs|        var response = await app.CreateClient().GetAsync(RouteWith() + QueryString, TestContext.Current.CancellationToken);" \
    "tests/$app_name.IntegrationTests/Features/$module/$two_name/${two_name}Tests.cs|    public async Task Rejects_a_request_without_its_filters_with_a_validation_problem_before_its_handler()" \
    "tests/$app_name.IntegrationTests/Features/$module/$two_name/${two_name}Tests.cs|        problem.Errors.Keys.ShouldBe([\"roomId\"]);" \
    "tests/$app_name.IntegrationTests/Features/$module/$two_name/${two_name}Tests.cs|        var response = await app.CreateClient().GetAsync(RouteWith(filter, value) + QueryString, TestContext.Current.CancellationToken);"; do
    expected="${generated#*|}"
    if ! grep -Fxq -- "$expected" "$app/${generated%%|*}"; then
      cat "$app/${generated%%|*}" >&2
      echo "error: ${generated%%|*} does not hold the line, for its filters bound from the route: $expected" >&2
      exit 1
    fi
  done
  for slice in "$date_name" "$constrained_name" "$string_name"; do
    if grep -n 'Rejects_a_request_without_its_filters\|?date=\|?week=\|QueryString\|replace each route parameter between braces\|from the query string, such as' \
      "$app_src/Features/$module/$slice/$slice.cs" "$tests/$slice/${slice}Tests.cs"; then
      echo "error: the slice $module/$slice, filtered by a parameter of its route, keeps a test or a comment of a filter of the query string." >&2
      exit 1
    fi
  done
  for slice in "$date_name" "$constrained_name" "$string_name" "$two_name"; do
    if grep -n 'replace each route parameter between braces\|route-filter-bindings\|query-string-example\|RouteFilterReplacements\|FilterComments\|FirstFilterName\|Parameter[A-Z][A-Za-z]*\|parameter-keys' \
      "$app_src/Features/$module/$slice/$slice.cs" "$tests/$slice/${slice}Tests.cs"; then
      echo "error: the slice $module/$slice, filtered by a parameter of its route, keeps a placeholder of the template." >&2
      exit 1
    fi
  done
  echo "    RouteWith(filter, value), 400 of not-a-date, 404 of {Date:datetime}, TODO(hardslice): of the rule of Week, ?roomId= beside {date}"

  # The tests of the value that the binding refuses, of the one of the constraint and of a request without the filter of the query
  # string pass at once: only the tests marked TODO(hardslice): fail, the list of each slice and the test of the value that the
  # validator of the string refuses.
  echo "==> Checking that $app_name builds the slices filtered by their route without HardSlice diagnostic and fails the check on their TODO(hardslice): tests only"
  expect_check_fails_on_todo_tests_only "the slices $module/$date_name, $module/$constrained_name, $module/$string_name and $module/$two_name" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$date_name.${date_name}Tests.Lists_the_stored_aggregates_that_its_filters_select" \
      "$app_name.IntegrationTests.Features.$module.$two_name.${two_name}Tests.Lists_the_stored_aggregates_that_its_filters_select" \
      "$app_name.IntegrationTests.Features.$module.$constrained_name.${constrained_name}Tests.Lists_the_stored_aggregates_that_its_filters_select" \
      "$app_name.IntegrationTests.Features.$module.$string_name.${string_name}Tests.Lists_the_stored_aggregates_that_its_filters_select" \
      "$app_name.IntegrationTests.Features.$module.$string_name.${string_name}Tests.Rejects_a_filter_that_its_validator_refuses_with_a_validation_problem_before_its_handler" | LC_ALL=C sort)"

  # The reference completion: the handlers keep every aggregate, and the validator of the string refuses what is not a week, such as
  # refused-value, so the tests of the string send 2026-W45.
  echo "==> Checking that the reference completion of the slices filtered by their route passes the check of $app_name"
  complete_query_tests "$aggregate" "$create" "$tests/$date_name/${date_name}Tests.cs" "$tests/$constrained_name/${constrained_name}Tests.cs" \
    "$tests/$string_name/${string_name}Tests.cs" "$tests/$two_name/${two_name}Tests.cs"
  for slice in "$date_name" "$constrained_name" "$string_name" "$two_name"; do
    sed '/^            \/\/ TODO(hardslice): keep the /d' "$app_src/Features/$module/$slice/$slice.cs" > "$work/slice.cs"
    mv "$work/slice.cs" "$app_src/Features/$module/$slice/$slice.cs"
  done
  sed 's/^        RuleFor(query => query.Week).NotEmpty();$/        RuleFor(query => query.Week).NotEmpty().Matches("^[0-9]{4}-W[0-9]{2}$");/' \
    "$app_src/Features/$module/$string_name/$string_name.cs" > "$work/slice.cs"
  mv "$work/slice.cs" "$app_src/Features/$module/$string_name/$string_name.cs"
  sed 's/filter == "week" ? value : "value"/filter == "week" ? value : "2026-W45"/' "$tests/$string_name/${string_name}Tests.cs" > "$work/test.cs"
  mv "$work/test.cs" "$tests/$string_name/${string_name}Tests.cs"
  sed 's/Query("value")/Query("2026-W45")/' "$unit_tests/$string_name/${string_name}ValidatorTests.cs" > "$work/test.cs"
  mv "$work/test.cs" "$unit_tests/$string_name/${string_name}ValidatorTests.cs"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of the slices filtered by their route leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  for slice in "$date_name" "$constrained_name" "$string_name" "$two_name"; do
    rm -r "${app_src:?}/Features/$module/${slice:?}" "${tests:?}/${slice:?}" "${unit_tests:?}/${slice:?}"
  done
  mv "$work/module-route-filters.backup" "$module_file"
}

# The name <name> of a slice in kebab-case, the route that its template gives it by default.
kebab_case() {
  sed 's/\([a-z0-9]\)\([A-Z]\)/\1-\2/g' <<< "$1" | tr '[:upper:]' '[:lower:]'
}

# PB-106: a DTO, or 404. In module <module>, the command <command-name> is generated with --parameters ServiceDate:DateOnly
# --response <command-name>Dto --not-found: its command returns a nullable DTO, its endpoint answers null with 404, and its test of the
# 404 runs on a database of its own. The command <command-name>ById, with --method DELETE, reads its Id from its route and answers
# the same way. The query <query-name> of <aggregate> is generated with --result summary --parameters From:DateOnly,To:DateOnly: one
# nullable DTO that its handler computes with GroupBy on the aggregates that its filters select, its validator and its tests, the 400
# of a request without filters and the 404 of filters that select nothing, on a database of its own. Before, --not-found is refused
# with exit 105 without a DTO, without endpoint and without parameters, and --result summary without --parameters. The check fails on
# their TODO(hardslice): tests and the 404 of the commands, whose handlers throw, then passes after the reference completion, in
# which <create> creates the aggregate to store: the handler of the command answers a DTO when an aggregate exists and null
# otherwise, and the summary counts the stored aggregate. The module is left as it was and the slices removed.
probe_not_found_results() {
  local module="$1"
  local command_name="$2"
  local query_name="$3"
  local aggregate="$4"
  local create="$5"
  local project="src/$app_name/$app_name.csproj"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local command_dto="${command_name}Dto"
  local by_id_name="${command_name}ById"
  local query_dto_name
  local command_slice="$app_src/Features/$module/$command_name/$command_name.cs"
  local command_test="$app/tests/$app_name.IntegrationTests/Features/$module/$command_name/${command_name}Tests.cs"
  local query_slice="$app_src/Features/$module/$query_name/$query_name.cs"
  local query_test="$app/tests/$app_name.IntegrationTests/Features/$module/$query_name/${query_name}Tests.cs"
  local query_unit_test="$app/tests/$app_name.Tests/Features/$module/$query_name/${query_name}ValidatorTests.cs"
  local refusal
  local generated
  local slice
  local -a fields

  query_dto_name="$(query_dto "$query_name")"
  cp "$module_file" "$work/module-not-found.backup"

  echo "==> Checking that dotnet new hardslice-command refuses --not-found without a DTO, without endpoint or without parameters, and hardslice-query --result summary without --parameters, in $app_name"
  for refusal in "--not-found with the identifier|--not-found answers 404 to a null DTO, which needs the PascalCase name of that DTO in --response|--not-found" \
    "--not-found with --response none|--not-found answers 404 to a null DTO, which needs the PascalCase name of that DTO in --response|--response|none|--not-found" \
    "--not-found of a system command|--not-found answers 404 from the endpoint of the command, which a system command of --endpoint none, --every or --daily-at does not have|--response|$command_dto|--not-found|--endpoint|none" \
    "--not-found of a recurring command|--not-found answers 404 from the endpoint of the command, which a system command of --endpoint none, --every or --daily-at does not have|--response|$command_dto|--not-found|--every|00:00:30" \
    "--not-found without parameters|--not-found answers 404 to an aggregate that does not exist, which a command with --parameters none has no field to name|--response|$command_dto|--not-found|--parameters|none"; do
    IFS='|' read -r -a fields <<< "$refusal"
    expect_item_refused hardslice-command "${fields[0]}" "${fields[1]}" --project "$project" --module "$module" --name "$command_name" "${fields[@]:2}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-command refused ${fields[0]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done
  expect_item_refused hardslice-query "a summary without --parameters" "--result summary needs --parameters <Name>:<Type>[,<Name>:<Type>...]" \
    --project "$project" --module "$module" --name "$query_name" --aggregate "$aggregate" --result summary
  if [[ "$item_refused_status" != 105 ]]; then
    echo "error: dotnet new hardslice-query refused --result summary without --parameters with exit $item_refused_status instead of 105." >&2
    exit 1
  fi

  echo "==> Generating the commands $module/$command_name and $module/$by_id_name with --response <Dto> --not-found, and the query $module/$query_name with --result summary, in $app_name"
  generate_command "$module" "$command_name" --parameters ServiceDate:DateOnly --response "$command_dto" --not-found
  if ! grep -Fxq "            .AddScoped<IRequestHandler<${command_name}Command, ${command_dto}?>, ${command_name}Handler>()" <<< "$command_output"; then
    printf '%s\n' "$command_output" >&2
    echo "error: dotnet new hardslice-command --not-found did not print the registration of a handler that returns ${command_dto}?." >&2
    exit 1
  fi
  register_slice hardslice-command "$command_output"
  generate_query "$module" "$query_name" --aggregate "$aggregate" --route figures --result summary --parameters From:DateOnly,To:DateOnly
  for generated in "            .AddScoped<IRequestHandler<${query_name}Query, ${query_dto_name}?>, ${query_name}Handler>()" \
    "            .AddScoped<IValidator<${query_name}Query>, ${query_name}Validator>()"; do
    if ! grep -Fxq -- "$generated" <<< "${query_output//Manual instructions: /}"; then
      printf '%s\n' "$query_output" >&2
      echo "error: dotnet new hardslice-query --result summary did not print the line '$generated'." >&2
      exit 1
    fi
  done
  register_slice hardslice-query "$query_output"
  cp "$module_file" "$work/module-not-found-query.backup"
  generate_command "$module" "$by_id_name" --method DELETE --response "${by_id_name}Dto" --not-found
  register_slice hardslice-command "$command_output"
  for generated in "$command_slice|public sealed record ${command_name}Command(DateOnly? ServiceDate) : ICommand<${command_dto}?>;" \
    "$command_slice|public sealed record ${command_dto}(Guid Id);" \
    "$command_slice|internal sealed class ${command_name}Handler : IRequestHandler<${command_name}Command, ${command_dto}?>" \
    "$command_slice|        group.MapPost(\"/$(kebab_case "$command_name")\", async Task<Results<Ok<${command_dto}>, NotFound>> (${command_name}Command command, IMediator mediator, CancellationToken cancellationToken) =>" \
    "$command_slice|                await mediator.Send(command, cancellationToken) is { } response ? TypedResults.Ok(response) : TypedResults.NotFound())" \
    "$command_slice|            .ProducesValidationProblem();" \
    "$command_test|    public async Task Returns_404_when_its_aggregate_does_not_exist()" \
    "$command_test|        await using var isolated = await database.CreateIsolatedAsync();" \
    "$command_test|        var command = new ${command_name}Command(new DateOnly(2026, 11, 4));" \
    "$command_test|            HttpStatusCode.NotFound," \
    "$app_src/Features/$module/$by_id_name/$by_id_name.cs|public sealed record ${by_id_name}Command(Guid Id) : ICommand<${by_id_name}Dto?>;" \
    "$app_src/Features/$module/$by_id_name/$by_id_name.cs|        group.MapDelete(\"/$(kebab_case "$by_id_name")/{id:guid}\", async Task<Results<Ok<${by_id_name}Dto>, NotFound>> (Guid id, IMediator mediator, CancellationToken cancellationToken) =>" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/$by_id_name/${by_id_name}Tests.cs|        var response = await app.CreateClient().DeleteAsync(\$\"{Route}/{command.Id}\", TestContext.Current.CancellationToken);" \
    "$query_slice|public sealed record ${query_name}Query(DateOnly? From, DateOnly? To) : IQuery<${query_dto_name}?>;" \
    "$query_slice|public sealed record ${query_dto_name}(int Count);" \
    "$query_slice|internal sealed class ${query_name}Handler(AppDbContext db) : IRequestHandler<${query_name}Query, ${query_dto_name}?>" \
    "$query_slice|            .AsNoTracking()" \
    "$query_slice|            .GroupBy(aggregate => 1)" \
    "$query_slice|            .Select(group => new ${query_dto_name}(group.Count()))" \
    "$query_slice|        group.MapGet(\"/figures\", async Task<Results<Ok<${query_dto_name}>, NotFound>> ([AsParameters] ${query_name}Query query, IMediator mediator, CancellationToken cancellationToken) =>" \
    "$query_slice|            .ProducesValidationProblem();" \
    "$query_test|    private const string QueryString = \"?from=2026-11-04&to=2026-11-04\";" \
    "$query_test|    public async Task Computes_its_dto_on_the_stored_aggregates_that_its_filters_select()" \
    "$query_test|    public async Task Returns_404_when_its_filters_select_no_aggregate()" \
    "$query_test|        await using var app = new AppFactory(isolated);" \
    "$query_test|        problem.Errors.Keys.ShouldBe([\"from\", \"to\"]);" \
    "$query_unit_test|        result.ShouldHaveValidationErrorFor(query => query.To);"; do
    if ! grep -Fxq -- "${generated#*|}" "${generated%%|*}"; then
      cat "${generated%%|*}" >&2
      echo "error: ${generated%%|*} does not hold the line of a DTO, or 404: ${generated#*|}" >&2
      exit 1
    fi
  done
  for slice in "$command_name" "$by_id_name" "$query_name"; do
    if grep -rn 'MyApp\|ModuleName\|CommandName\|QueryName\|AggregateName\|ResponseTypeName\|ResultDtoName\|command-route\|query-route\|FirstFilterName\|FilterComments\|Parameter[A-Z][A-Za-z]*\|parameter-keys' \
      "$app_src/Features/$module/$slice" "$app/tests/$app_name.IntegrationTests/Features/$module/$slice"; then
      echo "error: the slice $module/$slice keeps a placeholder of the template." >&2
      exit 1
    fi
  done
  echo "    ICommand<${command_dto}?> and IQuery<${query_dto_name}?>, Results<Ok<T>, NotFound>, the 404 on a database of its own"

  echo "==> Checking that $app_name builds the slices of a DTO, or 404, without HardSlice diagnostic and fails the check on their TODO(hardslice): tests and their unwritten handlers only"
  expect_check_fails_on_todo_tests_only "the slices $module/$command_name, $module/$by_id_name and $module/$query_name" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$command_name.${command_name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$module.$command_name.${command_name}Tests.Returns_404_when_its_aggregate_does_not_exist" \
      "$app_name.IntegrationTests.Features.$module.$by_id_name.${by_id_name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$module.$by_id_name.${by_id_name}Tests.Returns_404_when_its_aggregate_does_not_exist" \
      "$app_name.IntegrationTests.Features.$module.$query_name.${query_name}Tests.Computes_its_dto_on_the_stored_aggregates_that_its_filters_select" | LC_ALL=C sort)"
  rm -r "${app_src:?}/Features/$module/${by_id_name:?}" "$app/tests/$app_name.Tests/Features/$module/${by_id_name:?}" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/${by_id_name:?}"
  cp "$work/module-not-found-query.backup" "$module_file"

  # The reference completion: the handler of the command answers a DTO when an aggregate exists, and null on the database of its 404,
  # which holds none; the test of the valid command stores one first. The summary keeps every aggregate and counts the one stored.
  echo "==> Checking that the reference completion of $module/$command_name and $module/$query_name passes the check of $app_name"
  if ! { printf 'using Microsoft.EntityFrameworkCore;\nusing %s.Domain.%s;\nusing %s.Shared.Persistence;\n' "$app_name" "$module" "$app_name"
    sed -e "s/^internal sealed class ${command_name}Handler : /internal sealed class ${command_name}Handler(AppDbContext db) : /" \
      -e "s/^    public Task<${command_dto}?> Handle(/    public async Task<${command_dto}?> Handle(/" \
      -e '/throw new NotImplementedException(/,/Never call SaveChangesAsync\.");/c\
        await db.Set<'"$aggregate"'>().AnyAsync(cancellationToken) ? new '"$command_dto"'(Guid.NewGuid()) : null;' \
      "$command_slice"; } > "$work/slice.cs"; then
    echo "error: the reference completion of $module/$command_name could not rewrite its handler." >&2
    exit 1
  fi
  mv "$work/slice.cs" "$command_slice"
  if ! { printf 'using %s.Domain.%s;\n' "$app_name" "$module"
    CREATE="$create" AGGREGATE="$aggregate" DTO="$command_dto" awk '
      /^    public async Task Handles_a_valid_command\(\)$/ { print; getline; print
        print "        await using (var db = database.CreateDbContext())"
        print "        {"
        print "            db.Set<" ENVIRON["AGGREGATE"] ">().Add(" ENVIRON["CREATE"] ");"
        print "            await db.SaveChangesAsync(TestContext.Current.CancellationToken);"
        print "        }"
        stored = 1
        next
      }
      /^        Assert\.Fail\("TODO\(hardslice\): / {
        print "        (await response.Content.ReadFromJsonAsync<" ENVIRON["DTO"] ">(TestContext.Current.CancellationToken)).ShouldNotBeNull().Id.ShouldNotBe(Guid.Empty);"
        next
      }
      { print }
      END { if (!stored) exit 1 }' "$command_test"; } > "$work/test.cs"; then
    echo "error: the integration test of $module/$command_name has no Handles_a_valid_command to store an aggregate in." >&2
    exit 1
  fi
  mv "$work/test.cs" "$command_test"
  sed 's/^        Assert\.Fail("TODO(hardslice): store the .*/        dto.Count.ShouldBe(1);/' "$query_test" > "$work/test.cs"
  mv "$work/test.cs" "$query_test"
  complete_query_tests "$aggregate" "$create" "$query_test"
  sed '/^            \/\/ TODO(hardslice): keep the /d' "$query_slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$query_slice"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of $module/$command_name and $module/$query_name leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  for slice in "$command_name" "$query_name"; do
    rm -r "${app_src:?}/Features/$module/${slice:?}" "$app/tests/$app_name.Tests/Features/$module/${slice:?}" \
      "$app/tests/$app_name.IntegrationTests/Features/$module/${slice:?}"
  done
  mv "$work/module-not-found.backup" "$module_file"
  rm "$work/module-not-found-query.backup"
}

# PB-116: a DTO computed from the services of the module, without stored aggregate. In module <module>, which holds the aggregate
# <aggregate>, the query <name> is generated with --result computed --parameters Year:int --dto <name>Result: a query of one
# DTO that is never null, its validator and its tests, the 400 of a request without filter, and an endpoint that answers Ok only. The
# query <parameterless-name> is generated with --result computed alone: an empty record, without validator. PB-122: the query
# <list-name> is generated with --result computed-many --parameters Year:int --dto <list-name>Element, the list of the DTOs computed
# the same way, and <parameterless-list-name> with --result computed-many alone: each returns IReadOnlyList<Dto>, its endpoint answers
# Ok only and its test reads the list. Before, --result computed and computed-many are refused with --aggregate, another result
# without --aggregate, an invalid --dto, and an empty --route by both slice templates, with exit 105. The check fails on their
# TODO(hardslice): tests, whose handlers throw, then passes after the reference completion, in which each handler computes its DTO or
# its list from TimeProvider, a service of the host. The module is left as it was.
probe_computed_query() {
  local module="$1"
  local name="$2"
  local parameterless_name="$3"
  local list_name="$4"
  local parameterless_list_name="$5"
  local aggregate="$6"
  local project="src/$app_name/$app_name.csproj"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local dto="${name}Result"
  local list_dto="${list_name}Element"
  local parameterless_dto
  local parameterless_list_dto
  local slice="$app_src/Features/$module/$name/$name.cs"
  local test="$app/tests/$app_name.IntegrationTests/Features/$module/$name/${name}Tests.cs"
  local parameterless_slice="$app_src/Features/$module/$parameterless_name/$parameterless_name.cs"
  local parameterless_test="$app/tests/$app_name.IntegrationTests/Features/$module/$parameterless_name/${parameterless_name}Tests.cs"
  local list_slice="$app_src/Features/$module/$list_name/$list_name.cs"
  local list_test="$app/tests/$app_name.IntegrationTests/Features/$module/$list_name/${list_name}Tests.cs"
  local parameterless_list_slice="$app_src/Features/$module/$parameterless_list_name/$parameterless_list_name.cs"
  local parameterless_list_test="$app/tests/$app_name.IntegrationTests/Features/$module/$parameterless_list_name/${parameterless_list_name}Tests.cs"
  local refusal
  local generated
  local -a fields

  parameterless_dto="$(query_dto "$parameterless_name")"
  parameterless_list_dto="$(query_dto "$parameterless_list_name")"
  cp "$module_file" "$work/module-computed.backup"

  echo "==> Checking that dotnet new hardslice-query refuses --result computed and computed-many with --aggregate, another result without it and an invalid --dto, and both slice templates an empty --route, in $app_name"
  for refusal in "hardslice-query|--aggregate with --result computed|--result computed reads no stored aggregate: its handler computes the DTO|--result|computed|--aggregate|$aggregate" \
    "hardslice-query|--aggregate with --result computed-many|--result computed-many reads no stored aggregate: its handler computes the list of the DTOs|--result|computed-many|--aggregate|$aggregate" \
    "hardslice-query|--aggregate with a filtered --result computed-many|--result computed-many reads no stored aggregate|--result|computed-many|--parameters|Year:int|--aggregate|$aggregate" \
    "hardslice-query|a single result without --aggregate|--aggregate is required: the aggregate root that the query reads|--route|probes" \
    "hardslice-query|a --dto that is not PascalCase|--dto 'probe-result' is not PascalCase|--result|computed|--dto|probe-result" \
    "hardslice-query|an empty --route|--route is empty: pass / for the group of the module itself|--result|computed|--route|" \
    "hardslice-command|an empty --route|--route is empty: pass / for the group of the module itself|--route|"; do
    IFS='|' read -r -a fields <<< "$refusal"
    # read drops an empty last field: an empty --route is given back its value.
    if [[ "${fields[-1]}" == "--route" ]]; then
      fields+=("")
    fi
    expect_item_refused "${fields[0]}" "${fields[1]}" "${fields[2]}" --project "$project" --module "$module" --name "$name" "${fields[@]:3}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new ${fields[0]} refused ${fields[1]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  echo "==> Generating the computed queries $module/$name, with a filter and --dto $dto, and $module/$parameterless_name, without filter, in $app_name"
  generate_query "$module" "$name" --route computed-figures --result computed --parameters Year:int --dto "$dto"
  for generated in "            .AddScoped<IRequestHandler<${name}Query, ${dto}>, ${name}Handler>()" \
    "            .AddScoped<IValidator<${name}Query>, ${name}Validator>()"; do
    if ! grep -Fxq -- "$generated" <<< "${query_output//Manual instructions: /}"; then
      printf '%s\n' "$query_output" >&2
      echo "error: dotnet new hardslice-query --result computed did not print the line '$generated'." >&2
      exit 1
    fi
  done
  register_slice hardslice-query "$query_output"
  generate_query "$module" "$parameterless_name" --route computed-archetypes --result computed
  if ! grep -Fxq "            .AddScoped<IRequestHandler<${parameterless_name}Query, ${parameterless_dto}>, ${parameterless_name}Handler>()" <<< "${query_output//Manual instructions: /}" ||
    grep -Fq "IValidator<" <<< "$query_output"; then
    printf '%s\n' "$query_output" >&2
    echo "error: dotnet new hardslice-query --result computed without --parameters did not print the registration of its handler alone." >&2
    exit 1
  fi
  register_slice hardslice-query "$query_output"

  echo "==> Generating the computed lists $module/$list_name, with a filter and --dto $list_dto, and $module/$parameterless_list_name, without filter, in $app_name"
  generate_query "$module" "$list_name" --route computed-sources --result computed-many --parameters Year:int --dto "$list_dto"
  for generated in "            .AddScoped<IRequestHandler<${list_name}Query, IReadOnlyList<${list_dto}>>, ${list_name}Handler>()" \
    "            .AddScoped<IValidator<${list_name}Query>, ${list_name}Validator>()"; do
    if ! grep -Fxq -- "$generated" <<< "${query_output//Manual instructions: /}"; then
      printf '%s\n' "$query_output" >&2
      echo "error: dotnet new hardslice-query --result computed-many did not print the line '$generated'." >&2
      exit 1
    fi
  done
  register_slice hardslice-query "$query_output"
  generate_query "$module" "$parameterless_list_name" --route computed-rates --result computed-many
  if ! grep -Fxq "            .AddScoped<IRequestHandler<${parameterless_list_name}Query, IReadOnlyList<${parameterless_list_dto}>>, ${parameterless_list_name}Handler>()" <<< "${query_output//Manual instructions: /}" ||
    grep -Fq "IValidator<" <<< "$query_output" || [[ "$(grep -c "AddScoped<IRequestHandler<" <<< "$query_output")" != 1 ]]; then
    printf '%s\n' "$query_output" >&2
    echo "error: dotnet new hardslice-query --result computed-many without --parameters did not print the registration of its handler alone." >&2
    exit 1
  fi
  register_slice hardslice-query "$query_output"
  for generated in "$slice|public sealed record ${name}Query(int? Year) : IQuery<${dto}>;" \
    "$slice|public sealed record ${dto}(decimal Value);" \
    "$slice|internal sealed class ${name}Handler : IRequestHandler<${name}Query, ${dto}>" \
    "$slice|        group.MapGet(\"/computed-figures\", async ([AsParameters] ${name}Query query, IMediator mediator, CancellationToken cancellationToken) =>" \
    "$slice|                TypedResults.Ok(await mediator.Send(query, cancellationToken)))" \
    "$slice|            .ProducesValidationProblem();" \
    "$test|    public async Task Computes_its_dto_from_its_filters()" \
    "$test|        problem.Errors.Keys.ShouldBe([\"year\"]);" \
    "$parameterless_slice|public sealed record ${parameterless_name}Query : IQuery<${parameterless_dto}>;" \
    "$parameterless_slice|        group.MapGet(\"/computed-archetypes\", async (IMediator mediator, CancellationToken cancellationToken) =>" \
    "$parameterless_test|    public async Task Computes_its_dto()" \
    "$list_slice|public sealed record ${list_name}Query(int? Year) : IQuery<IReadOnlyList<${list_dto}>>;" \
    "$list_slice|public sealed record ${list_dto}(decimal Value);" \
    "$list_slice|internal sealed class ${list_name}Handler : IRequestHandler<${list_name}Query, IReadOnlyList<${list_dto}>>" \
    "$list_slice|        group.MapGet(\"/computed-sources\", async ([AsParameters] ${list_name}Query query, IMediator mediator, CancellationToken cancellationToken) =>" \
    "$list_slice|                TypedResults.Ok(await mediator.Send(query, cancellationToken)))" \
    "$list_slice|            .ProducesValidationProblem();" \
    "$list_test|    public async Task Computes_its_dtos_from_its_filters()" \
    "$list_test|        var dtos = await response.Content.ReadFromJsonAsync<${list_dto}[]>(TestContext.Current.CancellationToken);" \
    "$list_test|        problem.Errors.Keys.ShouldBe([\"year\"]);" \
    "$parameterless_list_slice|public sealed record ${parameterless_list_name}Query : IQuery<IReadOnlyList<${parameterless_list_dto}>>;" \
    "$parameterless_list_slice|public sealed record ${parameterless_list_dto}(decimal Value);" \
    "$parameterless_list_slice|        group.MapGet(\"/computed-rates\", async (IMediator mediator, CancellationToken cancellationToken) =>" \
    "$parameterless_list_test|    public async Task Computes_its_dtos()" \
    "$parameterless_list_test|        var dtos = await response.Content.ReadFromJsonAsync<${parameterless_list_dto}[]>(TestContext.Current.CancellationToken);"; do
    if ! grep -Fxq -- "${generated#*|}" "${generated%%|*}"; then
      cat "${generated%%|*}" >&2
      echo "error: ${generated%%|*} does not hold the line of a computed query: ${generated#*|}" >&2
      exit 1
    fi
  done
  # PB-131: a query without filters has no validator, so its endpoint declares no 400.
  if grep -n "ProducesValidationProblem" "$parameterless_slice" "$parameterless_list_slice"; then
    echo "error: a computed query of $app_name without filters declares the 400 of a validator that it does not have." >&2
    exit 1
  fi
  # The aggregate as a whole word: the module and the names of the slices hold it.
  if grep -nE "AppDbContext|StoreAggregate|Microsoft\.EntityFrameworkCore|\b$aggregate\b" "$slice" "$test" "$parameterless_slice" "$parameterless_test" \
    "$list_slice" "$list_test" "$parameterless_list_slice" "$parameterless_list_test"; then
    echo "error: a computed query of $app_name reads the database or names an aggregate." >&2
    exit 1
  fi
  for generated in "$name" "$parameterless_name" "$list_name" "$parameterless_list_name"; do
    if grep -rn 'MyApp\|ModuleName\|QueryName\|AggregateName\|ResultDtoName\|DtoOrEmpty\|query-route\|FilterComments\|Parameter[A-Z][A-Za-z]*\|parameter-keys' \
      "$app_src/Features/$module/$generated" "$app/tests/$app_name.IntegrationTests/Features/$module/$generated"; then
      echo "error: the slice $module/$generated keeps a placeholder of the template." >&2
      exit 1
    fi
  done
  echo "    IQuery<${dto}> and IQuery<IReadOnlyList<${list_dto}>> with their validators, IQuery<${parameterless_dto}> and IQuery<IReadOnlyList<${parameterless_list_dto}>> without, TypedResults.Ok, no aggregate"

  echo "==> Checking that $app_name builds the computed queries and lists without HardSlice diagnostic and fails the check on their TODO(hardslice): tests only"
  expect_check_fails_on_todo_tests_only "the computed queries $module/$name and $module/$parameterless_name and the computed lists $module/$list_name and $module/$parameterless_list_name" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Computes_its_dto_from_its_filters" \
      "$app_name.IntegrationTests.Features.$module.$parameterless_name.${parameterless_name}Tests.Computes_its_dto" \
      "$app_name.IntegrationTests.Features.$module.$list_name.${list_name}Tests.Computes_its_dtos_from_its_filters" \
      "$app_name.IntegrationTests.Features.$module.$parameterless_list_name.${parameterless_list_name}Tests.Computes_its_dtos" | LC_ALL=C sort)"

  # The reference completion: each handler receives TimeProvider, a service of the host, and computes its DTO or its list from it and
  # the filter.
  echo "==> Checking that the reference completion of the computed queries and lists of $module passes the check of $app_name"
  sed -e "s/^internal sealed class ${name}Handler : /internal sealed class ${name}Handler(TimeProvider time) : /" \
    -e '/throw new NotImplementedException(/,/services of the domain\.");/c\
        Task.FromResult(new '"$dto"'(query.Year!.Value - time.GetUtcNow().Year + 1000m));' "$slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$slice"
  sed -e "s/^internal sealed class ${parameterless_name}Handler : /internal sealed class ${parameterless_name}Handler(TimeProvider time) : /" \
    -e '/throw new NotImplementedException(/,/services of the domain\.");/c\
        Task.FromResult(new '"$parameterless_dto"'(time.GetUtcNow().Year));' "$parameterless_slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$parameterless_slice"
  sed -e "s/^internal sealed class ${list_name}Handler : /internal sealed class ${list_name}Handler(TimeProvider time) : /" \
    -e '/throw new NotImplementedException(/,/services of the domain\.");/c\
        Task.FromResult<IReadOnlyList<'"$list_dto"'>>([new '"$list_dto"'(query.Year!.Value), new '"$list_dto"'(time.GetUtcNow().Year)]);' "$list_slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$list_slice"
  sed -e "s/^internal sealed class ${parameterless_list_name}Handler : /internal sealed class ${parameterless_list_name}Handler(TimeProvider time) : /" \
    -e '/throw new NotImplementedException(/,/services of the domain\.");/c\
        Task.FromResult<IReadOnlyList<'"$parameterless_list_dto"'>>([new '"$parameterless_list_dto"'(time.GetUtcNow().Year)]);' "$parameterless_list_slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$parameterless_list_slice"
  sed 's/^        Assert\.Fail("TODO(hardslice): assert each value of .*/        dto.Value.ShouldBe(1 - DateTimeOffset.UtcNow.Year + 1000m);/' "$test" > "$work/test.cs"
  mv "$work/test.cs" "$test"
  sed 's/^        Assert\.Fail("TODO(hardslice): assert each value of .*/        dto.Value.ShouldBe(DateTimeOffset.UtcNow.Year);/' "$parameterless_test" > "$work/test.cs"
  mv "$work/test.cs" "$parameterless_test"
  sed 's/^        Assert\.Fail("TODO(hardslice): assert each .* of the list .*/        dtos.Select(dto => dto.Value).ToArray().ShouldBe(new decimal[] { 1, DateTimeOffset.UtcNow.Year });/' "$list_test" > "$work/test.cs"
  mv "$work/test.cs" "$list_test"
  sed 's/^        Assert\.Fail("TODO(hardslice): assert each .* of the list .*/        dtos.Select(dto => dto.Value).ToArray().ShouldBe(new decimal[] { DateTimeOffset.UtcNow.Year });/' "$parameterless_list_test" > "$work/test.cs"
  mv "$work/test.cs" "$parameterless_list_test"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of the computed queries leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  rm -r "${app_src:?}/Features/$module/${name:?}" "$app/tests/$app_name.Tests/Features/$module/${name:?}" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/${name:?}" \
    "${app_src:?}/Features/$module/${parameterless_name:?}" "$app/tests/$app_name.IntegrationTests/Features/$module/${parameterless_name:?}" \
    "${app_src:?}/Features/$module/${list_name:?}" "$app/tests/$app_name.Tests/Features/$module/${list_name:?}" \
    "$app/tests/$app_name.IntegrationTests/Features/$module/${list_name:?}" \
    "${app_src:?}/Features/$module/${parameterless_list_name:?}" "$app/tests/$app_name.IntegrationTests/Features/$module/${parameterless_list_name:?}"
  mv "$work/module-computed.backup" "$module_file"
}

# PB-081: --require <policy> protects the endpoint of a slice. In module <module>, the command <name> and the command without parameters
# <parameterless-name> are generated with --require ProbeKey, the policy of the key scheme that write_probe_key_scheme writes in
# Shared/Http, and the query <query-name> of <aggregate> with its constant, --require ProbeKeyAuthentication.Policy (PB-153): each
# endpoint chains .RequireAuthorization("ProbeKey"), or the constant with the using of Shared/Http, each test sends the client of
# await app.CreateAuthorizedClientAsync("ProbeKey"), or of the constant, but the test of the 401, which sends none, followed by the
# TODO(hardslice): marker of the test of a 403. Before, --require is refused
# with exit 105 with --endpoint none, --every and a name that the code could not hold. While AppFactory has no client for the policy,
# the tests that send it fail with the message that says where to add it, and the tests of the 401 pass. Once the client is in
# AppFactory, the check fails on the TODO(hardslice): tests only, then passes after the reference completion, in which <create>
# creates the aggregate to store, with a test that sends the client from an instance derived with WithWebHostBuilder. Program.cs, AppFactory and the module are restored and everything else removed at the end.
probe_protected_endpoints() {
  local module="$1"
  local name="$2"
  local parameterless_name="$3"
  local query_name="$4"
  local aggregate="$5"
  local create="$6"
  local project="src/$app_name/$app_name.csproj"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local app_factory="$app/tests/$app_name.IntegrationTests/AppFactory.cs"
  local tests="$app/tests/$app_name.IntegrationTests/Features/$module"
  local missing_client="AppFactory has no client for the authorization policy 'ProbeKey'. Add one to AuthorizedClients, in AppFactory.cs of the integration tests"
  local refusal
  local slice
  local check_output
  local failures
  local expected_failures
  local index
  local policy_marker="    // TODO(hardslice): when the policy admits some authenticated clients and refuses others, such as members by their role, test the 403 of a client that it refuses"
  local -a fields
  local -a outputs=()
  local -a slices
  local -a policies
  local -a arguments

  cp "$app_src/Program.cs" "$work/program.backup"
  cp "$module_file" "$work/module-protected.backup"
  cp "$app_factory" "$work/app-factory.backup"

  echo "==> Checking that dotnet new hardslice-command and hardslice-query refuse --require without an endpoint to protect, or with a name the code could not hold, in $app_name"
  for refusal in "hardslice-command|a policy for a system command|--require protects the endpoint of the slice with an authorization policy, while --endpoint none, --every and --daily-at generate a system command|--require|ProbeKey|--endpoint|none" \
    "hardslice-command|a policy for a recurring command|--require protects the endpoint of the slice with an authorization policy, while --endpoint none, --every and --daily-at generate a system command|--require|ProbeKey|--every|00:00:30" \
    "hardslice-command|a policy name with a space|--require 'probe key' is not the name of an authorization policy that the template can write|--require|probe key" \
    "hardslice-query|a policy name with a quote|--require 'probe\"key' is not the name of an authorization policy that the template can write|--require|probe\"key|--aggregate|$aggregate"; do
    IFS='|' read -r -a fields <<< "$refusal"
    if [[ "${fields[0]}" == hardslice-command ]]; then
      expect_item_refused "${fields[0]}" "${fields[1]}" "${fields[2]}" --project "$project" --module "$module" --name "$name" "${fields[@]:3}"
    else
      expect_item_refused "${fields[0]}" "${fields[1]}" "${fields[2]}" --project "$project" --module "$module" --name "$query_name" "${fields[@]:3}"
    fi
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new ${fields[0]} refused ${fields[1]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  echo "==> Generating $module/$name, $module/$parameterless_name (--parameters none) with --require ProbeKey and $module/$query_name with --require ProbeKeyAuthentication.Policy in $app_name, whose key scheme is in Shared/Http"
  write_probe_key_scheme Http
  generate_command "$module" "$name" --route protections --require ProbeKey
  register_slice hardslice-command "$command_output"
  outputs+=("$command_output")
  generate_command "$module" "$parameterless_name" --route protected-imports --parameters none --require ProbeKey
  register_slice hardslice-command "$command_output"
  outputs+=("$command_output")
  generate_query "$module" "$query_name" --aggregate "$aggregate" --route protected-readings --require ProbeKeyAuthentication.Policy
  register_slice hardslice-query "$query_output"
  outputs+=("$query_output")
  slices=("$name" "$parameterless_name" "$query_name")
  policies=(ProbeKey ProbeKey ProbeKeyAuthentication.Policy)
  arguments=('"ProbeKey"' '"ProbeKey"' ProbeKeyAuthentication.Policy)
  for index in 0 1 2; do
    slice="${slices[$index]}"
    if [[ "${outputs[$index]}" != *"The endpoint requires the authorization policy ${policies[$index]}, which the application registers in src/$app_name/Shared/Http/ with its authentication scheme (docs/rules/HS015.md). Its integration tests send their requests through await app.CreateAuthorizedClientAsync(${arguments[$index]}), which fails until AuthorizedClients, in tests/$app_name.IntegrationTests/AppFactory.cs, holds the client of that policy"* ]]; then
      printf '%s\n' "${outputs[$index]}" >&2
      echo "error: dotnet new did not say what the policy ${policies[$index]} of $module/$slice asks of AppFactory." >&2
      exit 1
    fi
    if ! grep -Fxq "            .RequireAuthorization(${arguments[$index]});" "$app_src/Features/$module/$slice/$slice.cs" ||
      { [[ "$index" == 2 ]] && ! grep -Fxq "using $app_name.Shared.Http;" "$app_src/Features/$module/$slice/$slice.cs"; }; then
      cat "$app_src/Features/$module/$slice/$slice.cs" >&2
      echo "error: the endpoint of $module/$slice generated with --require ${policies[$index]} does not chain .RequireAuthorization(${arguments[$index]}), with the using of Shared/Http for a constant." >&2
      exit 1
    fi
    if ! grep -Fq "(await app.CreateAuthorizedClientAsync(${arguments[$index]}))." "$tests/$slice/${slice}Tests.cs" || grep -Fq 'app.CreateClient().' "$tests/$slice/${slice}Tests.cs" ||
      ! grep -Fxq '    public async Task Rejects_a_request_without_authentication_before_its_handler()' "$tests/$slice/${slice}Tests.cs" ||
      ! grep -Fxq '        var anonymous = app.CreateClient();' "$tests/$slice/${slice}Tests.cs" ||
      ! grep -Fq "$policy_marker" "$tests/$slice/${slice}Tests.cs"; then
      cat "$tests/$slice/${slice}Tests.cs" >&2
      echo "error: the tests of $module/$slice generated with --require ${policies[$index]} do not send the client of the policy, or have no test of the 401 without it, or no marker of the test of a 403." >&2
      exit 1
    fi
  done
  echo "    .RequireAuthorization(\"ProbeKey\") or of its constant, CreateAuthorizedClientAsync, the test of the 401 and the marker of the test of a 403"

  # AppFactory as generated: no client for ProbeKey. The tests that send it fail with its message, the tests of the 401 pass.
  echo "==> Checking that the tests that send the client of ProbeKey fail with the message of AppFactory while it has none, and that the tests of the 401 pass"
  if check_output="$(run_check check.sh 2>&1)"; then
    echo "error: scripts/check.sh passed with protected slices whose policy has no client in AppFactory." >&2
    exit 1
  fi
  check_output="$(strip_ansi <<< "$check_output")"
  failures="$(sed -n 's/^failed \([^ ]*\) (.*/\1/p' <<< "$check_output" | LC_ALL=C sort -u)"
  expected_failures="$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Handles_a_valid_command" \
    "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Rejects_an_invalid_command_with_a_validation_problem_before_its_handler" \
    "$app_name.IntegrationTests.Features.$module.$parameterless_name.${parameterless_name}Tests.Handles_the_command" \
    "$app_name.IntegrationTests.Features.$module.$query_name.${query_name}Tests.Reads_a_stored_aggregate_as_its_dto" \
    "$app_name.IntegrationTests.Features.$module.$query_name.${query_name}Tests.Returns_404_for_an_unknown_aggregate" | LC_ALL=C sort)"
  if [[ "$failures" != "$expected_failures" || "$check_output" != *"$missing_client"* ]] || grep -Eq '(error|warning) HS[0-9]{3}' <<< "$check_output"; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/check.sh did not fail on the tests that send the client of ProbeKey alone (${expected_failures//$'\n'/, }), with: $missing_client" >&2
    exit 1
  fi
  echo "    ${failures//$'\n'/, }: $missing_client"

  # The client of the policy, added to AppFactory as the application does: the header that the key scheme reads. AppFactory already
  # imports Shared.Http since PB-129: the using is added only when it is missing, as for Program.cs.
  echo "==> Checking that, with the client of ProbeKey in AppFactory, $app_name fails the check on the TODO(hardslice): tests of the protected slices only"
  if ! { grep -Fxq "using $app_name.Shared.Http;" "$work/app-factory.backup" || printf 'using %s.Shared.Http;\n' "$app_name"; awk '
      /^    internal static readonly Dictionary<string, Func<WebApplicationFactory<Program>, Task<HttpClient>>> AuthorizedClients =$/ { declared = 1 }
      { print }
      declared && /^        \{$/ && !added { print "            [ProbeKeyAuthentication.Policy] = AuthorizedBy(client => client.DefaultRequestHeaders.Add(\"X-Probe-Key\", \"probe\")),"; added = 1 }
      END { if (!added) exit 1 }' "$work/app-factory.backup"; } > "$app_factory"; then
    echo "error: the AppFactory of $app_name has no AuthorizedClients to hold the client of ProbeKey." >&2
    exit 1
  fi
  expect_check_fails_on_todo_tests_only "the protected slices $module/$name, $module/$parameterless_name and $module/$query_name" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$module.$parameterless_name.${parameterless_name}Tests.Handles_the_command" \
      "$app_name.IntegrationTests.Features.$module.$query_name.${query_name}Tests.Reads_a_stored_aggregate_as_its_dto" | LC_ALL=C sort)"

  echo "==> Checking that the reference completion of the protected slices passes the check of $app_name"
  complete_command "$module" "$name"
  complete_parameterless_command "$module" "$parameterless_name" id
  complete_query_tests "$aggregate" "$create" "$tests/$query_name/${query_name}Tests.cs"
  remove_policy_marker "$tests/$query_name/${query_name}Tests.cs"
  # The client of the policy also serves an instance derived with WithWebHostBuilder, as tests that replace a service build them.
  if ! awk '
      { lines[NR] = $0 }
      END {
        for (i = 1; i < NR; i++) print lines[i]
        print ""
        print "    [Fact]"
        print "    public async Task Handles_the_command_on_an_instance_derived_with_WithWebHostBuilder()"
        print "    {"
        print "        await using var app = new AppFactory(database);"
        print "        await using var derived = app.WithWebHostBuilder(_ => { });"
        print ""
        print "        var client = await derived.CreateAuthorizedClientAsync(\"ProbeKey\");"
        print ""
        print "        var response = await client.PostAsync(Route, content: null, TestContext.Current.CancellationToken);"
        print ""
        print "        response.StatusCode.ShouldBe(HttpStatusCode.OK);"
        print "    }"
        print lines[NR]
        if (lines[NR] != "}") exit 1
      }' "$tests/$parameterless_name/${parameterless_name}Tests.cs" > "$work/test.cs"; then
    echo "error: the integration test of $module/$parameterless_name does not end with the closing brace of its class." >&2
    exit 1
  fi
  mv "$work/test.cs" "$tests/$parameterless_name/${parameterless_name}Tests.cs"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of the protected slices leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  for slice in "$name" "$parameterless_name" "$query_name"; do
    rm -r "$app_src/Features/$module/${slice:?}" "$tests/${slice:?}"
  done
  rm -r "$app/tests/$app_name.Tests/Features/$module/${name:?}" "$app_src/Shared/Http/ProbeKeyAuthentication.cs"
  mv "$work/module-protected.backup" "$module_file"
  mv "$work/app-factory.backup" "$app_factory"
  mv "$work/program.backup" "$app_src/Program.cs"
}

# PB-153: writes in Shared/Http a session in a cookie, which POST /probe-sessions?role=<role> opens, and the policy ProbeAdmin, held in
# the constant ProbeSessions.Admin, that asks the role admin: as an application whose members sign in, and registers both in Program.cs.
write_probe_session_scheme() {
  cat > "$app_src/Shared/Http/ProbeSessions.cs" <<EOF
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace $app_name.Shared.Http;

public static class ProbeSessions
{
    public const string Admin = "ProbeAdmin";

    public const string Route = "/probe-sessions";

    public static IServiceCollection AddProbeSessions(this IServiceCollection services)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });
        services.AddAuthorizationBuilder().AddPolicy(Admin, policy => policy.RequireRole("admin"));
        return services;
    }

    public static IEndpointRouteBuilder MapProbeSessions(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(Route, async Task<NoContent> (string role, HttpContext context) =>
        {
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "probe"), new Claim(ClaimTypes.Role, role)],
                CookieAuthenticationDefaults.AuthenticationScheme);
            await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
            return TypedResults.NoContent();
        });
        return endpoints;
    }
}
EOF
  perl -pe 's/^(builder\.Services\.AddProblemDetails\(\);)$/$1\nbuilder.Services.AddProbeSessions();/; s/^(app\.Run\(\);)$/app.MapProbeSessions();\n\n$1/' \
    "$work/program-policy.backup" > "$app_src/Program.cs"
  if ! grep -Fxq "builder.Services.AddProbeSessions();" "$app_src/Program.cs" || ! grep -Fxq "app.MapProbeSessions();" "$app_src/Program.cs"; then
    echo "error: the Program.cs of $app_name no longer calls builder.Services.AddProblemDetails() and app.Run() on lines of their own." >&2
    exit 1
  fi
}

# PB-153: dotnet new hardslice-module --require <policy> requires the policy on the group of the module, and the slice templates
# find it. The module <module> is generated with --require ProbeSessions.Admin, the constant of a policy that asks a role of a
# session in a cookie (write_probe_session_scheme): its contract chains .RequireAuthorization(Policy) on its group and holds the
# constant in <module>Module.Policy.cs, with the using of Shared/Http. Before, a policy that the code could not hold is refused with
# exit 105. The command <name>, the command without parameters <parameterless-name> and the computed query <query-name>,
# generated without --require, map no policy of their own, and their tests send the client of await
# app.CreateAuthorizedClientAsync(<module>Module.Policy), but the test of the 401, which sends none. While AppFactory has no client for
# the policy, the tests that send it fail with its message and those of the 401 pass. An asynchronous entry of AuthorizedClients,
# which opens a session with the role of the policy, makes them fail on their TODO(hardslice): tests only, without rewriting them,
# then the reference completion passes the check, with a test of the 403 of a session of another role in place of the marker.
# Program.cs and AppFactory are restored and everything else removed at the end.
probe_module_policy() {
  local module="$1"
  local name="$2"
  local parameterless_name="$3"
  local query_name="$4"
  local project="src/$app_name/$app_name.csproj"
  local contract="src/$app_name/Features/$module/${module}Module.cs"
  local policy_file="src/$app_name/Features/$module/${module}Module.Policy.cs"
  local app_factory="$app/tests/$app_name.IntegrationTests/AppFactory.cs"
  local tests="$app/tests/$app_name.IntegrationTests/Features/$module"
  local query_slice="$app_src/Features/$module/$query_name/$query_name.cs"
  local query_dto
  local missing_client="AppFactory has no client for the authorization policy 'ProbeAdmin'. Add one to AuthorizedClients, in AppFactory.cs of the integration tests"
  local module_message
  local before
  local created
  local slice
  local check_output
  local failures
  local expected_failures

  query_dto="$(query_dto "$query_name")"
  cp "$app_src/Program.cs" "$work/program-policy.backup"
  cp "$app_factory" "$work/app-factory-policy.backup"

  echo "==> Checking that dotnet new hardslice-module refuses --require with a name the code could not hold, in $app_name"
  expect_item_refused hardslice-module "a policy name with a space" "--require 'probe admin' is not the name of an authorization policy that the template can write" \
    --project "$project" --name "$module" --require "probe admin"
  if [[ "$item_refused_status" != 105 ]]; then
    echo "error: dotnet new hardslice-module refused a policy name with a space with exit $item_refused_status instead of 105." >&2
    exit 1
  fi

  echo "==> Generating the module $module with --require ProbeSessions.Admin in $app_name, whose session scheme is in Shared/Http"
  write_probe_session_scheme
  before="$(cd "$app" && find src tests -type f -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort)"
  if ! module_output="$(new_item hardslice-module --project "$project" --name "$module" --require ProbeSessions.Admin)"; then
    printf '%s\n' "$module_output" >&2
    echo "error: dotnet new hardslice-module --require ProbeSessions.Admin failed on the module $module of $app_name." >&2
    exit 1
  fi
  created="$(LC_ALL=C comm -13 <(printf '%s\n' "$before") <(cd "$app" && find src tests -type f -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort))"
  if [[ "$created" != "$(printf '%s\n' "$contract" "$policy_file" | LC_ALL=C sort)" ]] ||
    ! grep -Fxq "public static partial class ${module}Module" "$app/$contract" ||
    ! grep -Fxq '        var group = endpoints.MapGroup(Route).RequireAuthorization(Policy);' "$app/$contract" ||
    ! grep -Fxq "using $app_name.Shared.Http;" "$app/$policy_file" ||
    ! grep -Fxq '    public const string Policy = ProbeSessions.Admin;' "$app/$policy_file" ||
    [[ "$module_output" != *"The group of the module requires the authorization policy ProbeSessions.Admin, which the application registers in src/$app_name/Shared/Http/ with its authentication scheme (docs/rules/HS015.md), held in ${module}Module.Policy, in $policy_file."* ]]; then
    printf '%s\n' "$module_output" "created:" "$created" >&2
    cat "$app/$contract" "$app/$policy_file" >&2
    echo "error: dotnet new hardslice-module --require ProbeSessions.Admin did not create $contract, whose group requires Policy, and $policy_file, which holds the constant, alone, or did not say so." >&2
    exit 1
  fi
  expect_no_leading_blank_line "dotnet new hardslice-module --require"
  register_module "$module_output"

  echo "==> Generating $module/$name, $module/$parameterless_name (--parameters none) and $module/$query_name (--result computed) without --require in $app_name"
  generate_command "$module" "$name" --route doors
  register_slice hardslice-command "$command_output"
  module_message="$command_output"
  generate_command "$module" "$parameterless_name" --route closings --parameters none
  register_slice hardslice-command "$command_output"
  generate_query "$module" "$query_name" --result computed --route status
  register_slice hardslice-query "$query_output"
  if [[ "$module_message$query_output" != *"The group of the module requires its authorization policy, ${module}Module.Policy, in $policy_file. The integration tests of the slice send their requests through await app.CreateAuthorizedClientAsync(${module}Module.Policy), which fails until AuthorizedClients"*"The group of the module requires its authorization policy, ${module}Module.Policy"* ]]; then
    printf '%s\n' "$module_message" "$query_output" >&2
    echo "error: dotnet new hardslice-command and hardslice-query did not say that the group of $module requires its policy." >&2
    exit 1
  fi
  for slice in "$name" "$parameterless_name" "$query_name"; do
    if grep -Fq 'RequireAuthorization' "$app_src/Features/$module/$slice/$slice.cs" ||
      ! grep -Fq "(await app.CreateAuthorizedClientAsync(${module}Module.Policy))." "$tests/$slice/${slice}Tests.cs" || grep -Fq 'app.CreateClient().' "$tests/$slice/${slice}Tests.cs" ||
      ! grep -Fxq '    public async Task Rejects_a_request_without_authentication_before_its_handler()' "$tests/$slice/${slice}Tests.cs" ||
      ! grep -Fxq '        var anonymous = app.CreateClient();' "$tests/$slice/${slice}Tests.cs" ||
      ! grep -Fq '    // TODO(hardslice): when the policy admits some authenticated clients and refuses others' "$tests/$slice/${slice}Tests.cs"; then
      cat "$app_src/Features/$module/$slice/$slice.cs" "$tests/$slice/${slice}Tests.cs" >&2
      echo "error: $module/$slice maps a policy of its own, or its tests do not send the client of the policy of the group of $module, or have no test of the 401, or no marker of the test of a 403." >&2
      exit 1
    fi
  done
  echo "    no policy of their own, CreateAuthorizedClientAsync(${module}Module.Policy), the test of the 401 and the marker of the test of a 403"

  echo "==> Checking that the tests that send the client of the policy of $module fail with the message of AppFactory while it has none, and that the tests of the 401 pass"
  if check_output="$(run_check check.sh 2>&1)"; then
    echo "error: scripts/check.sh passed with the slices of a protected module whose policy has no client in AppFactory." >&2
    exit 1
  fi
  check_output="$(strip_ansi <<< "$check_output")"
  failures="$(sed -n 's/^failed \([^ ]*\) (.*/\1/p' <<< "$check_output" | LC_ALL=C sort -u)"
  expected_failures="$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Handles_a_valid_command" \
    "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Rejects_an_invalid_command_with_a_validation_problem_before_its_handler" \
    "$app_name.IntegrationTests.Features.$module.$parameterless_name.${parameterless_name}Tests.Handles_the_command" \
    "$app_name.IntegrationTests.Features.$module.$query_name.${query_name}Tests.Computes_its_dto" | LC_ALL=C sort)"
  if [[ "$failures" != "$expected_failures" || "$check_output" != *"$missing_client"* ]] || grep -Eq '(error|warning) HS[0-9]{3}' <<< "$check_output"; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/check.sh did not fail on the tests that send the client of ProbeAdmin alone (${expected_failures//$'\n'/, }), with: $missing_client" >&2
    exit 1
  fi
  echo "    ${failures//$'\n'/, }: $missing_client"

  # The client of the policy, an asynchronous entry that opens a session with the role of the policy, as an application whose
  # members sign in writes it: the generated tests send it as they are.
  echo "==> Checking that, with an asynchronous client of ProbeAdmin in AppFactory that opens a session, $app_name fails the check on the TODO(hardslice): tests of $module only"
  if ! { grep -Fxq "using $app_name.Shared.Http;" "$work/app-factory-policy.backup" || printf 'using %s.Shared.Http;\n' "$app_name"; awk '
      /^    internal static readonly Dictionary<string, Func<WebApplicationFactory<Program>, Task<HttpClient>>> AuthorizedClients =$/ { declared = 1 }
      { print }
      declared && /^        \{$/ && !added {
        print "            [ProbeSessions.Admin] = async app =>"
        print "            {"
        print "                var client = app.CreateClient();"
        print "                var session = await client.PostAsync(ProbeSessions.Route + \"?role=admin\", content: null, TestContext.Current.CancellationToken);"
        print "                session.EnsureSuccessStatusCode();"
        print "                return client;"
        print "            },"
        added = 1
      }
      END { if (!added) exit 1 }' "$work/app-factory-policy.backup"; } > "$app_factory"; then
    echo "error: the AppFactory of $app_name has no AuthorizedClients to hold the client of ProbeAdmin." >&2
    exit 1
  fi
  expect_check_fails_on_todo_tests_only "the slices $module/$name, $module/$parameterless_name and $module/$query_name of a protected module" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$module.$parameterless_name.${parameterless_name}Tests.Handles_the_command" \
      "$app_name.IntegrationTests.Features.$module.$query_name.${query_name}Tests.Computes_its_dto" | LC_ALL=C sort)"

  # The reference completion, and the test of the 403 of a session of another role, which the policy refuses, in place of the
  # marker of the command without parameters.
  echo "==> Checking that the reference completion of the slices of $module, with the test of a 403, passes the check of $app_name"
  complete_command "$module" "$name"
  sed -e "s/^internal sealed class ${query_name}Handler : /internal sealed class ${query_name}Handler(TimeProvider time) : /" \
    -e '/throw new NotImplementedException(/,/services of the domain\.");/c\
        Task.FromResult(new '"$query_dto"'(time.GetUtcNow().Year));' "$query_slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$query_slice"
  sed 's/^        Assert\.Fail("TODO(hardslice): assert each value of .*/        dto.Value.ShouldBe(DateTimeOffset.UtcNow.Year);/' "$tests/$query_name/${query_name}Tests.cs" > "$work/test.cs"
  mv "$work/test.cs" "$tests/$query_name/${query_name}Tests.cs"
  remove_policy_marker "$tests/$query_name/${query_name}Tests.cs"
  if ! awk -v sessions="$app_name.Shared.Http.ProbeSessions" '
      /^    \/\/ TODO\(hardslice\): when the policy admits some authenticated clients and refuses others/ {
        print "    [Fact]"
        print "    public async Task Refuses_a_session_without_the_role_of_the_policy()"
        print "    {"
        print "        await using var app = new AppFactory(database);"
        print "        var client = app.CreateClient();"
        print "        var session = await client.PostAsync(" sessions ".Route + \"?role=counter\", content: null, TestContext.Current.CancellationToken);"
        print "        session.EnsureSuccessStatusCode();"
        print ""
        print "        var response = await client.PostAsync(Route, content: null, TestContext.Current.CancellationToken);"
        print ""
        print "        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);"
        print "    }"
        replaced = 1
        next
      }
      { print }
      END { if (!replaced) exit 1 }' "$tests/$parameterless_name/${parameterless_name}Tests.cs" > "$work/test.cs"; then
    echo "error: the integration test of $module/$parameterless_name has no marker of the test of a 403." >&2
    exit 1
  fi
  mv "$work/test.cs" "$tests/$parameterless_name/${parameterless_name}Tests.cs"
  complete_parameterless_command "$module" "$parameterless_name" id
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of the slices of $module leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  remove_module "$module"
  rm "$app_src/Shared/Http/ProbeSessions.cs"
  mv "$work/app-factory-policy.backup" "$app_factory"
  mv "$work/program-policy.backup" "$app_src/Program.cs"
}

# PB-162: dotnet new hardslice-module --environment <name> maps the group of the module in that environment alone, and the slice
# templates find it. Before, an environment name that is not letters and digits is refused with exit 105. The module <module>,
# generated with --environment Development, holds the name in <module>Module.Environment.cs. The command <name> and the computed
# query <query-name> generated in it run their integration tests with new AppFactory(database).InEnvironment(...Environment),
# and a test added to the command checks that the route answers 404 in the environment of the tests. The check fails on their
# TODO(hardslice): tests only, then the reference completion passes it. Program.cs is restored and the module removed at the end.
probe_module_environment() {
  local module="$1"
  local name="$2"
  local query_name="$3"
  local project="src/$app_name/$app_name.csproj"
  local contract="src/$app_name/Features/$module/${module}Module.cs"
  local environment_file="src/$app_name/Features/$module/${module}Module.Environment.cs"
  local tests="$app/tests/$app_name.IntegrationTests/Features/$module"
  local query_slice="$app_src/Features/$module/$query_name/$query_name.cs"
  local in_environment="new AppFactory(database).InEnvironment($app_name.Features.$module.${module}Module.Environment)"
  local query_dto
  local before
  local created
  local slice

  query_dto="$(query_dto "$query_name")"
  cp "$app_src/Program.cs" "$work/program-environment.backup"

  echo "==> Checking that dotnet new hardslice-module refuses --environment with a name that is not letters and digits, in $app_name"
  expect_item_refused hardslice-module "an environment name with a space" "--environment 'probe env' is not the name of an environment" \
    --project "$project" --name "$module" --environment "probe env"

  echo "==> Generating the module $module with --environment Development in $app_name"
  before="$(cd "$app" && find src tests -type f -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort)"
  if ! module_output="$(new_item hardslice-module --project "$project" --name "$module" --environment Development)"; then
    printf '%s\n' "$module_output" >&2
    echo "error: dotnet new hardslice-module --environment Development failed on the module $module of $app_name." >&2
    exit 1
  fi
  created="$(LC_ALL=C comm -13 <(printf '%s\n' "$before") <(cd "$app" && find src tests -type f -not -path '*/bin/*' -not -path '*/obj/*' | LC_ALL=C sort))"
  if [[ "$created" != "$(printf '%s\n' "$contract" "$environment_file" | LC_ALL=C sort)" ]] ||
    ! grep -Fxq "public static partial class ${module}Module" "$app/$contract" ||
    ! grep -Fxq '        if (!endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().IsEnvironment(Environment))' "$app/$contract" ||
    ! grep -Fxq '        var group = endpoints.MapGroup(Route).ExcludeFromDescription();' "$app/$contract" ||
    ! grep -Fxq '    public const string Environment = "Development";' "$app/$environment_file" ||
    [[ "$module_output" != *"The module maps its endpoints in the environment Development alone, held in ${module}Module.Environment, in $environment_file"* ]]; then
    printf '%s\n' "$module_output" "created:" "$created" >&2
    cat "$app/$contract" "$app/$environment_file" >&2
    echo "error: dotnet new hardslice-module --environment Development did not create $contract, mapped in Development alone, and $environment_file, which holds the name, alone, or did not say so." >&2
    exit 1
  fi
  expect_no_placeholder "dotnet new hardslice-module --environment"
  expect_no_leading_blank_line "dotnet new hardslice-module --environment"
  register_module "$module_output"

  echo "==> Generating $module/$name and $module/$query_name (--result computed) in the module $module of Development in $app_name"
  generate_command "$module" "$name" --route previews
  register_slice hardslice-command "$command_output"
  generate_query "$module" "$query_name" --result computed --route status
  register_slice hardslice-query "$query_output"
  for slice in "$name" "$query_name"; do
    if [[ "$(grep -c 'new AppFactory(' "$tests/$slice/${slice}Tests.cs")" != "$(grep -cF "$in_environment" "$tests/$slice/${slice}Tests.cs")" ]] ||
      ! grep -Fq "$in_environment" "$tests/$slice/${slice}Tests.cs"; then
      cat "$tests/$slice/${slice}Tests.cs" >&2
      echo "error: the integration tests of $module/$slice do not all start $in_environment." >&2
      exit 1
    fi
  done
  echo "    $name and $query_name: $in_environment"

  # The route of the command, which Development maps, answers 404 in the environment of the tests.
  if ! awk '
      /^    \[Fact\]$/ && !added {
        print "    [Fact]"
        print "    public async Task Is_not_mapped_outside_the_environment_of_its_module()"
        print "    {"
        print "        await using var app = new AppFactory(database);"
        print ""
        print "        var response = await app.CreateClient().PostAsync(Route, content: null, TestContext.Current.CancellationToken);"
        print ""
        print "        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.NotFound);"
        print "    }"
        print ""
        added = 1
      }
      { print }
      END { if (!added) exit 1 }' "$tests/$name/${name}Tests.cs" > "$work/test.cs"; then
    echo "error: the integration tests of $module/$name hold no test to add the test of the environment before." >&2
    exit 1
  fi
  mv "$work/test.cs" "$tests/$name/${name}Tests.cs"
  expect_check_fails_on_todo_tests_only "the slices $module/$name and $module/$query_name of a module of Development" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.$name.${name}Tests.Handles_a_valid_command" \
      "$app_name.IntegrationTests.Features.$module.$query_name.${query_name}Tests.Computes_its_dto" | LC_ALL=C sort)"

  echo "==> Checking that the reference completion of the slices of $module, tested in Development, passes the check of $app_name"
  complete_command "$module" "$name"
  sed -e "s/^internal sealed class ${query_name}Handler : /internal sealed class ${query_name}Handler(TimeProvider time) : /" \
    -e '/throw new NotImplementedException(/,/services of the domain\.");/c\
        Task.FromResult(new '"$query_dto"'(time.GetUtcNow().Year));' "$query_slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$query_slice"
  sed 's/^        Assert\.Fail("TODO(hardslice): assert each value of .*/        dto.Value.ShouldBe(DateTimeOffset.UtcNow.Year);/' "$tests/$query_name/${query_name}Tests.cs" > "$work/test.cs"
  mv "$work/test.cs" "$tests/$query_name/${query_name}Tests.cs"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of the slices of $module leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  remove_module "$module"
  mv "$work/program-environment.backup" "$app_src/Program.cs"
}

# The files that dotnet new hardslice-aggregate creates for the aggregate <name> of module <module>: its root, its identifier,
# its mapping in the module and its unit tests.
aggregate_files() {
  local module="$1"
  local name="$2"
  printf '%s\n' "src/$app_name.Domain/$module/$name.cs" \
    "src/$app_name.Domain/$module/${name}Id.cs" \
    "src/$app_name/Features/$module/${name}Configuration.cs" \
    "tests/$app_name.Tests/Domain/$module/${name}Tests.cs" \
    "tests/$app_name.IntegrationTests/Features/$module/${name}ConfigurationTests.cs"
}

# Generates the aggregate <module>/<name> with the remaining options, checks that its files exist, and leaves the printed
# instructions in $aggregate_output.
generate_aggregate() {
  local module="$1"
  local name="$2"
  shift 2
  local generated

  if ! aggregate_output="$(new_item hardslice-aggregate --project "src/$app_name/$app_name.csproj" --module "$module" --name "$name" "$@")"; then
    printf '%s\n' "$aggregate_output" >&2
    echo "error: dotnet new hardslice-aggregate failed on the aggregate $module/$name of $app_name." >&2
    exit 1
  fi
  while read -r generated; do
    if [[ ! -f "$app/$generated" ]]; then
      printf '%s\n' "$aggregate_output" >&2
      echo "error: dotnet new hardslice-aggregate did not create $generated in $app_name." >&2
      exit 1
    fi
  done < <(aggregate_files "$module" "$name")
}

# Generates the aggregate <name> of module <module>, which must exist, mapped to the table <table>, through every path of
# dotnet new hardslice-aggregate: refusals, the printed migration, a build without HardSlice diagnostic, the TODO(hardslice):
# test, then the missing migration, which the check detects, and the reference completion. The remaining options are passed to
# the generation. With <keep> 'keep', the aggregate and its migration stay for the query slices; with 'remove', both are removed.
probe_aggregate_template() {
  local module="$1"
  local name="$2"
  local table="$3"
  local keep="$4"
  shift 4
  local project="src/$app_name/$app_name.csproj"
  local migrations="$app_src/Shared/Persistence/Migrations"
  local unit_test="$app/tests/$app_name.Tests/Domain/$module/${name}Tests.cs"
  local configuration="$app_src/Features/$module/${name}Configuration.cs"
  local token_test="$app_name.IntegrationTests.Features.$module.${name}ConfigurationTests.Maps_the_RowVersion_of_${name}_on_xmin_as_its_concurrency_token"
  local mapped_test="$app_name.IntegrationTests.Features.$module.${name}ConfigurationTests.Maps_every_public_property_of_${name}"
  local aggregate_file="$app/src/$app_name.Domain/$module/$name.cs"
  local migration
  local migration_file
  local build_output
  local check_output
  local failures
  local generated

  echo "==> Checking that dotnet new hardslice-aggregate refuses an unreadable application, an invalid name, module or table, and a missing module in $app_name"
  expect_item_refused hardslice-aggregate "a run without the web project" "with --project src/<App>/<App>.csproj" --module "$module" --name "$name"
  expect_item_refused hardslice-aggregate "a run without name" "--name is required" --project "$project" --module "$module"
  expect_item_refused hardslice-aggregate "a name that is not PascalCase" "--name 'room-slot' is not PascalCase" --project "$project" --module "$module" --name room-slot
  expect_item_refused hardslice-aggregate "a run without module" "Missing mandatory option(s) for the template 'HardSlice aggregate': '--module'." --project "$project" --name "$name"
  expect_item_refused hardslice-aggregate "a module that is not PascalCase" "--module 'payments' is not PascalCase" --project "$project" --module payments --name "$name"
  expect_item_refused hardslice-aggregate "a module that does not exist" "module 'Payments' does not exist: src/$app_name/Features/Payments/PaymentsModule.cs was not found. Create the module first with dotnet new hardslice-module --project src/$app_name/$app_name.csproj --name Payments, then add the aggregate" --project "$project" --module Payments --name "$name"
  expect_item_refused hardslice-aggregate "a table that is not an identifier" "--table 'room-slots' is not a table name of letters, digits and underscores" --project "$project" --module "$module" --name "$name" --table room-slots
  # PB-056: names that the generated mapping and tests could not use, CS0118 for a namespace and CS0104 for an imported type.
  expect_item_refused hardslice-aggregate "an aggregate named as its module" "--name '$module' is already the name of a module or of a namespace of the application" --project "$project" --module "$module" --name "$module"
  expect_item_refused hardslice-aggregate "an aggregate named as a namespace of the application" "--name 'Domain' is already the name of a module or of a namespace of the application" --project "$project" --module "$module" --name Domain
  expect_item_refused hardslice-aggregate "an aggregate named as a type of the implicit usings" "--name 'Task' is already the name of a type that the files of the application or of its tests import" --project "$project" --module "$module" --name Task

  [[ ! -d "$migrations" ]] || cp -r "$migrations" "$work/migrations.backup"

  echo "==> Generating the aggregate $module/$name of $app_name with dotnet new hardslice-aggregate"
  generate_aggregate "$module" "$name" "$@"
  migration="dotnet ef migrations add Add$table --project src/$app_name --output-dir Shared/Persistence/Migrations"
  for expected in "Complete the aggregate $name of module $module, then add its migration:" \
    "dotnet tool restore" \
    "$migration"; do
    if ! grep -Fxq -- "$expected" <<< "${aggregate_output//Manual instructions: /}"; then
      printf '%s\n' "$aggregate_output" >&2
      echo "error: dotnet new hardslice-aggregate did not print the line '$expected'." >&2
      exit 1
    fi
  done
  while read -r generated; do
    if grep -q 'MyApp\|ModuleName\|AggregateName\|AggregateTable' "$app/$generated"; then
      echo "error: $generated, generated in $app_name, keeps a placeholder of the template." >&2
      exit 1
    fi
    # PB-056: the template cites no type of the Bookings sample, which --no-sample leaves out.
    if [[ "$module$name" != *Booking* ]] && grep -qi 'booking' "$app/$generated"; then
      echo "error: $generated, generated in $app_name, mentions the Bookings sample." >&2
      exit 1
    fi
  done < <(aggregate_files "$module" "$name")
  for expected in "public sealed class $name : IAggregateRoot" \
    "    private $name()" \
    "    public static $name Create() => new(${name}Id.New());" \
    "    public IReadOnlyList<IDomainEvent> DequeueDomainEvents()"; do
    if ! grep -Fxq -- "$expected" "$app/src/$app_name.Domain/$module/$name.cs"; then
      cat "$app/src/$app_name.Domain/$module/$name.cs" >&2
      echo "error: dotnet new hardslice-aggregate did not write the line '$expected' in the aggregate $name." >&2
      exit 1
    fi
  done
  if ! grep -Fxq "public readonly record struct ${name}Id(Guid Value)" "$app/src/$app_name.Domain/$module/${name}Id.cs" ||
    ! grep -Fxq "internal sealed class ${name}Configuration : IEntityTypeConfiguration<$name>" "$app_src/Features/$module/${name}Configuration.cs" ||
    ! grep -Fxq "        builder.ToTable(\"$table\");" "$app_src/Features/$module/${name}Configuration.cs"; then
    echo "error: dotnet new hardslice-aggregate did not declare ${name}Id as a record struct, or did not map $name to the table $table in an internal configuration." >&2
    exit 1
  fi
  # PB-087: the concurrency token of the aggregate, on xmin as for Booking, in its mapping only.
  if ! grep -Fxq '        builder.Property<uint>("RowVersion").IsRowVersion();' "$app_src/Features/$module/${name}Configuration.cs" ||
    grep -q 'Version' "$app/src/$app_name.Domain/$module/$name.cs"; then
    cat "$app_src/Features/$module/${name}Configuration.cs" >&2
    echo "error: dotnet new hardslice-aggregate did not map the concurrency token RowVersion of $name on xmin, or declared it in the domain." >&2
    exit 1
  fi
  # PB-093: the test of the model that holds that token, next to the integration tests of the module, with no marker to replace.
  if ! grep -Fxq "public sealed class ${name}ConfigurationTests(PostgresDatabase database)" "$app/tests/$app_name.IntegrationTests/Features/$module/${name}ConfigurationTests.cs" ||
    ! grep -Fxq "        var version = db.Model.FindEntityType(typeof($name))?.FindProperty(\"RowVersion\");" "$app/tests/$app_name.IntegrationTests/Features/$module/${name}ConfigurationTests.cs" ||
    grep -q 'TODO(hardslice):' "$app/tests/$app_name.IntegrationTests/Features/$module/${name}ConfigurationTests.cs"; then
    cat "$app/tests/$app_name.IntegrationTests/Features/$module/${name}ConfigurationTests.cs" >&2
    echo "error: dotnet new hardslice-aggregate did not generate the test of the concurrency token of $name, or left a TODO(hardslice): marker in it." >&2
    exit 1
  fi
  expect_item_refused hardslice-aggregate "an aggregate that exists" "--force" --project "$project" --module "$module" --name "$name"

  # The analyzers of the domain and of the web project see the aggregate and its mapping: HS007, HS008, HS901 and HS902 stay silent.
  echo "==> Checking that $app_name builds the aggregate $module/$name without HardSlice diagnostic, HS007, HS008, HS901 and HS902 included"
  if ! build_output="$(cd "$app" && dotnet build "$app_name.slnx" 2>&1)" || grep -Eq '(error|warning) HS[0-9]{3}' <<< "$build_output"; then
    printf '%s\n' "$build_output" >&2
    echo "error: $app_name does not build the aggregate $module/$name without HardSlice diagnostic." >&2
    exit 1
  fi
  echo "    $name, ${name}Id and ${name}Configuration build"

  # The check runs the unit tests before the integration tests: the TODO(hardslice): test fails first, the missing migration then.
  echo "==> Checking that the check of $app_name fails on the TODO(hardslice): test of $module/$name only"
  expect_check_fails_on_todo_tests_only "the generated aggregate $module/$name" \
    "$app_name.Tests.Domain.$module.${name}Tests.Create_gives_the_new_${name}_its_state"

  # The reference completion of the test: the state of the generated aggregate is its identifier, already asserted.
  sed '/^        Assert\.Fail("TODO(hardslice): /,/Should\.Throw<DomainException>\.");$/d' "$unit_test" > "$work/test.cs"
  mv "$work/test.cs" "$unit_test"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of $module/$name leaves TODO(hardslice): markers." >&2
    exit 1
  fi

  # MigrationsTests always fails. Once the solution has a migration, EF Core also refuses to migrate the database of the others.
  echo "==> Checking that the check of $app_name detects the missing migration of $module/$name"
  if check_output="$(run_check check.sh 2>&1)"; then
    echo "error: scripts/check.sh passed on the aggregate $module/$name without its migration." >&2
    exit 1
  fi
  check_output="$(strip_ansi <<< "$check_output")"
  failures="$(sed -n 's/^failed \([^ ]*\) (.*/\1/p' <<< "$check_output" | LC_ALL=C sort -u)"
  if [[ "$failures" != *"$app_name.IntegrationTests.Shared.Persistence.MigrationsTests.Model_has_no_changes_missing_from_the_migrations"* ]] ||
    grep -v "^$app_name\.IntegrationTests\." <<< "$failures" ||
    [[ "$check_output" != *"has pending changes. Add a new migration before updating the database."* &&
      "$check_output" != *"Add a migration: dotnet ef migrations add <Name> --project src/$app_name --output-dir Shared/Persistence/Migrations"* ]] ||
    grep -Eq '(error|warning) HS[0-9]{3}' <<< "$check_output"; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/check.sh did not fail on the integration tests alone, MigrationsTests included, for the missing migration of $module/$name." >&2
    exit 1
  fi
  echo "    MigrationsTests: the model has changes missing from the migrations"

  echo "==> Checking that $app_name passes the check once the migration of $module/$name is added as printed"
  (
    cd "$app"
    dotnet tool restore > /dev/null
    $migration
  )
  # PB-087: the migration records the token in the model, as a column that Npgsql never creates, xmin being a system column.
  migration_file="$(find "$migrations" -name "*_Add$table.cs" -not -name '*.Designer.cs')"
  if ! grep -Fq 'xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)' "$migration_file" ||
    ! grep -Fq "modelBuilder.Entity(\"$app_name.Domain.$module.$name\"" "$migrations/AppDbContextModelSnapshot.cs" ||
    ! awk -v entity="modelBuilder.Entity(\"$app_name.Domain.$module.$name\"" '
        index($0, entity) { inside = 1 }
        inside && /^                }\);$/ { inside = 0 }
        inside && /b\.Property<uint>\("RowVersion"\)/ { version = 1 }
        inside && version && /\.HasColumnName\("xmin"\);/ { found = 1 }
        END { exit !found }' "$migrations/AppDbContextModelSnapshot.cs"; then
    cat "$migration_file" >&2
    echo "error: the migration of $module/$name does not record its concurrency token RowVersion on xmin in the model snapshot." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"
  echo "    ${name}ConfigurationTests: the concurrency token of $name is mapped on xmin"

  # PB-093: a mapping without its token, recorded by a migration, leaves MigrationsTests green: the generated test alone fails.
  # Npgsql generates no SQL for the DropColumn of xmin, so the database of the tests migrates.
  # PB-158 (Brenier 16): in the same run, a property without setter that the mapping does not name, which EF Core leaves out of the
  # model and of the migration without error: the generated test of the mapping alone names it.
  echo "==> Checking that the tests of the mapping of $module/$name fail once the token leaves it, with its migration, and on a property it does not map"
  cp "$configuration" "$work/token-configuration.backup"
  cp "$aggregate_file" "$work/token-aggregate.backup"
  sed "s/^    public ${name}Id Id { get; }\$/&\n\n    public string Label { get; } = string.Empty;/" "$aggregate_file" > "$work/aggregate.cs"
  mv "$work/aggregate.cs" "$aggregate_file"
  if ! grep -Fxq '    public string Label { get; } = string.Empty;' "$aggregate_file"; then
    echo "error: the probe did not add a property without setter to the aggregate $module/$name." >&2
    exit 1
  fi
  cp -r "$migrations" "$work/token-migrations.backup"
  sed '/^        builder\.Property<uint>("RowVersion")\.IsRowVersion();$/d' "$configuration" > "$work/configuration.cs"
  mv "$work/configuration.cs" "$configuration"
  if grep -q 'IsRowVersion' "$configuration"; then
    echo "error: the probe did not remove the concurrency token from the mapping of $module/$name." >&2
    exit 1
  fi
  (
    cd "$app"
    dotnet ef migrations add "Remove${name}Version" --project "src/$app_name" --output-dir Shared/Persistence/Migrations
  )
  if check_output="$(run_check check.sh 2>&1)"; then
    echo "error: scripts/check.sh passed on the aggregate $module/$name without its concurrency token." >&2
    exit 1
  fi
  check_output="$(strip_ansi <<< "$check_output")"
  failures="$(sed -n 's/^failed \([^ ]*\) (.*/\1/p' <<< "$check_output" | LC_ALL=C sort -u)"
  if [[ "$failures" != "$(printf '%s\n' "$mapped_test" "$token_test" | LC_ALL=C sort)" ||
    "$check_output" != *"${name}Configuration maps no concurrency token: keep builder.Property<uint>(\"RowVersion\").IsRowVersion();."* ||
    "$check_output" != *"${name}Configuration maps none of these properties of $name: name each one"* ||
    "$check_output" != *'"Label"'* ]]; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/check.sh did not fail on $token_test and $mapped_test alone, with their messages, for the aggregate $module/$name without its concurrency token and with a property that its mapping does not name." >&2
    exit 1
  fi
  echo "    $token_test: fails without the token"
  echo "    $mapped_test: names the property Label that the mapping leaves out"
  mv "$work/token-configuration.backup" "$configuration"
  mv "$work/token-aggregate.backup" "$aggregate_file"
  rm -r "${migrations:?}"
  mv "$work/token-migrations.backup" "$migrations"

  if [[ "$keep" == remove ]]; then
    while read -r generated; do
      rm "${app:?}/${generated:?}"
    done < <(aggregate_files "$module" "$name")
    rm -r "${migrations:?}"
    [[ ! -d "$work/migrations.backup" ]] || mv "$work/migrations.backup" "$migrations"
  else
    rm -rf "${work:?}/migrations.backup"
  fi
}

# The files that dotnet new hardslice-entity creates for the child entity <name> of module <module>, besides the converter of
# the identifier of its root, which only the first child of a root creates.
entity_files() {
  local module="$1"
  local name="$2"
  printf '%s\n' "src/$app_name.Domain/$module/$name.cs" \
    "src/$app_name.Domain/$module/${name}Id.cs" \
    "src/$app_name/Features/$module/${name}Configuration.cs" \
    "tests/$app_name.Tests/Domain/$module/${name}Tests.cs"
}

# Generates the child entity <name> of the aggregate <module>/<aggregate> with the remaining options, checks that its files
# exist, and leaves the printed instructions in $entity_output.
generate_entity() {
  local module="$1"
  local aggregate="$2"
  local name="$3"
  shift 3
  local generated

  if ! entity_output="$(new_item hardslice-entity --project "src/$app_name/$app_name.csproj" --module "$module" --aggregate "$aggregate" --name "$name" "$@")"; then
    printf '%s\n' "$entity_output" >&2
    echo "error: dotnet new hardslice-entity failed on the child entity $name of $module/$aggregate in $app_name." >&2
    exit 1
  fi
  while read -r generated; do
    if [[ ! -f "$app/$generated" ]]; then
      printf '%s\n' "$entity_output" >&2
      echo "error: dotnet new hardslice-entity did not create $generated in $app_name." >&2
      exit 1
    fi
  done < <(entity_files "$module" "$name")
}

# Generates two child entities of the aggregate <aggregate> of module <module>, mapped to the table <aggregate>s and without a
# converter of its identifier yet, through every path of dotnet new hardslice-entity: its refusals, <held> held in a collection
# of the root, which creates the converter of the identifier of the root, then <with-id>, which holds that identifier
# (--link id), mapped to the table <table>, and reuses the converter. Both build without HardSlice diagnostic, HS008 included,
# fail the check on their TODO(hardslice): tests only, then pass it once the root holds the collection its instructions print,
# the markers are replaced and the printed migration is added. The children, the converter and the migration are removed and
# the root restored at the end.
probe_entity_template() {
  local module="$1"
  local aggregate="$2"
  local held="$3"
  local with_id="$4"
  local table="$5"
  local project="src/$app_name/$app_name.csproj"
  local migrations="$app_src/Shared/Persistence/Migrations"
  local root="$app/src/$app_name.Domain/$module/$aggregate.cs"
  local converter="$app_src/Features/$module/${aggregate}IdConverter.cs"
  local collection="${held}s"
  local field="_${collection,}"
  local held_lines
  local held_output
  local migration
  local migration_file
  local build_output
  local refusal
  local fields
  local arguments
  local option
  local converter_sum
  local check_output
  local generated
  local expected

  if [[ -e "$converter" ]]; then
    echo "error: $module/$aggregate of $app_name already has its converter ${aggregate}IdConverter: the probe of hardslice-entity needs a root without it." >&2
    exit 1
  fi

  echo "==> Checking that dotnet new hardslice-entity refuses an unreadable application, an invalid or missing name, module or aggregate, an invalid table and a name the module cannot take in $app_name"
  expect_item_refused hardslice-entity "a run without the web project" "with --project src/<App>/<App>.csproj" --module "$module" --aggregate "$aggregate" --name "$held"
  expect_item_refused hardslice-entity "a run without module" "Missing mandatory option(s) for the template 'HardSlice child entity': '--module'." --project "$project" --aggregate "$aggregate" --name "$held"
  expect_item_refused hardslice-entity "a run without aggregate" "Missing mandatory option(s) for the template 'HardSlice child entity': '--aggregate'." --project "$project" --module "$module" --name "$held"
  expect_item_refused hardslice-entity "an unknown link" "'parent' is not a valid value for --link" --project "$project" --module "$module" --aggregate "$aggregate" --name "$held" --link parent
  for refusal in "a run without name|--name is required" \
    "a name that is not PascalCase|--name 'room-seat' is not PascalCase|--name|room-seat" \
    "a module that is not PascalCase|--module 'payments' is not PascalCase|--module|payments" \
    "a module that does not exist|module 'Payments' does not exist: src/$app_name/Features/Payments/PaymentsModule.cs was not found|--module|Payments" \
    "an aggregate that is not PascalCase|--aggregate 'invoice' is not PascalCase|--aggregate|invoice" \
    "an aggregate that the module does not map|aggregate 'Invoice' does not exist in module '$module': its mapping src/$app_name/Features/$module/InvoiceConfiguration.cs was not found. Create the aggregate first with dotnet new hardslice-aggregate --project src/$app_name/$app_name.csproj --module $module --name Invoice|--aggregate|Invoice" \
    "a table that is not an identifier|--table 'room-seats' is not a table name of letters, digits and underscores|--table|room-seats" \
    "a child entity named as its module|--name '$module' is already the name of a module or of a namespace of the application|--name|$module" \
    "a child entity named as a namespace of the application|--name 'Domain' is already the name of a module or of a namespace of the application|--name|Domain" \
    "a child entity named as a type of the implicit usings|--name 'Task' is already the name of a type that the files of the application or of its tests import|--name|Task" \
    "a child entity named as its aggregate|--name '$aggregate' is already mapped in module '$module': src/$app_name/Features/$module/${aggregate}Configuration.cs exists|--name|$aggregate"; do
    IFS='|' read -r -a fields <<< "$refusal"
    # The valid value of each option that the refusal does not give, and none for --name in the run without name.
    arguments=(--project "$project")
    for option in --module --aggregate --name; do
      [[ " ${fields[*]:2} " == *" $option "* || ( "$option" == --name && "${fields[0]}" == "a run without name" ) ]] && continue
      case "$option" in
        --module) arguments+=(--module "$module") ;;
        --aggregate) arguments+=(--aggregate "$aggregate") ;;
        --name) arguments+=(--name "$held") ;;
      esac
    done
    expect_item_refused hardslice-entity "${fields[0]}" "${fields[1]}" "${arguments[@]}" "${fields[@]:2}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-entity refused ${fields[0]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  cp "$root" "$work/entity-root.backup"
  [[ ! -d "$migrations" ]] || cp -r "$migrations" "$work/entity-migrations.backup"

  echo "==> Generating the child entity $held of $module/$aggregate in $app_name, held in a collection of its root, with dotnet new hardslice-entity"
  generate_entity "$module" "$aggregate" "$held"
  held_output="$entity_output"
  if [[ ! -f "$converter" ]]; then
    echo "error: dotnet new hardslice-entity did not create the converter ${aggregate}IdConverter with the first child of $aggregate." >&2
    exit 1
  fi
  held_lines="$(printf '%s\n' "private readonly List<$held> $field = [];" "public IReadOnlyList<$held> $collection => $field.AsReadOnly();")"
  for expected in "Complete the child entity $held of aggregate $aggregate, then add its migration:" \
    "private readonly List<$held> $field = [];" \
    "public IReadOnlyList<$held> $collection => $field.AsReadOnly();" \
    "dotnet ef migrations add Add$collection --project src/$app_name --output-dir Shared/Persistence/Migrations"; do
    if ! grep -Fxq -- "$expected" <<< "${entity_output//Manual instructions: /}"; then
      printf '%s\n' "$entity_output" >&2
      echo "error: dotnet new hardslice-entity did not print the line '$expected'." >&2
      exit 1
    fi
  done
  for expected in "src/$app_name.Domain/$module/$held.cs|public sealed class $held : IEntity" \
    "src/$app_name.Domain/$module/$held.cs|    public static $held Create() => new(${held}Id.New());" \
    "src/$app_name.Domain/$module/${held}Id.cs|public readonly record struct ${held}Id(Guid Value)" \
    "src/$app_name/Features/$module/${held}Configuration.cs|internal sealed class ${held}Configuration : IEntityTypeConfiguration<$held>" \
    "src/$app_name/Features/$module/${held}Configuration.cs|        builder.ToTable(\"$collection\");" \
    "src/$app_name/Features/$module/${held}Configuration.cs|        builder.Property<${aggregate}Id>(\"${aggregate}Id\").HasConversion<${aggregate}IdConverter>();" \
    "src/$app_name/Features/$module/${held}Configuration.cs|            .WithMany(\"$collection\")" \
    "src/$app_name/Features/$module/${aggregate}IdConverter.cs|internal sealed class ${aggregate}IdConverter() : ValueConverter<${aggregate}Id, Guid>(id => id.Value, value => new ${aggregate}Id(value));"; do
    if ! grep -Fxq -- "${expected#*|}" "$app/${expected%%|*}"; then
      cat "$app/${expected%%|*}" >&2
      echo "error: dotnet new hardslice-entity did not write the line '${expected#*|}' in ${expected%%|*}." >&2
      exit 1
    fi
  done
  expect_item_refused hardslice-entity "a child entity that exists" "--name '$held' is already mapped in module '$module'" --project "$project" --module "$module" --aggregate "$aggregate" --name "$held"
  if [[ "$item_refused_status" != 105 ]]; then
    echo "error: dotnet new hardslice-entity refused a child entity that exists with exit $item_refused_status instead of 105." >&2
    exit 1
  fi

  echo "==> Generating the child entity $with_id of $module/$aggregate in $app_name, which holds the identifier of its root, with dotnet new hardslice-entity --link id --table $table"
  converter_sum="$(cksum < "$converter")"
  generate_entity "$module" "$aggregate" "$with_id" --link id --table "$table"
  if [[ "$(cksum < "$converter")" != "$converter_sum" ]] ||
    [[ "$(find "$app_src/Features/$module" -name '*IdConverter.cs' | wc -l)" != 1 ]]; then
    echo "error: dotnet new hardslice-entity did not reuse the converter ${aggregate}IdConverter for the second child of $aggregate." >&2
    exit 1
  fi
  for expected in "Complete the child entity $with_id of aggregate $aggregate, then add its migration:" \
    "dotnet ef migrations add Add$table --project src/$app_name --output-dir Shared/Persistence/Migrations"; do
    if ! grep -Fxq -- "$expected" <<< "${entity_output//Manual instructions: /}"; then
      printf '%s\n' "$entity_output" >&2
      echo "error: dotnet new hardslice-entity --link id did not print the line '$expected'." >&2
      exit 1
    fi
  done
  if [[ "$entity_output" == *"private readonly List<"* ]]; then
    printf '%s\n' "$entity_output" >&2
    echo "error: dotnet new hardslice-entity --link id asks for a collection of the root." >&2
    exit 1
  fi
  for expected in "src/$app_name.Domain/$module/$with_id.cs|    public ${aggregate}Id ${aggregate}Id { get; }" \
    "src/$app_name.Domain/$module/$with_id.cs|    public static $with_id Create(${aggregate}Id ${aggregate,}Id) => new(${with_id}Id.New(), ${aggregate,}Id);" \
    "src/$app_name/Features/$module/${with_id}Configuration.cs|        builder.ToTable(\"$table\");" \
    "src/$app_name/Features/$module/${with_id}Configuration.cs|        builder.Property(entity => entity.${aggregate}Id).HasConversion<${aggregate}IdConverter>();" \
    "src/$app_name/Features/$module/${with_id}Configuration.cs|            .WithMany()" \
    "src/$app_name/Features/$module/${with_id}Configuration.cs|            .HasForeignKey(entity => entity.${aggregate}Id)"; do
    if ! grep -Fxq -- "${expected#*|}" "$app/${expected%%|*}"; then
      cat "$app/${expected%%|*}" >&2
      echo "error: dotnet new hardslice-entity --link id did not write the line '${expected#*|}' in ${expected%%|*}." >&2
      exit 1
    fi
  done
  while read -r generated; do
    if grep -q 'MyApp\|ModuleName\|AggregateName\|aggregateName\|EntityName\|EntityTable\|EntityCollection\|entityCollection\|#if\|#else\|#endif' "$app/$generated"; then
      echo "error: $generated, generated in $app_name, keeps a placeholder or a condition of the template." >&2
      exit 1
    fi
    # PB-056: the template cites no type of the Bookings sample, which --no-sample leaves out.
    if [[ "$module$aggregate" != *Booking* ]] && grep -qi 'booking' "$app/$generated"; then
      echo "error: $generated, generated in $app_name, mentions the Bookings sample." >&2
      exit 1
    fi
  done < <(entity_files "$module" "$held"; entity_files "$module" "$with_id"; echo "src/$app_name/Features/$module/${aggregate}IdConverter.cs")

  # HS008 knows no owner for either child yet, then knows the root as the owner of the held one: neither reports.
  echo "==> Checking that $app_name builds both children of $module/$aggregate without HardSlice diagnostic, HS007, HS008 and HS902 included"
  if ! build_output="$(cd "$app" && dotnet build "$app_name.slnx" 2>&1)" || grep -Eq '(error|warning) HS[0-9]{3}' <<< "$build_output"; then
    printf '%s\n' "$build_output" >&2
    echo "error: $app_name does not build the children of $module/$aggregate without HardSlice diagnostic." >&2
    exit 1
  fi
  echo "    $held, $with_id and ${aggregate}IdConverter build"

  # Until the root holds the collection that the mapping of the held child names, EF Core builds no model: the tests that build
  # it fail with the TODO(hardslice): tests, on the message that the instructions announce.
  echo "==> Checking that the check of $app_name fails on the collection of $held missing from $aggregate, as the template says"
  if check_output="$(run_check check.sh 2>&1)"; then
    echo "error: scripts/check.sh passed on the generated children of $module/$aggregate." >&2
    exit 1
  fi
  check_output="$(strip_ansi <<< "$check_output")"
  if [[ "$check_output" != *"The navigation '$collection' cannot be added to the entity type '$aggregate' because there is no corresponding CLR property"* ]] ||
    [[ "$held_output" != *"saying that the navigation $collection has no corresponding CLR property"* ]] ||
    grep -Eq '(error|warning) HS[0-9]{3}' <<< "$check_output"; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/check.sh did not fail on the collection $collection missing from $aggregate, without HardSlice diagnostic." >&2
    exit 1
  fi
  echo "    EF Core: the navigation '$collection' has no corresponding CLR property on '$aggregate'"

  # The reference completion: the root holds the collection as the instructions print it, the state of each child is its identifiers.
  echo "==> Completing $module/$aggregate with the collection of $held that the template printed"
  if ! HELD_LINES="$held_lines" awk '
      BEGIN { split(ENVIRON["HELD_LINES"], held, "\n") }
      { print }
      /^    private readonly List<IDomainEvent> _domainEvents = \[\];$/ { print "    " held[1]; added++ }
      /^    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents\.AsReadOnly\(\);$/ { print ""; print "    " held[2]; added++ }
      END { if (added != 2) exit 1 }' "$root" > "$work/root.cs"; then
    echo "error: $root has no list of events or no DomainEvents to add the collection of $held next to." >&2
    exit 1
  fi
  mv "$work/root.cs" "$root"

  echo "==> Checking that the check of $app_name then fails on the TODO(hardslice): tests of the children of $module/$aggregate only"
  expect_check_fails_on_todo_tests_only "the generated children of $module/$aggregate" \
    "$(printf '%s\n' "$app_name.Tests.Domain.$module.${held}Tests.Create_gives_the_new_${held}_its_state" \
      "$app_name.Tests.Domain.$module.${with_id}Tests.Create_gives_the_new_${with_id}_its_state" | LC_ALL=C sort)"
  for generated in "$held" "$with_id"; do
    sed '/^        Assert\.Fail("TODO(hardslice): /,/");$/d' "$app/tests/$app_name.Tests/Domain/$module/${generated}Tests.cs" > "$work/test.cs"
    mv "$work/test.cs" "$app/tests/$app_name.Tests/Domain/$module/${generated}Tests.cs"
  done
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of the children of $module/$aggregate leaves TODO(hardslice): markers." >&2
    exit 1
  fi

  echo "==> Checking that $app_name passes the check once the migration printed for $held is added, with the tables of both children"
  migration="dotnet ef migrations add Add$collection --project src/$app_name --output-dir Shared/Persistence/Migrations"
  (
    cd "$app"
    dotnet tool restore > /dev/null
    $migration
  )
  migration_file="$(find "$migrations" -name "*_Add$collection.cs" -not -name '*.Designer.cs')"
  for expected in "name: \"$collection\"," "name: \"$table\"," "principalTable: \"${aggregate}s\","; do
    if ! grep -Fq -- "$expected" "$migration_file"; then
      cat "$migration_file" >&2
      echo "error: the migration of the children of $module/$aggregate does not hold '$expected'." >&2
      exit 1
    fi
  done
  if [[ "$(grep -Fc 'onDelete: ReferentialAction.Cascade' "$migration_file")" != 2 ]]; then
    cat "$migration_file" >&2
    echo "error: the migration of the children of $module/$aggregate does not delete both children with their root." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  while read -r generated; do
    rm "${app:?}/${generated:?}"
  done < <(entity_files "$module" "$held"; entity_files "$module" "$with_id")
  rm "${converter:?}"
  mv "$work/entity-root.backup" "$root"
  rm -r "${migrations:?}"
  [[ ! -d "$work/entity-migrations.backup" ]] || mv "$work/entity-migrations.backup" "$migrations"
}

# PB-107: the value object <name> of module <module>, which must exist, through every path of dotnet new hardslice-value-object:
# its refusals, among them a name of the type <existing> that the domain of the module already has, then the record and its unit
# tests, which build without HardSlice diagnostic and pass, the check failing on the TODO(hardslice): marker of its rule alone,
# and a reference completion, two counts and the rate computed from them, which passes the check. Both files are removed at the end.
probe_value_object_template() {
  local module="$1"
  local name="$2"
  local existing="$3"
  local project="src/$app_name/$app_name.csproj"
  local source="src/$app_name.Domain/$module/$name.cs"
  local tests="tests/$app_name.Tests/Domain/$module/${name}Tests.cs"
  local value_object_output
  local refusal
  local fields
  local arguments
  local option
  local expected
  local generated
  local build_output
  local check_output
  local status
  local marker

  if [[ ! -f "$app/src/$app_name.Domain/$module/$existing.cs" ]]; then
    echo "error: the domain of module $module of $app_name has no $existing.cs for the probe of hardslice-value-object to refuse that name." >&2
    exit 1
  fi
  for generated in "$source" "$tests"; do
    if [[ -e "$app/$generated" ]]; then
      echo "error: $app_name already holds $generated: the probe of hardslice-value-object needs a free name." >&2
      exit 1
    fi
  done

  echo "==> Checking that dotnet new hardslice-value-object refuses an unreadable application, an invalid or missing name or module, and a name the module cannot take in $app_name"
  expect_item_refused hardslice-value-object "a run without the web project" "with --project src/<App>/<App>.csproj" --module "$module" --name "$name"
  expect_item_refused hardslice-value-object "a run without module" "Missing mandatory option(s) for the template 'HardSlice value object': '--module'." --project "$project" --name "$name"
  for refusal in "a run without name|--name is required" \
    "a name that is not PascalCase|--name 'delivery-rate' is not PascalCase|--name|delivery-rate" \
    "a module that is not PascalCase|--module 'payments' is not PascalCase|--module|payments" \
    "a module that does not exist|module 'Payments' does not exist: src/$app_name/Features/Payments/PaymentsModule.cs was not found|--module|Payments" \
    "a value object named as its module|--name '$module' is already the name of a module or of a namespace of the application|--name|$module" \
    "a value object named as a namespace of the application|--name 'Domain' is already the name of a module or of a namespace of the application|--name|Domain" \
    "a value object named as a type of the implicit usings|--name 'Range' is already the name of a type that the files of the application or of its tests import|--name|Range" \
    "a value object named as a type of the module|--name '$existing' already exists in module '$module': src/$app_name.Domain/$module/$existing.cs or tests/$app_name.Tests/Domain/$module/${existing}Tests.cs exists|--name|$existing" \
    "a list of fields that is not well formed|--fields 'count' is not a list of <Name>:<Type> separated by commas|--fields|count" \
    "a field of an unknown type|field 'Count' of --fields has the type 'float'|--fields|Count:float" \
    "a field given twice|--fields names 'Count' twice, in any case|--fields|Count:int,COUNT:long" \
    "a field named as the value object|--fields names a field '$name', the name of the value object|--fields|$name:int" \
    "a field named as a member of every record|--fields names a field 'ToString', a member that every record already has|--fields|ToString:string" \
    "a field of a type of the domain without file|field 'Rate' of --fields has a type of the domain whose file src/$app_name.Domain/$module/MissingRate.cs does not exist|--fields|Count:int,Rate:MissingRate" \
    "a field of a type of another module without file|field 'Ceiling' of --fields has a type of the domain whose file src/$app_name.Domain/Taxation/Money.cs does not exist|--fields|Ceiling:Taxation.Money?"; do
    IFS='|' read -r -a fields <<< "$refusal"
    # The valid value of each option that the refusal does not give, and none for --name in the run without name.
    arguments=(--project "$project")
    for option in --module --name; do
      [[ " ${fields[*]:2} " == *" $option "* || ( "$option" == --name && "${fields[0]}" == "a run without name" ) ]] && continue
      case "$option" in
        --module) arguments+=(--module "$module") ;;
        --name) arguments+=(--name "$name") ;;
      esac
    done
    expect_item_refused hardslice-value-object "${fields[0]}" "${fields[1]}" "${arguments[@]}" "${fields[@]:2}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-value-object refused ${fields[0]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  echo "==> Generating the value object $name of module $module in $app_name with dotnet new hardslice-value-object"
  if ! value_object_output="$(new_item hardslice-value-object --project "$project" --module "$module" --name "$name")"; then
    printf '%s\n' "$value_object_output" >&2
    echo "error: dotnet new hardslice-value-object failed on the value object $name of module $module in $app_name." >&2
    exit 1
  fi
  for generated in "$source" "$tests"; do
    if [[ ! -f "$app/$generated" ]]; then
      printf '%s\n' "$value_object_output" >&2
      echo "error: dotnet new hardslice-value-object did not create $generated in $app_name." >&2
      exit 1
    fi
    if grep -q 'MyApp\|ModuleName\|ValueObjectName\|#if\|#else\|#endif' "$app/$generated"; then
      echo "error: $generated, generated in $app_name, keeps a placeholder or a condition of the template." >&2
      exit 1
    fi
    # PB-056: the template cites no type of the Bookings sample, which --no-sample leaves out.
    if [[ "$module$name" != *Booking* ]] && grep -qi 'booking' "$app/$generated"; then
      echo "error: $generated, generated in $app_name, mentions the Bookings sample." >&2
      exit 1
    fi
  done
  for expected in "Complete the value object $name of module $module:" \
    "1. Replace the TODO(hardslice): marker of $source with the rules of its values that their types do not say, each one throwing a DomainException, or remove it when they have none." \
    "2. Test it in $tests: give each field of a type of the domain a valid value where its TODO(hardslice): marker is, then add one test per rule that its constructor refuses, with Should.Throw<DomainException>, and one per rule that it computes." \
    "Built when the application starts, from its configuration or its reference data, it stops the application."; do
    if [[ "${value_object_output//Manual instructions: /}" != *"$expected"* ]]; then
      printf '%s\n' "$value_object_output" >&2
      echo "error: dotnet new hardslice-value-object did not print '$expected'." >&2
      exit 1
    fi
  done
  for expected in "$source|namespace $app_name.Domain.$module;" \
    "$source|public sealed record $name" \
    "$source|    public $name(decimal value)" \
    "$source|        Value = value;" \
    "$source|    public decimal Value { get; }" \
    "$tests|namespace $app_name.Tests.Domain.$module;" \
    "$tests|        value.Value.ShouldBe(ValidValue);" \
    "$tests|    private static decimal ValidValue => 1.5m;"; do
    if ! grep -Fxq -- "${expected#*|}" "$app/${expected%%|*}"; then
      cat "$app/${expected%%|*}" >&2
      echo "error: dotnet new hardslice-value-object did not write the line '${expected#*|}' in ${expected%%|*}." >&2
      exit 1
    fi
  done
  expect_item_refused hardslice-value-object "a value object that exists" "--name '$name' already exists in module '$module'" --project "$project" --module "$module" --name "$name"
  if [[ "$item_refused_status" != 105 ]]; then
    echo "error: dotnet new hardslice-value-object refused a value object that exists with exit $item_refused_status instead of 105." >&2
    exit 1
  fi

  echo "==> Checking that $app_name builds the value object $name without HardSlice diagnostic"
  if ! build_output="$(cd "$app" && dotnet build "$app_name.slnx" 2>&1)" || grep -Eq '(error|warning) HS[0-9]{3}' <<< "$build_output"; then
    printf '%s\n' "$build_output" >&2
    echo "error: $app_name does not build the value object $module/$name without HardSlice diagnostic." >&2
    exit 1
  fi
  echo "    $name and ${name}Tests build"

  # Its tests pass on the rule of the template: the check fails on the marker of that rule alone, once every other step passed.
  echo "==> Checking that the check of $app_name fails on the TODO(hardslice): marker of the rule of $name alone"
  marker="$source:$(grep -n 'TODO(hardslice): ' "$app/$source" | cut -d: -f1): $(grep -o '// TODO(hardslice): .*' "$app/$source")"
  status=0
  check_output="$(run_check check.sh 2>&1)" || status=$?
  check_output="$(strip_ansi <<< "$check_output")"
  if [[ "$status" != 1 || "$check_output" != *"error: 1 TODO(hardslice): marker is left in src/ and tests/: "* ]] ||
    [[ "$(grep -E '^(src|tests)/[^:]+:[0-9]+: ' <<< "$check_output")" != "$marker" ]] ||
    grep -Eq '^failed |(error|warning) HS[0-9]{3}' <<< "$check_output"; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/check.sh did not fail on the TODO(hardslice): marker of $source alone, with the code 1." >&2
    exit 1
  fi
  echo "    $marker"

  # The reference completion, as the instructions say: the values of the constructor, its rules, the rule it computes, and their tests.
  echo "==> Completing the value object $name with two counts and the rate computed from them, and their tests"
  {
    sed -n '1,/^public sealed record /p' "$app/$source"
    cat <<CODE
{
    public $name(int delivered, int total)
    {
        if (total <= 0)
            throw new DomainException("$name counts at least one trip.");
        if (delivered < 0 || delivered > total)
            throw new DomainException("$name delivers between none and all of its trips.");

        Delivered = delivered;
        Total = total;
    }

    public int Delivered { get; }

    public int Total { get; }

    // The share of the trips delivered, from 0 to 1.
    public decimal Rate => (decimal)Delivered / Total;
}
CODE
  } > "$work/value-object.cs"
  mv "$work/value-object.cs" "$app/$source"
  cat > "$app/$tests" <<CODE
using $app_name.Domain;
using $app_name.Domain.$module;

namespace $app_name.Tests.Domain.$module;

public sealed class ${name}Tests
{
    [Fact]
    public void Holds_its_counts_and_computes_their_rate()
    {
        var value = new $name(3, 4);

        value.Delivered.ShouldBe(3);
        value.Total.ShouldBe(4);
        value.Rate.ShouldBe(0.75m);
        value.ShouldBe(new $name(3, 4));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 4)]
    [InlineData(5, 4)]
    public void Refuses_counts_that_break_its_rules(int delivered, int total)
    {
        Should.Throw<DomainException>(() => new $name(delivered, total));
    }
}
CODE
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of the value object $module/$name leaves TODO(hardslice): markers." >&2
    exit 1
  fi

  echo "==> Checking that $app_name passes the check with the completed value object $name"
  bash "$app/scripts/check.sh"

  probe_value_object_fields "$module" "$name"
  probe_value_object_lists "$module" "$name"
  probe_value_object_samples "$module" "$name"

  rm "${app:?}/${source:?}" "${app:?}/${tests:?}"
}

# PB-114: --fields writes the values of the value object <name>Terms of module <module>, of each kind, beside the completed value
# object <name>, which it holds as a type of the domain: their parameters, properties and the rule of a required string, its test,
# and a valid value of each base type. The valid value of the field of a type of the domain is a TODO(hardslice): marker, so that
# only the tests of <name>Terms fail until the reference completion gives it one.
# PB-132: the value object <name>, which has its tests, is refused when missing, and the enumeration <name>Kind, written by hand
# beside it as add-aggregate says, is refused when it does not define the value, required or optional, each with its test.
# PB-158: beside them, the value object <name>Card generated with --stored, whose tests pass as generated.
probe_value_object_fields() {
  local module="$1"
  local held="$2"
  local name="${held}Terms"
  local kind="${held}Kind"
  local project="src/$app_name/$app_name.csproj"
  local source="src/$app_name.Domain/$module/$name.cs"
  local tests="tests/$app_name.Tests/Domain/$module/${name}Tests.cs"
  local enumeration="src/$app_name.Domain/$module/$kind.cs"
  local stored="${held}Card"
  local stored_source="src/$app_name.Domain/$module/$stored.cs"
  local stored_tests="tests/$app_name.Tests/Domain/$module/${stored}Tests.cs"
  local value_object_output
  local expected
  local check_output
  local status

  echo "==> Writing the enumeration $kind of module $module by hand, as add-aggregate says"
  cat > "$app/$enumeration" <<CODE
namespace $app_name.Domain.$module;

public enum $kind
{
    Daily = 1,
    Weekly = 2,
}
CODE

  echo "==> Generating the value object $name of module $module with --fields in $app_name"
  if ! value_object_output="$(new_item hardslice-value-object --project "$project" --module "$module" --name "$name" \
    --fields "Label:string,Note:string?,Count:int,Since:DateOnly,Event:Guid,Rate:$held,Kind:$kind,Period:$kind?")"; then
    printf '%s\n' "$value_object_output" >&2
    echo "error: dotnet new hardslice-value-object --fields failed on the value object $name of module $module in $app_name." >&2
    exit 1
  fi
  for expected in "$source|    public $name(string label, string? note, int count, DateOnly since, Guid @event, $held rate, $kind kind, $kind? period)" \
    "$source|        if (string.IsNullOrWhiteSpace(label))" \
    "$source|            throw new DomainException(\"Label cannot be blank.\");" \
    "$source|        if (rate is null)" \
    "$source|            throw new DomainException(\"Rate cannot be missing.\");" \
    "$source|        if (!Enum.IsDefined(kind))" \
    "$source|            throw new DomainException(\"Kind cannot be a value that $kind does not define.\");" \
    "$source|        if (period.HasValue && !Enum.IsDefined(period.Value))" \
    "$source|            throw new DomainException(\"Period cannot be a value that $kind does not define.\");" \
    "$source|        Event = @event;" \
    "$source|    public string? Note { get; }" \
    "$source|    public $held Rate { get; }" \
    "$source|    public $kind? Period { get; }" \
    "$tests|    public void Refuses_a_blank_Label()" \
    "$tests|        Should.Throw<DomainException>(() => Create(\" \", ValidNote, ValidCount, ValidSince, ValidEvent, ValidRate, ValidKind, ValidPeriod));" \
    "$tests|    public void Refuses_a_missing_Rate()" \
    "$tests|        Should.Throw<DomainException>(() => Create(ValidLabel, ValidNote, ValidCount, ValidSince, ValidEvent, null!, ValidKind, ValidPeriod));" \
    "$tests|    public void Refuses_an_undefined_Kind()" \
    "$tests|        Should.Throw<DomainException>(() => Create(ValidLabel, ValidNote, ValidCount, ValidSince, ValidEvent, ValidRate, ($kind)(-1), ValidPeriod));" \
    "$tests|    public void Refuses_an_undefined_Period()" \
    "$tests|        Should.Throw<DomainException>(() => Create(ValidLabel, ValidNote, ValidCount, ValidSince, ValidEvent, ValidRate, ValidKind, ($kind)(-1)));" \
    "$tests|        value.Rate.ShouldBe(ValidRate);" \
    "$tests|    private static DateOnly ValidSince => new DateOnly(2026, 11, 24);" \
    "$tests|        throw new NotImplementedException(\"TODO(hardslice): return a valid $held for Rate.\");" \
    "$tests|        throw new NotImplementedException(\"TODO(hardslice): return a valid $kind for Kind.\");" \
    "$tests|        throw new NotImplementedException(\"TODO(hardslice): return a valid $kind for Period.\");"; do
    if ! grep -Fxq -- "${expected#*|}" "$app/${expected%%|*}"; then
      cat "$app/${expected%%|*}" >&2
      echo "error: dotnet new hardslice-value-object --fields did not write the line '${expected#*|}' in ${expected%%|*}." >&2
      exit 1
    fi
  done
  if grep -q 'Refuses_a_blank_Note\|Refuses_a.*_Count\|Refuses_a.*_Since\|Refuses_a.*_Event' "$app/$tests"; then
    cat "$app/$tests" >&2
    echo "error: dotnet new hardslice-value-object --fields wrote a refusal test for a field without generated rule in $tests." >&2
    exit 1
  fi

  # PB-158 (Brenier 33): --stored, for a value object stored in the row of its entity, writes a private constructor for EF Core and a
  # factory method Of that trims each text, reads a blank optional text as none and checks the rules, and its tests go through Of.
  # Its tests pass as generated, beside those of $name, in the same runs of the check.
  echo "==> Generating the value object $stored of module $module with --stored in $app_name"
  if ! value_object_output="$(new_item hardslice-value-object --project "$project" --module "$module" --name "$stored" \
    --fields "Holder:string,Note:string?,Limit:int" --stored)"; then
    printf '%s\n' "$value_object_output" >&2
    echo "error: dotnet new hardslice-value-object --stored failed on the value object $stored of module $module in $app_name." >&2
    exit 1
  fi
  for expected in "$stored_source|    private $stored(string holder, string? note, int limit)" \
    "$stored_source|    public static $stored Of(string holder, string? note, int limit)" \
    "$stored_source|        if (string.IsNullOrWhiteSpace(holder))" \
    "$stored_source|        return new(holder.Trim(), string.IsNullOrWhiteSpace(note) ? null : note.Trim(), limit);" \
    "$stored_tests|    public void Of_trims_each_text_and_reads_a_blank_optional_text_as_none()" \
    "$stored_tests|        var value = Create(\$\" {ValidHolder} \", \" \", ValidLimit);" \
    "$stored_tests|        value.Note.ShouldBeNull();" \
    "$stored_tests|        $stored.Of(holder, note, limit);"; do
    if ! grep -Fxq -- "${expected#*|}" "$app/${expected%%|*}"; then
      cat "$app/${expected%%|*}" >&2
      echo "error: dotnet new hardslice-value-object --stored did not write the line '${expected#*|}' in ${expected%%|*}." >&2
      exit 1
    fi
  done
  if grep -q "public $stored(" "$app/$stored_source"; then
    echo "error: dotnet new hardslice-value-object --stored wrote a public constructor in $stored_source." >&2
    exit 1
  fi

  echo "==> Checking that the check of $app_name fails on the tests of $name alone, which wait for a valid $held and $kind"
  status=0
  check_output="$(run_check check.sh 2>&1)" || status=$?
  check_output="$(strip_ansi <<< "$check_output")"
  if [[ "$status" == 0 ]] || grep -Eq '(error|warning) (HS[0-9]{3}|CS[0-9]{4})' <<< "$check_output" ||
    ! grep -q "^failed .*\.${name}Tests\." <<< "$check_output" ||
    grep '^failed ' <<< "$check_output" | grep -vq "\.${name}Tests\."; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/check.sh did not fail on the tests of $name alone." >&2
    exit 1
  fi

  echo "==> Completing the value object $name: a valid $held and $kind, and no rule beyond the generated ones"
  sed -i '/TODO(hardslice): add the rules of the values/,+1d' "$app/$source" "$app/$stored_source"
  perl -0pi -e "s/=>\n        throw new NotImplementedException\(\"TODO\(hardslice\): return a valid $held for Rate\.\"\);/=> new $held(3, 4);/;
    s/=>\n        throw new NotImplementedException\(\"TODO\(hardslice\): return a valid $kind for Kind\.\"\);/=> $kind.Daily;/;
    s/=>\n        throw new NotImplementedException\(\"TODO\(hardslice\): return a valid $kind for Period\.\"\);/=> $kind.Weekly;/" "$app/$tests"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of the value object $module/$name leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  rm "${app:?}/${source:?}" "${app:?}/${tests:?}" "${app:?}/${enumeration:?}" "${app:?}/${stored_source:?}" "${app:?}/${stored_tests:?}"
}

# PB-121: --fields writes a list of a base type and of a type of the domain, and a type of the domain of another module, alone and
# in a list, in the value object LedgerSchedule of a module Ledger generated for it. It holds the completed value object <held> of
# module <module> through <module>.<held>, which writes the using of <module> once in the value object and in its tests. Each list
# is copied into a read-only list, refused when missing, and when it holds a missing value unless its elements take ? or cannot be
# missing, and compared element by element. The build has no HardSlice diagnostic, the check fails on the tests of LedgerSchedule
# alone until the reference completion gives each type of the domain a valid value, and its tests then pass, the equality of two
# values built from equal but distinct lists included. The module is removed afterwards.
probe_value_object_lists() {
  local module="$1"
  local held="$2"
  local other="Ledger"
  local name="LedgerSchedule"
  local project="src/$app_name/$app_name.csproj"
  local source="src/$app_name.Domain/$other/$name.cs"
  local tests="tests/$app_name.Tests/Domain/$other/${name}Tests.cs"
  local value_object_output
  local refusal
  local -a fields
  local expected
  local generated
  local check_output
  local status

  cp "$app_src/Program.cs" "$work/Program-lists.cs.backup"
  echo "==> Generating the module $other of $app_name, whose value object holds lists and a type of module $module"
  generate_module "$other"
  register_module "$module_output"

  echo "==> Checking that dotnet new hardslice-value-object refuses a list of an unknown type, a list followed by ?, and a malformed module in $app_name"
  for refusal in "a list of an unknown type|field 'Counts' of --fields has the type 'float[]'|Counts:float[]" \
    "a list followed by ?|field 'Counts' of --fields has the type 'int[]?'|Counts:int[]?" \
    "a list of an optional base type|field 'Counts' of --fields has the type 'int?[]'|Counts:int?[]" \
    "a module that is not PascalCase|field 'Rate' of --fields has the type 'ledger.$held'|Rate:ledger.$held" \
    "a type prefixed with two names|field 'Rate' of --fields has the type 'Ledger.$module.$held'|Rate:Ledger.$module.$held"; do
    IFS='|' read -r -a fields <<< "$refusal"
    expect_item_refused hardslice-value-object "${fields[0]}" "${fields[1]}" --project "$project" --module "$other" --name "$name" --fields "${fields[2]}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-value-object refused ${fields[0]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done
  if [[ "$(new_item hardslice-value-object --project "$project" --module "$other" --name "$name" --fields "Counts:int[]?" || true)" != *"A list is its type followed by [], such as Tiers:CreditRateTier[], without ? after it"*"such as Ceiling:Taxation.Money."* ]]; then
    echo "error: dotnet new hardslice-value-object did not name the form of a list and of a type of another module when it refused a type." >&2
    exit 1
  fi

  echo "==> Generating the value object $name of module $other with lists and the type $module.$held in $app_name"
  if ! value_object_output="$(new_item hardslice-value-object --project "$project" --module "$other" --name "$name" \
    --fields "Labels:string[],Counts:int[],Rates:$module.$held[],Rate:$module.$held,Steps:$module.$held?[]")"; then
    printf '%s\n' "$value_object_output" >&2
    echo "error: dotnet new hardslice-value-object --fields failed on the lists of the value object $name of module $other in $app_name." >&2
    exit 1
  fi
  for generated in "$source" "$tests"; do
    if grep -q 'MyApp\|ModuleName\|ValueObjectName\|FieldUsings\|FieldComparisons\|FieldHashes\|#if\|#else\|#endif' "$app/$generated"; then
      cat "$app/$generated" >&2
      echo "error: $generated, generated in $app_name, keeps a placeholder or a condition of the template." >&2
      exit 1
    fi
    if [[ "$(grep -c "^using $app_name\.Domain\.$module;\$" "$app/$generated")" != 1 ]] || grep -q "^using $app_name\.Domain\.$other;\$" "$app/$source"; then
      cat "$app/$generated" >&2
      echo "error: $generated does not take the using of module $module once, or the value object takes the using of its own module." >&2
      exit 1
    fi
  done
  for expected in "$source|    public $name(IEnumerable<string> labels, IEnumerable<int> counts, IEnumerable<$held> rates, $held rate, IEnumerable<$held?> steps)" \
    "$source|        if (labels.Contains(default!))" \
    "$source|            throw new DomainException(\"Counts cannot be missing.\");" \
    "$source|        if (rates is null)" \
    "$source|        if (rates.Contains(default!))" \
    "$source|            throw new DomainException(\"Rates cannot hold a missing value.\");" \
    "$source|            throw new DomainException(\"Steps cannot be missing.\");" \
    "$source|        Rates = rates.ToList().AsReadOnly();" \
    "$source|    public IReadOnlyList<$held> Rates { get; }" \
    "$source|    public $held Rate { get; }" \
    "$source|    public IReadOnlyList<$held?> Steps { get; }" \
    "$source|    public bool Equals($name? other) =>" \
    "$source|        && Rates.SequenceEqual(other.Rates)" \
    "$source|        && Equals(Rate, other.Rate)" \
    "$source|            throw new DomainException(\"Rate cannot be missing.\");" \
    "$source|        && Steps.SequenceEqual(other.Steps);" \
    "$source|        foreach (var item in Steps)" \
    "$tests|    public void Refuses_a_missing_Counts()" \
    "$tests|    public void Refuses_a_missing_value_in_Rates()" \
    "$tests|        Should.Throw<DomainException>(() => Create(ValidLabels, ValidCounts, [default!], ValidRate, ValidSteps));" \
    "$tests|        Should.Throw<DomainException>(() => Create(ValidLabels, ValidCounts, ValidRates, ValidRate, null!));" \
    "$tests|        Should.Throw<DomainException>(() => Create(ValidLabels, ValidCounts, ValidRates, null!, ValidSteps));" \
    "$tests|    private static string[] ValidLabels => [\"value\"];" \
    "$tests|    private static int[] ValidCounts => [1];" \
    "$tests|        throw new NotImplementedException(\"TODO(hardslice): return a valid list of $held for Rates.\");" \
    "$tests|        throw new NotImplementedException(\"TODO(hardslice): return a valid $held for Rate.\");"; do
    if ! grep -Fxq -- "${expected#*|}" "$app/${expected%%|*}"; then
      cat "$app/${expected%%|*}" >&2
      echo "error: dotnet new hardslice-value-object --fields did not write the line '${expected#*|}' in ${expected%%|*}." >&2
      exit 1
    fi
  done
  if grep -q 'counts\.Contains\|steps\.Contains' "$app/$source" || grep -q 'Refuses_a_missing_value_in_Counts\|Refuses_a_missing_value_in_Steps' "$app/$tests"; then
    cat "$app/$source" "$app/$tests" >&2
    echo "error: dotnet new hardslice-value-object refuses a missing value in a list whose elements cannot be missing or take ?." >&2
    exit 1
  fi

  echo "==> Checking that the check of $app_name fails on the tests of $name alone, which wait for valid values of $held"
  status=0
  check_output="$(run_check check.sh 2>&1)" || status=$?
  check_output="$(strip_ansi <<< "$check_output")"
  if [[ "$status" == 0 ]] || grep -Eq '(error|warning) (HS[0-9]{3}|CS[0-9]{4})' <<< "$check_output" ||
    ! grep -q "^failed .*\.${name}Tests\." <<< "$check_output" ||
    grep '^failed ' <<< "$check_output" | grep -vq "\.${name}Tests\."; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/check.sh did not fail on the tests of $name alone." >&2
    exit 1
  fi

  echo "==> Completing the value object $name: valid values of $held, and no rule beyond the generated ones"
  sed -i '/TODO(hardslice): add the rules of the values/,+1d' "$app/$source"
  perl -0pi -e "s/=>\n        throw new NotImplementedException\(\"TODO\(hardslice\): return a valid list of $held for Rates\.\"\);/=> [new $held(3, 4), new $held(1, 2)];/;
    s/=>\n        throw new NotImplementedException\(\"TODO\(hardslice\): return a valid $held for Rate\.\"\);/=> new $held(3, 4);/;
    s/=>\n        throw new NotImplementedException\(\"TODO\(hardslice\): return a valid list of $held\? for Steps\.\"\);/=> [new $held(3, 4), null];/" "$app/$tests"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of the value object $other/$name leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  rm "${app:?}/${source:?}" "${app:?}/${tests:?}"
  remove_module "$other"
  mv "$work/Program-lists.cs.backup" "$app_src/Program.cs"
}

# PB-133: --samples takes the valid value of each field of a type of the domain from a class of samples of the module, which the
# tests of its value objects that compose each other share. Two value objects of module <module> are generated with the same class
# <module>Samples: <held>Span, which holds the completed value object <held> alone and in a list, creates the class with one method
# per type of the domain, behind a TODO(hardslice): marker, and <held>Pair, which holds <held> and <held>Span, leaves the class as it
# is and prints the methods to add to it. The valid value of a base type does not change. A class of samples that is not PascalCase
# or that would hide a type in the tests of the module is refused with the code 105. Once the printed method is added, the build has
# no HardSlice diagnostic, and the check passes after the reference completion of the class. Everything is removed afterwards.
probe_value_object_samples() {
  local module="$1"
  local held="$2"
  local samples="${module}Samples"
  local span="${held}Span"
  local pair="${held}Pair"
  local project="src/$app_name/$app_name.csproj"
  local samples_file="tests/$app_name.Tests/Domain/$module/$samples.cs"
  local span_source="src/$app_name.Domain/$module/$span.cs"
  local span_tests="tests/$app_name.Tests/Domain/$module/${span}Tests.cs"
  local pair_source="src/$app_name.Domain/$module/$pair.cs"
  local pair_tests="tests/$app_name.Tests/Domain/$module/${pair}Tests.cs"
  local value_object_output
  local refusal
  local -a fields
  local expected
  local generated
  local build_output

  for generated in "$samples_file" "$span_source" "$pair_source"; do
    if [[ -e "$app/$generated" ]]; then
      echo "error: $app_name already holds $generated: the probe of hardslice-value-object --samples needs a free name." >&2
      exit 1
    fi
  done

  echo "==> Checking that dotnet new hardslice-value-object refuses a class of samples that is not PascalCase or that hides a type in the tests of module $module in $app_name"
  for refusal in "a class of samples that is not PascalCase|--samples 'module-samples' is not PascalCase: it names the class of the samples of the module|module-samples" \
    "a class of samples named as the value object|--samples '$span' is the name of the value object, of a type of module $module or of a class of tests|$span" \
    "a class of samples named as a type of the module|--samples '$held' is the name of the value object, of a type of module $module or of a class of tests|$held" \
    "a class of samples named as a class of tests|--samples '${samples}Tests' is the name of the value object, of a type of module $module or of a class of tests|${samples}Tests"; do
    IFS='|' read -r -a fields <<< "$refusal"
    expect_item_refused hardslice-value-object "${fields[0]}" "${fields[1]}" --project "$project" --module "$module" --name "$span" --fields "Rate:$held" --samples "${fields[2]}"
    if [[ "$item_refused_status" != 105 ]]; then
      echo "error: dotnet new hardslice-value-object refused ${fields[0]} with exit $item_refused_status instead of 105." >&2
      exit 1
    fi
  done

  echo "==> Generating the value object $span of module $module with --samples $samples, which creates the class in $app_name"
  if ! value_object_output="$(new_item hardslice-value-object --project "$project" --module "$module" --name "$span" \
    --fields "Label:string,Rate:$held,Rates:$held[],Since:DateOnly" --samples "$samples")"; then
    printf '%s\n' "$value_object_output" >&2
    echo "error: dotnet new hardslice-value-object --samples failed on the value object $span of module $module in $app_name." >&2
    exit 1
  fi
  for generated in "$span_source" "$span_tests" "$samples_file"; do
    if [[ ! -f "$app/$generated" ]]; then
      printf '%s\n' "$value_object_output" >&2
      echo "error: dotnet new hardslice-value-object --samples did not create $generated in $app_name." >&2
      exit 1
    fi
    if grep -q 'MyApp\|ModuleName\|ValueObjectName\|SamplesClassName\|SampleMethods\|FieldValuesFromSamples\|FieldUsings\|#if\|#else\|#endif' "$app/$generated"; then
      cat "$app/$generated" >&2
      echo "error: $generated, generated in $app_name, keeps a placeholder or a condition of the template." >&2
      exit 1
    fi
  done
  if [[ "${value_object_output//Manual instructions: /}" != *"2. Test it in $span_tests: the valid value of each field of a type of the domain calls the method named after its type in $samples, created in $samples_file. Replace the TODO(hardslice): marker of each of its methods"* ]]; then
    printf '%s\n' "$value_object_output" >&2
    echo "error: dotnet new hardslice-value-object --samples did not say that it created the class $samples." >&2
    exit 1
  fi
  for expected in "$span_tests|    private static string ValidLabel => \"value\";" \
    "$span_tests|    private static $held ValidRate => $samples.$held();" \
    "$span_tests|    private static $held[] ValidRates => [$samples.$held()];" \
    "$span_tests|    private static DateOnly ValidSince => new DateOnly(2026, 11, 24);" \
    "$span_tests|    public void Refuses_a_missing_Rate()" \
    "$samples_file|using $app_name.Domain.$module;" \
    "$samples_file|namespace $app_name.Tests.Domain.$module;" \
    "$samples_file|internal static class $samples" \
    "$samples_file|    public static $held $held() =>" \
    "$samples_file|        throw new NotImplementedException(\"TODO(hardslice): return a valid $held that agrees with the other samples.\");"; do
    if ! grep -Fxq -- "${expected#*|}" "$app/${expected%%|*}"; then
      cat "$app/${expected%%|*}" >&2
      echo "error: dotnet new hardslice-value-object --samples did not write the line '${expected#*|}' in ${expected%%|*}." >&2
      exit 1
    fi
  done
  if [[ "$(grep -c "^    public static " "$app/$samples_file")" != 1 ]] || grep -q 'TODO(hardslice): return a valid' "$app/$span_tests"; then
    cat "$app/$samples_file" "$app/$span_tests" >&2
    echo "error: $samples does not hold one method for $held alone, or the tests of $span keep a marker of a valid value." >&2
    exit 1
  fi

  echo "==> Generating the value object $pair of module $module with the class $samples that exists in $app_name"
  cp "$app/$samples_file" "$work/samples.cs.before"
  if ! value_object_output="$(new_item hardslice-value-object --project "$project" --module "$module" --name "$pair" \
    --fields "First:$held,Second:$span?,Count:int" --samples "$samples")"; then
    printf '%s\n' "$value_object_output" >&2
    echo "error: dotnet new hardslice-value-object --samples failed on the value object $pair of module $module in $app_name." >&2
    exit 1
  fi
  if ! cmp -s "$work/samples.cs.before" "$app/$samples_file"; then
    diff "$work/samples.cs.before" "$app/$samples_file" >&2 || true
    echo "error: dotnet new hardslice-value-object --samples changed the class $samples that existed." >&2
    exit 1
  fi
  rm "${work:?}/samples.cs.before"
  if [[ "${value_object_output//Manual instructions: /}" != *"2. Test it in $pair_tests: the valid value of each field of a type of the domain calls the method named after its type in $samples. Add to $samples_file those that it lacks among public static $held $held(), public static $span $span(), each returning a valid value that agrees with the others"* ]]; then
    printf '%s\n' "$value_object_output" >&2
    echo "error: dotnet new hardslice-value-object --samples did not print the methods to add to the class $samples." >&2
    exit 1
  fi
  for expected in "$pair_tests|    private static $held ValidFirst => $samples.$held();" \
    "$pair_tests|    private static $span? ValidSecond => $samples.$span();" \
    "$pair_tests|    private static int ValidCount => 1;"; do
    if ! grep -Fxq -- "${expected#*|}" "$app/${expected%%|*}"; then
      cat "$app/${expected%%|*}" >&2
      echo "error: dotnet new hardslice-value-object --samples did not write the line '${expected#*|}' in ${expected%%|*}." >&2
      exit 1
    fi
  done

  echo "==> Adding the printed method $span() to $samples, and checking that $app_name builds without HardSlice diagnostic"
  perl -0pi -e "s/\n\}\n\z/\n\n    public static $span $span() =>\n        throw new NotImplementedException(\"TODO(hardslice): return a valid $span that agrees with the other samples.\");\n}\n/" "$app/$samples_file"
  if ! build_output="$(cd "$app" && dotnet build "$app_name.slnx" 2>&1)" || grep -Eq '(error|warning) HS[0-9]{3}' <<< "$build_output"; then
    printf '%s\n' "$build_output" >&2
    echo "error: $app_name does not build the value objects $span and $pair and the class $samples without HardSlice diagnostic." >&2
    exit 1
  fi
  echo "    $span, $pair and $samples build"

  # The reference completion: samples that agree, the span built from the rate, and no rule beyond the generated ones.
  echo "==> Completing the class $samples and the value objects $span and $pair, and checking that $app_name passes the check"
  cat > "$app/$samples_file" <<CODE
using $app_name.Domain.$module;

namespace $app_name.Tests.Domain.$module;

// The samples of the tests of $module: three trips delivered of four, and the span of that rate since November 24, 2026.
internal static class $samples
{
    public static $held $held() => new(3, 4);

    public static $span $span() => new("label", $held(), [$held(), new $held(1, 2)], new DateOnly(2026, 11, 24));
}
CODE
  sed -i '/TODO(hardslice): add the rules of the values/,+1d' "$app/$span_source" "$app/$pair_source"
  if grep -l 'TODO(hardslice):' "$app/$samples_file" "$app/$span_source" "$app/$span_tests" "$app/$pair_source" "$app/$pair_tests"; then
    echo "error: the reference completion of the class $samples leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  rm "${app:?}/${samples_file:?}" "${app:?}/${span_source:?}" "${app:?}/${span_tests:?}" "${app:?}/${pair_source:?}" "${app:?}/${pair_tests:?}"
}

# PB-085: the example of "Mapping private fields" in the add-aggregate skill of the generated solution, applied as it is written
# to an aggregate Trip of module <module> generated by dotnet new hardslice-aggregate: its value object, the members of the
# aggregate and the lines of its mapping. Its migration stores each private field in its own column, the check passes, and an
# integration test reads the stops of a saved trip back through the fields. Everything is removed afterwards.
probe_private_fields() {
  local module="$1"
  local skill="$app/.claude/skills/add-aggregate/SKILL.md"
  local migrations="$app_src/Shared/Persistence/Migrations"
  local aggregate="$app/src/$app_name.Domain/$module/Trip.cs"
  local configuration="$app_src/Features/$module/TripConfiguration.cs"
  local value_object="$app/src/$app_name.Domain/$module/TripStop.cs"
  local integration_test="$app/tests/$app_name.IntegrationTests/Features/$module/TripConfigurationTests.cs"
  local unit_test="$app/tests/$app_name.Tests/Domain/$module/TripTests.cs"
  local blocks
  local migration_file
  local expected
  local generated

  echo "==> Applying the example of \"Mapping private fields\" of add-aggregate to the aggregate $module/Trip of $app_name"
  rm -f "$work"/private-fields-*.cs
  awk -v out="$work/private-fields-" '
    /^## / { section = ($0 == "## Mapping private fields") }
    section && /^```csharp$/ { block++; inside = 1; next }
    inside && /^```$/ { inside = 0; next }
    inside { print > (out block ".cs") }
  ' "$skill"
  blocks="$(find "$work" -maxdepth 1 -name 'private-fields-*.cs' | wc -l)"
  if [[ "$blocks" != 3 ]] ||
    [[ "$(head -n 1 "$work/private-fields-1.cs")" != "// src/$app_name.Domain/<Module>/TripStop.cs" ]] ||
    [[ "$(head -n 1 "$work/private-fields-2.cs")" != "// src/$app_name.Domain/<Module>/Trip.cs, members added to the generated aggregate" ]] ||
    [[ "$(head -n 1 "$work/private-fields-3.cs")" != "// src/$app_name/Features/<Module>/TripConfiguration.cs, lines added to Configure" ]]; then
    sed -n '/^## Mapping private fields$/,/^## Never$/p' "$skill" >&2
    echo "error: \"Mapping private fields\" of add-aggregate in $app_name does not hold the value object TripStop, the members of Trip and the lines of TripConfiguration, in that order ($blocks C# blocks)." >&2
    exit 1
  fi

  [[ ! -d "$migrations" ]] || cp -r "$migrations" "$work/private-fields-migrations.backup"
  generate_aggregate "$module" Trip
  sed "s/<Module>/$module/g" "$work/private-fields-1.cs" > "$value_object"
  {
    sed '$d' "$aggregate"
    echo
    tail -n +2 "$work/private-fields-2.cs" | sed 's/^\(.\)/    \1/'
    echo '}'
  } > "$work/Trip.cs"
  mv "$work/Trip.cs" "$aggregate"
  if ! grep -Fxq '        builder.Ignore(aggregate => aggregate.DomainEvents);' "$configuration"; then
    echo "error: the mapping of $module/Trip generated in $app_name does not ignore the domain events of the aggregate." >&2
    exit 1
  fi
  tail -n +2 "$work/private-fields-3.cs" | sed 's/^\(.\)/        \1/' > "$work/private-fields-mapping.cs"
  awk -v mapping="$work/private-fields-mapping.cs" '
    $0 == "        builder.Ignore(aggregate => aggregate.DomainEvents);" { while ((getline line < mapping) > 0) print line; print "" }
    { print }
  ' "$configuration" > "$work/TripConfiguration.cs"
  mv "$work/TripConfiguration.cs" "$configuration"
  sed '/^        Assert\.Fail("TODO(hardslice): /,/Should\.Throw<DomainException>\.");$/d' "$unit_test" > "$work/test.cs"
  mv "$work/test.cs" "$unit_test"
  cat > "$integration_test" <<EOF
using Microsoft.EntityFrameworkCore;
using $app_name.Domain.$module;

namespace $app_name.IntegrationTests.Features.$module;

public sealed class TripConfigurationTests(PostgresDatabase database)
{
    [Fact]
    public async Task Reads_back_the_stops_that_the_private_fields_of_a_trip_store()
    {
        var trip = Trip.Create();
        trip.Plan([new TripStop("A", 0), new TripStop("B", 12)], new DateTimeOffset(2099, 11, 2, 9, 0, 0, TimeSpan.Zero));
        await using (var db = database.CreateDbContext())
        {
            db.Set<Trip>().Add(trip);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var reader = database.CreateDbContext();
        var stored = await reader.Set<Trip>().AsNoTracking().SingleAsync(candidate => candidate.Id == trip.Id, TestContext.Current.CancellationToken);

        stored.Stops.ShouldBe(new[] { new TripStop("A", 0), new TripStop("B", 12) });
        stored.IsPlanned.ShouldBeTrue();
    }
}
EOF

  echo "==> Checking that the migration of $module/Trip stores each private field in its own column, and that $app_name passes the check"
  (
    cd "$app"
    dotnet tool restore > /dev/null
    dotnet ef migrations add AddTrips --project "src/$app_name" --output-dir Shared/Persistence/Migrations
  )
  migration_file="$(find "$migrations" -name '*_AddTrips.cs' -not -name '*.Designer.cs')"
  for expected in 'StopIds = table.Column<string[]>(type: "text[]", nullable: false)' \
    'Minutes = table.Column<int[]>(type: "integer[]", nullable: false)' \
    'PlannedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)'; do
    if ! grep -Fq -- "$expected" "$migration_file"; then
      cat "$migration_file" >&2
      echo "error: the migration of $module/Trip does not hold '$expected'." >&2
      exit 1
    fi
  done
  if grep -Eq '"(Stops|IsPlanned|_stopIds|_minutes|_plannedAt)"' "$migration_file"; then
    cat "$migration_file" >&2
    echo "error: the migration of $module/Trip maps a public view of the aggregate, or names a column after a private field." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"
  echo "    Trip: StopIds text[], Minutes integer[] and PlannedAt from private fields, read back through Stops"

  while read -r generated; do
    rm "${app:?}/${generated:?}"
  done < <(aggregate_files "$module" Trip)
  rm "$value_object"
  rm -r "${migrations:?}"
  [[ ! -d "$work/private-fields-migrations.backup" ]] || mv "$work/private-fields-migrations.backup" "$migrations"
}

# PB-087: the concurrency token that dotnet new hardslice-aggregate maps on xmin, on an aggregate Inventory of module <module>
# with a child entity InventoryItem held in its collection, both given a state as the add-aggregate skill says. Two commands
# that change the same inventory at the same time, through its root, by adding a child or by changing a child only, commit
# once, and the second answers a ConflictException (409): AppDbContext saves the root of a changed child, so that its xmin is
# checked. A root Shelf without a column of its own, whose child ShelfSlot changes, is refused with the fix. The migration
# records both tokens in the model and creates no column. Everything is removed afterwards.
probe_aggregate_concurrency() {
  local module="$1"
  local migrations="$app_src/Shared/Persistence/Migrations"
  local domain="$app/src/$app_name.Domain/$module"
  local integration_test="$app/tests/$app_name.IntegrationTests/Features/$module/InventoryConfigurationTests.cs"
  local migration_file
  local created_folder=""
  local generated

  [[ ! -d "$migrations" ]] || cp -r "$migrations" "$work/concurrency-migrations.backup"
  # A module without slice has no integration test folder yet: the generation of Inventory creates it.
  [[ -d "$(dirname "$integration_test")" ]] || created_folder="$(dirname "$integration_test")"

  echo "==> Generating the aggregates $module/Inventory and $module/Shelf of $app_name, each with a child entity held in its collection"
  generate_aggregate "$module" Inventory --table Inventories
  generate_entity "$module" Inventory InventoryItem
  generate_aggregate "$module" Shelf --table Shelves
  generate_entity "$module" Shelf ShelfSlot

  # The state of each root and child, and the methods of the root that change its children, as add-aggregate says.
  CHILD=InventoryItem MEMBERS='    private readonly List<InventoryItem> _inventoryItems = [];

    public IReadOnlyList<InventoryItem> InventoryItems => _inventoryItems.AsReadOnly();

    public string Label { get; private set; } = string.Empty;

    public void Relabel(string label) => Label = label;

    public void Stock(int quantity)
    {
        if (_inventoryItems.Count > 0)
            throw new ConflictException("An inventory holds one item.");
        _inventoryItems.Add(InventoryItem.Create(quantity));
    }

    public void Recount(int quantity) => _inventoryItems[0].Recount(quantity);' \
    awk '{ print } /^    private readonly List<IDomainEvent> _domainEvents = \[\];$/ { print ""; print ENVIRON["MEMBERS"] }' \
    "$domain/Inventory.cs" > "$work/Inventory.cs"
  mv "$work/Inventory.cs" "$domain/Inventory.cs"
  MEMBERS='    private readonly List<ShelfSlot> _shelfSlots = [];

    public IReadOnlyList<ShelfSlot> ShelfSlots => _shelfSlots.AsReadOnly();

    public void Fill() => _shelfSlots.Add(ShelfSlot.Create());' \
    awk '{ print } /^    private readonly List<IDomainEvent> _domainEvents = \[\];$/ { print ""; print ENVIRON["MEMBERS"] }' \
    "$domain/Shelf.cs" > "$work/Shelf.cs"
  mv "$work/Shelf.cs" "$domain/Shelf.cs"
  sed -e 's/^    public static InventoryItem Create() => new(InventoryItemId.New());$/    public static InventoryItem Create(int quantity) => new(InventoryItemId.New()) { Quantity = quantity };\
\
    public int Quantity { get; private set; }\
\
    public void Recount(int quantity) => Quantity = quantity;/' "$domain/InventoryItem.cs" > "$work/InventoryItem.cs"
  mv "$work/InventoryItem.cs" "$domain/InventoryItem.cs"
  if ! grep -Fq 'public void Recount(int quantity) => Quantity = quantity;' "$domain/InventoryItem.cs" ||
    ! grep -Fq 'public void Recount(int quantity) => _inventoryItems[0].Recount(quantity);' "$domain/Inventory.cs" ||
    ! grep -Fq 'public void Fill() => _shelfSlots.Add(ShelfSlot.Create());' "$domain/Shelf.cs"; then
    echo "error: the generated Inventory, InventoryItem or Shelf of $app_name has no place for the state the probe gives it." >&2
    exit 1
  fi
  for generated in Inventory InventoryItem Shelf ShelfSlot; do
    sed '/^        Assert\.Fail("TODO(hardslice): /,/");$/d' "$app/tests/$app_name.Tests/Domain/$module/${generated}Tests.cs" > "$work/test.cs"
    mv "$work/test.cs" "$app/tests/$app_name.Tests/Domain/$module/${generated}Tests.cs"
  done
  sed -i 's/InventoryItem\.Create()/InventoryItem.Create(1)/g' "$app/tests/$app_name.Tests/Domain/$module/InventoryItemTests.cs"

  # The races replace the test of the model that dotnet new hardslice-aggregate generates for Inventory: ShelfConfigurationTests keeps it.
  cat > "$integration_test" <<EOF
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using $app_name.Domain;
using $app_name.Domain.$module;
using $app_name.Shared.Messaging;
using $app_name.Shared.Persistence;

namespace $app_name.IntegrationTests.Features.$module;

// Two commands that load the same inventory, wait until both have loaded it, then change it and commit.
public sealed class InventoryConfigurationTests(PostgresDatabase database)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Answers_409_to_the_second_of_two_concurrent_changes_of_the_root()
    {
        var id = await StoreAsync(stocked: false);

        await RaceAsync(id, inventory => inventory.Relabel(Guid.NewGuid().ToString()));
    }

    [Fact]
    public async Task Answers_409_to_the_second_of_two_concurrent_additions_of_a_child()
    {
        var id = await StoreAsync(stocked: false);

        await RaceAsync(id, inventory => inventory.Stock(3));

        await using var db = database.CreateDbContext();
        (await db.Set<Inventory>().AsNoTracking().Where(inventory => inventory.Id == id).SelectMany(inventory => inventory.InventoryItems)
            .CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task Answers_409_to_the_second_of_two_concurrent_changes_of_a_child_only()
    {
        var id = await StoreAsync(stocked: true);

        await RaceAsync(id, inventory => inventory.Recount(inventory.InventoryItems[0].Quantity + 1));

        await using var db = database.CreateDbContext();
        (await db.Set<Inventory>().AsNoTracking().Where(inventory => inventory.Id == id).SelectMany(inventory => inventory.InventoryItems)
            .Select(item => item.Quantity).SingleAsync(TestContext.Current.CancellationToken)).ShouldBe(2);
    }

    [Fact]
    public async Task Refuses_to_save_a_changed_child_of_a_root_without_a_column_to_update()
    {
        var shelf = Shelf.Create();
        await using (var db = database.CreateDbContext())
        {
            db.Set<Shelf>().Add(shelf);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var changing = database.CreateDbContext();
        var stored = await changing.Set<Shelf>().Include(candidate => candidate.ShelfSlots)
            .SingleAsync(candidate => candidate.Id == shelf.Id, TestContext.Current.CancellationToken);
        stored.Fill();

        var exception = await Should.ThrowAsync<InvalidOperationException>(() => changing.SaveChangesAsync(TestContext.Current.CancellationToken));
        exception.Message.ShouldStartWith("The children of the aggregate Shelf changed, but its mapping has no column besides its key and its concurrency token");
    }

    [Fact]
    public async Task Creates_no_column_for_the_concurrency_token()
    {
        await using var db = database.CreateDbContext();

        (await db.Database
            .SqlQuery<int>(\$"SELECT count(*)::int AS \"Value\" FROM information_schema.columns WHERE table_name IN ('Inventories', 'Shelves') AND column_name IN ('xmin', 'Version')")
            .SingleAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    private async Task<InventoryId> StoreAsync(bool stocked)
    {
        var inventory = Inventory.Create();
        if (stocked)
            inventory.Stock(1);
        await using var db = database.CreateDbContext();
        db.Set<Inventory>().Add(inventory);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return inventory.Id;
    }

    private async Task RaceAsync(InventoryId id, Action<Inventory> change)
    {
        await using var factory = new AppFactory(database);
        await using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services
            .AddScoped<IRequestHandler<ChangeInventory, bool>, ChangeInventoryHandler>()));
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var commands = new[]
        {
            new ChangeInventory(id, change, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously), release.Task),
            new ChangeInventory(id, change, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously), release.Task),
        };

        var outcomes = commands.Select(command => OutcomeAsync(app.Services, command)).ToArray();
        await Task.WhenAll(commands.Select(command => command.Loaded.Task)).WaitAsync(Timeout, TestContext.Current.CancellationToken);
        release.SetResult();
        var exceptions = await Task.WhenAll(outcomes).WaitAsync(Timeout, TestContext.Current.CancellationToken);

        exceptions.Count(exception => exception is null).ShouldBe(1);
        exceptions.OfType<ConflictException>().ShouldHaveSingleItem();
    }

    // Each command in a scope of its own, as two concurrent requests: null when it commits, its exception otherwise.
    private static async Task<Exception?> OutcomeAsync(IServiceProvider services, ChangeInventory command)
    {
        await using var scope = services.CreateAsyncScope();
        try
        {
            await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, TestContext.Current.CancellationToken);
            return null;
        }
        catch (Exception exception)
        {
            command.Loaded.TrySetResult();
            return exception;
        }
    }

    public sealed record ChangeInventory(InventoryId Id, Action<Inventory> Change, TaskCompletionSource Loaded, Task Release) : ICommand<bool>;

    private sealed class ChangeInventoryHandler(AppDbContext db) : IRequestHandler<ChangeInventory, bool>
    {
        public async Task<bool> Handle(ChangeInventory command, CancellationToken cancellationToken)
        {
            var inventory = await db.Set<Inventory>().Include(candidate => candidate.InventoryItems)
                .SingleAsync(candidate => candidate.Id == command.Id, cancellationToken);
            command.Loaded.SetResult();
            await command.Release.WaitAsync(cancellationToken);
            command.Change(inventory);
            return true;
        }
    }
}
EOF

  echo "==> Checking that the migration of $module/Inventory and $module/Shelf records both concurrency tokens, and that $app_name passes the check"
  (
    cd "$app"
    dotnet tool restore > /dev/null
    dotnet ef migrations add AddInventories --project "src/$app_name" --output-dir Shared/Persistence/Migrations
  )
  migration_file="$(find "$migrations" -name '*_AddInventories.cs' -not -name '*.Designer.cs')"
  if [[ "$(grep -Fc 'xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)' "$migration_file")" != 2 ]] ||
    grep -Eq '"(xmin|Version)"' "$migration_file"; then
    cat "$migration_file" >&2
    echo "error: the migration of $module/Inventory and $module/Shelf does not record the token of each root on xmin only." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"
  echo "    Inventory: a second concurrent change of the root, an added child or a changed child answers 409; Shelf refused without a column"

  while read -r generated; do
    rm "${app:?}/${generated:?}"
  done < <(aggregate_files "$module" Inventory; aggregate_files "$module" Shelf; entity_files "$module" InventoryItem; entity_files "$module" ShelfSlot)
  rm "$app_src/Features/$module/InventoryIdConverter.cs" "$app_src/Features/$module/ShelfIdConverter.cs"
  [[ -z "$created_folder" ]] || rmdir "$created_folder"
  rm -r "${migrations:?}"
  [[ ! -d "$work/concurrency-migrations.backup" ]] || mv "$work/concurrency-migrations.backup" "$migrations"
}

# The files that dotnet new hardslice-event creates for the event <name> of module <module>, then, with <reaction>
# '<module>/<slice>', for its reaction slice: the handler and its integration tests.
event_files() {
  local module="$1"
  local name="$2"
  local reaction="${3:-}"
  printf '%s\n' "src/$app_name.Domain/$module/Events/$name.cs"
  [[ -z "$reaction" ]] || printf '%s\n' "src/$app_name/Features/$reaction/${reaction#*/}.cs" \
    "tests/$app_name.IntegrationTests/Features/$reaction/${reaction#*/}Tests.cs"
}

# Generates the event <module>/<name> with the remaining options, checks that its files exist, those of its reaction when
# --reaction is given and none otherwise, and leaves the printed instructions in $event_output.
generate_event() {
  local module="$1"
  local name="$2"
  shift 2
  local reaction=""
  local option
  local generated

  for option in "$@"; do
    [[ "$reaction" != next ]] || reaction="$option"
    [[ "$option" != --reaction ]] || reaction=next
  done
  if ! event_output="$(new_item hardslice-event --project "src/$app_name/$app_name.csproj" --module "$module" --name "$name" "$@")"; then
    printf '%s\n' "$event_output" >&2
    echo "error: dotnet new hardslice-event failed on the event $module/$name of $app_name." >&2
    exit 1
  fi
  while read -r generated; do
    if [[ ! -f "$app/$generated" ]]; then
      printf '%s\n' "$event_output" >&2
      echo "error: dotnet new hardslice-event did not create $generated in $app_name." >&2
      exit 1
    fi
    # DomainEventName and the EventName of an after-commit registration are no placeholder.
    if grep -Pq 'MyApp|ModuleName|(?<!Domain)(?<!\.)EventName|ReactionModule|ReactionSlice|ReactionArgument|StableName' "$app/$generated"; then
      echo "error: $generated, generated in $app_name, keeps a placeholder of the template." >&2
      exit 1
    fi
  done < <(event_files "$module" "$name" "$reaction")
  if [[ -z "$reaction" ]] && grep -rl "IDomainEventHandler<$name>" "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: dotnet new hardslice-event created a reaction to $name in $app_name without --reaction." >&2
    exit 1
  fi
}

# Completes the reaction <module>/<slice> as a reference: its handler adds through AppDbContext the aggregate <aggregate> of module
# <aggregate-module> that <create> creates, and its test reads it back from PostgreSQL. No marker remains in them.
complete_reaction() {
  local reaction="$1"
  local aggregate_module="$2"
  local aggregate="$3"
  local create="$4"
  local slice="$app_src/Features/$reaction/${reaction#*/}.cs"
  local test_file="$app/tests/$app_name.IntegrationTests/Features/$reaction/${reaction#*/}Tests.cs"

  {
    printf 'using %s.Domain.%s;\nusing %s.Shared.Persistence;\n' "$app_name" "$aggregate_module" "$app_name"
    CREATE="$create" AGGREGATE="$aggregate" awk '
      /^internal sealed class [A-Za-z0-9]+Handler : IDomainEventHandler</ { sub(/Handler : /, "Handler(AppDbContext db) : ") }
      /^    public Task Handle\(.*\) =>$/ {
        sub(/ =>$/, "")
        print
        print "    {"
        print "        db.Set<" ENVIRON["AGGREGATE"] ">().Add(" ENVIRON["CREATE"] ");"
        print "        return Task.CompletedTask;"
        print "    }"
        skipping = 1
        next
      }
      skipping { if ($0 ~ /HTTP call\."\);$/) skipping = 0; next }
      { print }' "$slice"
  } > "$work/slice.cs"
  mv "$work/slice.cs" "$slice"
  # A reaction generated with --reaction-only builds its event in a helper: the reference completion builds it with a new Guid.
  {
    printf 'using Microsoft.EntityFrameworkCore;\nusing %s.Domain.%s;\n' "$app_name" "$aggregate_module"
    AGGREGATE="$aggregate" awk '
      /^    private static [A-Za-z0-9]+ Build[A-Za-z0-9]+\(\) =>$/ { event = $3; print; building = 1; next }
      building { if ($0 ~ /"\);$/) { print "        new " event "(Guid.NewGuid());"; building = 0 } next }
      /^        Assert\.Fail\("TODO\(hardslice\): / {
        print "        var added = db.ChangeTracker.Entries<" ENVIRON["AGGREGATE"] ">().ShouldHaveSingleItem().Entity;"
        print "        await using var stored = database.CreateDbContext();"
        print "        (await stored.Set<" ENVIRON["AGGREGATE"] ">().AnyAsync(aggregate => aggregate.Id == added.Id, TestContext.Current.CancellationToken)).ShouldBeTrue();"
        next
      }
      { print }' "$test_file"
  } > "$work/test.cs"
  mv "$work/test.cs" "$test_file"
}

# Generates domain events of module <module> through every path of dotnet new hardslice-event: refusals, the event <event> alone,
# a name that HS019 does not read as a past fact, then the reaction of <event> in <module>, added with --reaction-only to the
# event once changed by hand, and the event <other-event> with its reaction in the module <other-module>, which it generates and registers in
# Program.cs. Then a forgotten registration, the TODO(hardslice): tests, and the reference completion, in which each reaction
# adds an aggregate <aggregate> of <module> created by <create>. The module file and Program.cs are restored, the events, the
# reactions and <other-module> removed at the end.
probe_event_template() {
  local module="$1"
  local event="$2"
  local other_event="$3"
  local other_module="$4"
  local aggregate="$5"
  local create="$6"
  local project="src/$app_name/$app_name.csproj"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local events="$app/src/$app_name.Domain/$module/Events"
  local events_existed=false
  local reaction="$module/RecordOn$event"
  local other_reaction="$other_module/PrepareOn$other_event"
  local command_name="Rename$aggregate"
  local reaction_output
  local test_output
  local expected
  local generated

  [[ ! -d "$events" ]] || events_existed=true
  cp "$module_file" "$work/module.backup"
  cp "$app_src/Program.cs" "$work/Program-event.backup"

  echo "==> Checking that dotnet new hardslice-event refuses an unreadable application, an invalid name, module or reaction, and a missing module in $app_name"
  expect_item_refused hardslice-event "a run without the web project" "with --project src/<App>/<App>.csproj" --module "$module" --name "$event"
  expect_item_refused hardslice-event "a run without name" "--name is required" --project "$project" --module "$module"
  expect_item_refused hardslice-event "a name that is not PascalCase" "--name 'room-renamed' is not PascalCase" --project "$project" --module "$module" --name room-renamed
  expect_item_refused hardslice-event "a run without module" "Missing mandatory option(s) for the template 'HardSlice domain event': '--module'." --project "$project" --name "$event"
  expect_item_refused hardslice-event "a module that is not PascalCase" "--module 'payments' is not PascalCase" --project "$project" --module payments --name "$event"
  expect_item_refused hardslice-event "a module that does not exist" "module 'Payments' does not exist: src/$app_name/Features/Payments/PaymentsModule.cs was not found. Create the module first with dotnet new hardslice-module --project src/$app_name/$app_name.csproj --name Payments, then add the event" --project "$project" --module Payments --name "$event"
  expect_item_refused hardslice-event "a reaction that is not <Module>/<Slice>" "--reaction 'RecordOn$event' is not <Module>/<Slice> in PascalCase" --project "$project" --module "$module" --name "$event" --reaction "RecordOn$event"
  expect_item_refused hardslice-event "a reaction with the Handler suffix" "--reaction '${reaction}Handler' ends with Handler" --project "$project" --module "$module" --name "$event" --reaction "${reaction}Handler"
  expect_item_refused hardslice-event "a reaction named as its event" "--reaction '$module/$event' is named as the event: its namespace would hide the event $event" --project "$project" --module "$module" --name "$event" --reaction "$module/$event"
  expect_item_refused hardslice-event "--reaction-only without reaction" "--reaction-only creates the reaction slice alone: pass it with --reaction <Module>/<Slice>" --project "$project" --module "$module" --name "$event" --reaction-only
  expect_item_refused hardslice-event "a reaction in a module that does not exist" "module 'Payments' of --reaction does not exist: src/$app_name/Features/Payments/PaymentsModule.cs was not found. Create the module first with dotnet new hardslice-module --project src/$app_name/$app_name.csproj --name Payments, then add the reaction" --project "$project" --module "$module" --name "$event" --reaction "Payments/RecordOn$event"

  echo "==> Generating the event $module/$event of $app_name alone with dotnet new hardslice-event"
  generate_event "$module" "$event"
  for expected in "Raise $event from the aggregate of module $module that records the fact:" \
    "_domainEvents.Add(new $event(...));"; do
    if ! grep -Fxq -- "$expected" <<< "${event_output//Manual instructions: /}"; then
      printf '%s\n' "$event_output" >&2
      echo "error: dotnet new hardslice-event did not print the line '$expected'." >&2
      exit 1
    fi
  done
  if [[ "$event_output" == *"warning: "* ]] ||
    ! grep -Fxq "namespace $app_name.Domain.$module.Events;" "$events/$event.cs" ||
    ! grep -Fxq "public sealed record $event(Guid Id) : IDomainEvent;" "$events/$event.cs"; then
    printf '%s\n' "$event_output" >&2
    echo "error: dotnet new hardslice-event did not declare $event as a sealed record of $app_name.Domain.$module.Events, or warned about its name." >&2
    exit 1
  fi
  expect_item_refused hardslice-event "an event that exists" "--force" --project "$project" --module "$module" --name "$event"

  # HS019 is a suggestion: the template warns and creates the event all the same.
  echo "==> Checking that dotnet new hardslice-event warns about an event of $app_name not named as a past fact, and creates it"
  generate_event "$module" "$command_name"
  if [[ "$event_output" != *"warning: $command_name is not named as a past fact: HS019 suggests the past tense"* ]]; then
    printf '%s\n' "$event_output" >&2
    echo "error: dotnet new hardslice-event did not warn that $command_name is not named as a past fact." >&2
    exit 1
  fi
  echo "    warning: $command_name is not named as a past fact"
  rm "${events:?}/${command_name:?}.cs"

  # The event, changed by hand as when it is completed, receives its reaction with --reaction-only, which leaves it as it is and
  # generates a test that builds it in a helper; the other reaction is in another module.
  echo "==> Generating the reaction $reaction to the existing $event with --reaction-only, and $other_reaction to $other_event in another module of $app_name"
  printf '// Completed by hand.\n' >> "$events/$event.cs"
  cp "$events/$event.cs" "$work/event.backup"
  generate_event "$module" "$event" --reaction "$reaction" --reaction-only
  if ! cmp -s "$events/$event.cs" "$work/event.backup"; then
    echo "error: dotnet new hardslice-event --reaction-only changed the existing event $event." >&2
    exit 1
  fi
  rm "$work/event.backup"
  if [[ "$event_output" != *"The event src/$app_name.Domain/$module/Events/$event.cs was left as it is"* ]] ||
    ! grep -Fq "TODO(hardslice): build the $event that the aggregate raises" "$app/tests/$app_name.IntegrationTests/Features/$reaction/RecordOn${event}Tests.cs"; then
    printf '%s\n' "$event_output" >&2
    echo "error: dotnet new hardslice-event --reaction-only did not say that it left $event as it is, or its test does not leave the building of $event to complete." >&2
    exit 1
  fi
  reaction_output="$event_output"
  generate_module "$other_module"
  register_module "$module_output"
  cp "$app_src/Features/$other_module/${other_module}Module.cs" "$work/other-module.backup"
  generate_event "$module" "$other_event" --reaction "$other_reaction"
  for expected in "Register the reaction in src/$app_name/Features/$other_module/${other_module}Module.cs:" \
    "using $app_name.Domain.$module.Events;" \
    "using $app_name.Features.$other_module.PrepareOn$other_event;" \
    "using $app_name.Shared.Messaging;" \
    "            .AddScoped<IDomainEventHandler<$other_event>, PrepareOn${other_event}Handler>()"; do
    if ! grep -Fxq -- "$expected" <<< "${event_output//Manual instructions: /}"; then
      printf '%s\n' "$event_output" >&2
      echo "error: dotnet new hardslice-event did not print the line '$expected'." >&2
      exit 1
    fi
  done
  if ! grep -Fxq "internal sealed class PrepareOn${other_event}Handler : IDomainEventHandler<$other_event>" "$app_src/Features/$other_reaction/PrepareOn$other_event.cs" ||
    grep -Eq 'IMediator\.|SaveChanges\(|Endpoint' "$app_src/Features/$other_reaction/PrepareOn$other_event.cs"; then
    echo "error: dotnet new hardslice-event did not generate PrepareOn${other_event}Handler alone in its reaction slice, without IMediator nor SaveChanges." >&2
    exit 1
  fi

  # Nothing calls the handlers, so the build passes: only the test of the host and the generated tests see the forgotten registrations.
  echo "==> Checking that the test of the host names the handlers of $reaction and $other_reaction that their modules do not register"
  register_slice hardslice-event "$reaction_output" without-registrations
  register_slice hardslice-event "$event_output" without-registrations
  if test_output="$(
    cd "$app"
    dotnet build "$app_name.slnx" 2>&1 &&
      dotnet test --project "tests/$app_name.IntegrationTests/$app_name.IntegrationTests.csproj" --no-build 2>&1
  )"; then
    echo "error: the integration tests of $app_name passed with reactions their modules do not register." >&2
    exit 1
  fi
  test_output="$(strip_ansi <<< "$test_output")"
  for expected in "failed $app_name.IntegrationTests.ProgramTests.Resolves_every_handler_and_validator_of_the_application_by_its_contract" \
    "'RecordOn${event}Handler' as 'IDomainEventHandler<$event>'" \
    "'PrepareOn${other_event}Handler' as 'IDomainEventHandler<$other_event>'" \
    "${module}Module does not register RecordOn${event}Handler as IDomainEventHandler<$event>." \
    "${other_module}Module does not register PrepareOn${other_event}Handler as IDomainEventHandler<$other_event>."; do
    if [[ "$test_output" != *"$expected"* ]]; then
      printf '%s\n' "$test_output" >&2
      echo "error: the integration tests of $app_name did not report '$expected' for the unregistered reactions." >&2
      exit 1
    fi
  done
  echo "    ProgramTests names 'RecordOn${event}Handler' and 'PrepareOn${other_event}Handler'"
  cp "$work/module.backup" "$module_file"
  mv "$work/other-module.backup" "$app_src/Features/$other_module/${other_module}Module.cs"

  # HS004, HS009, HS012, HS014, HS016 and HS018 stay silent, in the module of the event and in the other one.
  echo "==> Checking that $app_name builds the registered reactions without HardSlice diagnostic and fails the check on their TODO(hardslice): tests only"
  register_slice hardslice-event "$reaction_output"
  register_slice hardslice-event "$event_output"
  expect_check_fails_on_todo_tests_only "the generated reactions $reaction and $other_reaction" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$other_module.PrepareOn$other_event.PrepareOn${other_event}Tests.Reacts_to_$other_event" \
      "$app_name.IntegrationTests.Features.$module.RecordOn$event.RecordOn${event}Tests.Reacts_to_$event" | LC_ALL=C sort)"

  echo "==> Checking that the reference completion of $reaction and $other_reaction passes the check of $app_name"
  complete_reaction "$reaction" "$module" "$aggregate" "$create"
  complete_reaction "$other_reaction" "$module" "$aggregate" "$create"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of $reaction and $other_reaction leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"

  while read -r generated; do
    rm "${app:?}/${generated:?}"
  done < <(event_files "$module" "$event"; event_files "$module" "$other_event")
  rm -r "${app_src:?}/Features/${reaction:?}" "${app:?}/tests/$app_name.IntegrationTests/Features/${reaction:?}"
  [[ "$events_existed" == true ]] || rmdir "$events"
  remove_module "$other_module"
  mv "$work/module.backup" "$module_file"
  mv "$work/Program-event.backup" "$app_src/Program.cs"
}

# PB-143: generates with dotnet new hardslice-event --after-commit the effect slice of the reference case, the invitation of a
# member: the module <module>, generated and registered in Program.cs, the event MemberInvited and its effect slice
# SendInvitation, after the refusal of --after-commit without --reaction and the generation of a second effect, with
# --reaction-only, which prints the stable name to add to the existing event. After the refusals of --port (PB-162), a third
# effect, ForgetInvitation, generated with --port none, holds no port and its test goes through the real effect: the check fails
# on the TODO(hardslice): tests of both effects only, then ForgetInvitation is removed, and the reference completion passes it: the aggregate Member, its migration and the command InviteMember,
# which raises MemberInvited, the port IEmailSender : IExternalEffect of the contract of the module with its adapter, the
# handler that passes the key of the message to the port, and the test, whose fake records each call. Program.cs and the
# migrations are restored, the module removed at the end.
probe_effect_template() {
  local module="$1"
  local event=MemberInvited
  local effect="$module/SendInvitation"
  local other_effect="$module/ResendInvitation"
  local port_effect="$module/ForgetInvitation"
  local port_slice="$app_src/Features/$module/ForgetInvitation/ForgetInvitation.cs"
  local port_test="$app/tests/$app_name.IntegrationTests/Features/$module/ForgetInvitation/ForgetInvitationTests.cs"
  local project="src/$app_name/$app_name.csproj"
  local migrations="$app_src/Shared/Persistence/Migrations"
  local events="$app/src/$app_name.Domain/$module/Events"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local slice="$app_src/Features/$effect/SendInvitation.cs"
  local test_file="$app/tests/$app_name.IntegrationTests/Features/$effect/SendInvitationTests.cs"
  local module_words
  local effect_output
  local expected

  module_words="$(sed 's/\([a-z0-9]\)\([A-Z]\)/\1-\2/g' <<< "$module" | tr '[:upper:]' '[:lower:]')"
  cp "$app_src/Program.cs" "$work/Program-effect.backup"
  [[ ! -d "$migrations" ]] || cp -r "$migrations" "$work/effect-migrations.backup"
  generate_module "$module"
  register_module "$module_output"

  echo "==> Checking that dotnet new hardslice-event refuses --after-commit without --reaction in $app_name"
  expect_item_refused hardslice-event "--after-commit without reaction" "--after-commit makes the slice of --reaction an effect slice, which produces the external effect of the event after the commit of its command: pass it with --reaction <Module>/<Slice>" --project "$project" --module "$module" --name "$event" --after-commit

  echo "==> Generating the event $module/$event of $app_name with its effect slice $effect, with dotnet new hardslice-event --after-commit"
  generate_event "$module" "$event" --reaction "$effect" --after-commit
  effect_output="$event_output"
  for expected in "Register the effect in src/$app_name/Features/$module/${module}Module.cs:" \
    "using $app_name.Domain.$module.Events;" \
    "using $app_name.Features.$module.SendInvitation;" \
    "using $app_name.Shared.Messaging;" \
    "            .AddAfterCommitHandler<$event, SendInvitationHandler>(\"$module_words.send-invitation\")"; do
    if ! grep -Fxq -- "$expected" <<< "${effect_output//Manual instructions: /}"; then
      printf '%s\n' "$effect_output" >&2
      echo "error: dotnet new hardslice-event --after-commit did not print the line '$expected'." >&2
      exit 1
    fi
  done
  if ! grep -Fxq "[DomainEventName(\"$module_words.member-invited\")]" "$events/$event.cs" ||
    ! grep -Fxq "internal sealed class SendInvitationHandler : IAfterCommitHandler<$event>" "$slice" ||
    grep -v '^ *//' "$slice" | grep -Eq 'IDomainEventHandler|IMediator\.|SaveChanges\(|Endpoint' ||
    ! grep -Fq "registration.EventName.ShouldBe(\"$module_words.member-invited\");" "$test_file" ||
    ! grep -Fq "published.HandlerName.ShouldBe(\"$module_words.send-invitation\");" "$test_file"; then
    printf '%s\n' "$effect_output" >&2
    echo "error: dotnet new hardslice-event --after-commit did not give $event its stable name, or SendInvitationHandler and its test their after-commit handler alone." >&2
    exit 1
  fi

  # --reaction-only leaves the event as it is, and prints the stable name to add to it.
  echo "==> Generating the effect $other_effect of the existing $event with --reaction-only --after-commit"
  cp "$events/$event.cs" "$work/event.backup"
  generate_event "$module" "$event" --reaction "$other_effect" --reaction-only --after-commit
  if ! cmp -s "$events/$event.cs" "$work/event.backup"; then
    echo "error: dotnet new hardslice-event --reaction-only --after-commit changed the existing event $event." >&2
    exit 1
  fi
  rm "$work/event.backup"
  for expected in "[DomainEventName(\"$module_words.member-invited\")]" \
    "            .AddAfterCommitHandler<$event, ResendInvitationHandler>(\"$module_words.resend-invitation\")"; do
    if ! grep -Fxq -- "$expected" <<< "${event_output//Manual instructions: /}"; then
      printf '%s\n' "$event_output" >&2
      echo "error: dotnet new hardslice-event --reaction-only --after-commit did not print the line '$expected'." >&2
      exit 1
    fi
  done
  rm -r "${app_src:?}/Features/${other_effect:?}" "${app:?}/tests/$app_name.IntegrationTests/Features/${other_effect:?}"

  # PB-162: --port none, for an effect idempotent by nature, which only an effect slice has.
  echo "==> Checking that dotnet new hardslice-event refuses --port other than none, and --port none without --after-commit, in $app_name"
  expect_item_refused hardslice-event "--port with a type" "--port 'IFileStore' is not none" --project "$project" --module "$module" --name "$event" \
    --reaction "$port_effect" --reaction-only --after-commit --port IFileStore
  expect_item_refused hardslice-event "--port none without --after-commit" "--port none tells how the effect slice of --after-commit produces its effect" --project "$project" --module "$module" --name "$event" \
    --reaction "$port_effect" --reaction-only --port none

  # HS004, HS014, HS016, HS018 and HS020 stay silent on the effect slices: only their TODO(hardslice): tests fail.
  echo "==> Checking that $app_name builds the registered effects $effect and $port_effect (--port none) without HardSlice diagnostic and fails the check on their TODO(hardslice): tests only"
  register_slice hardslice-event "$effect_output"
  cp "$module_file" "$work/module-port.backup"
  generate_event "$module" "$event" --reaction "$port_effect" --reaction-only --after-commit --port none
  if ! grep -Fxq "internal sealed class ForgetInvitationHandler : IAfterCommitHandler<$event>" "$port_slice" ||
    grep -Eq 'ReplaceThePortOfTheEffect|RecordedEffects|ConfigureTestServices' "$port_test" ||
    ! grep -Fq '(await HasTheEffectHappenedAsync(app)).ShouldBeTrue("The publication of the outbox did not produce the effect of ForgetInvitationHandler.");' "$port_test" ||
    [[ "$event_output" != *"The effect is idempotent by nature: inject the service of the effect in ForgetInvitationHandler as it is"* ]]; then
    printf '%s\n' "$event_output" >&2
    cat "$port_slice" "$port_test" >&2
    echo "error: dotnet new hardslice-event --port none did not generate ForgetInvitationHandler without port, tested through its real effect, or did not say so." >&2
    exit 1
  fi
  register_slice hardslice-event "$event_output"
  expect_check_fails_on_todo_tests_only "the generated effects $effect and $port_effect" \
    "$(printf '%s\n' "$app_name.IntegrationTests.Features.$module.SendInvitation.SendInvitationTests.Produces_the_effect_of_${event}_once_its_command_has_committed" \
      "$app_name.IntegrationTests.Features.$module.ForgetInvitation.ForgetInvitationTests.Produces_the_effect_of_${event}_once_its_command_has_committed" \
      "$app_name.IntegrationTests.Features.$module.ForgetInvitation.ForgetInvitationTests.Reads_${event}_back_from_its_outbox_message" | LC_ALL=C sort)"
  rm -r "${app_src:?}/Features/${port_effect:?}" "${app:?}/tests/$app_name.IntegrationTests/Features/${port_effect:?}"
  mv "$work/module-port.backup" "$module_file"

  echo "==> Checking that the reference completion of $effect, the invitation of a member, passes the check of $app_name"
  complete_effect "$module" "$event"
  if grep -rl 'TODO(hardslice):' "$app/src" "$app/tests" --include='*.cs'; then
    echo "error: the reference completion of $effect leaves TODO(hardslice): markers." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"
  echo "    $effect: the e-mail sent once after the commit of InviteMember, with the key of its message"

  remove_module "$module"
  rm -r "${migrations:?}"
  [[ ! -d "$work/effect-migrations.backup" ]] || mv "$work/effect-migrations.backup" "$migrations"
  mv "$work/Program-effect.backup" "$app_src/Program.cs"
}

# The reference completion of the effect slice SendInvitation of module <module>, the invitation of a member: the aggregate Member
# raises <event> with the address of the member when the command InviteMember invites it, the port IEmailSender : IExternalEffect
# of the contract of the module receives the e-mail with the key of the message, and the test replaces its adapter with a fake that
# records each call, then asserts the address that the e-mail went to.
complete_effect() {
  local module="$1"
  local event="$2"
  local events="$app/src/$app_name.Domain/$module/Events"
  local aggregate="$app/src/$app_name.Domain/$module/Member.cs"
  local slice="$app_src/Features/$module/SendInvitation/SendInvitation.cs"
  local test_file="$app/tests/$app_name.IntegrationTests/Features/$module/SendInvitation/SendInvitationTests.cs"
  local command_slice="$app_src/Features/$module/InviteMember/InviteMember.cs"
  local module_file="$app_src/Features/$module/${module}Module.cs"
  local unit_test="$app/tests/$app_name.Tests/Domain/$module/MemberTests.cs"

  # The event carries the address of the invited member, which the e-mail needs.
  sed "s/^public sealed record $event(Guid Id) : IDomainEvent;$/public sealed record $event(Guid MemberId, string Email) : IDomainEvent;/" \
    "$events/$event.cs" > "$work/event.cs"
  mv "$work/event.cs" "$events/$event.cs"

  generate_aggregate "$module" Member --table Members
  {
    printf 'using %s.Domain.%s.Events;\n\n' "$app_name" "$module"
    EVENT="$event" awk '
      /^    public IReadOnlyList<IDomainEvent> DequeueDomainEvents\(\)$/ {
        print "    // Invites the member at the address <email>: the invitation e-mail goes out once the command has committed."
        print "    public static Member Invite(Guid id, string email)"
        print "    {"
        print "        var member = new Member(new MemberId(id));"
        print "        member._domainEvents.Add(new " ENVIRON["EVENT"] "(id, email));"
        print "        return member;"
        print "    }"
        print ""
      }
      { print }' "$aggregate"
  } > "$work/aggregate.cs"
  mv "$work/aggregate.cs" "$aggregate"
  sed '/^        Assert\.Fail("TODO(hardslice): /,/Should\.Throw<DomainException>\.");$/d' "$unit_test" > "$work/test.cs"
  mv "$work/test.cs" "$unit_test"
  (
    cd "$app"
    dotnet tool restore > /dev/null
    dotnet ef migrations add AddMembers --project "src/$app_name" --output-dir Shared/Persistence/Migrations > /dev/null
  )

  generate_command "$module" InviteMember --route invitations
  register_slice hardslice-command "$command_output"
  complete_command "$module" InviteMember
  {
    printf 'using %s.Domain.%s;\nusing %s.Shared.Persistence;\n' "$app_name" "$module" "$app_name"
    awk '
      /^internal sealed class InviteMemberHandler : / { sub(/InviteMemberHandler : /, "InviteMemberHandler(AppDbContext db) : ") }
      /^        Task\.FromResult\(command\.Id\);$/ {
        print "        Task.FromResult(db.Set<Member>().Add(Member.Invite(command.Id, $\"{command.Id:N}@members.example\")).Entity.Id.Value);"
        next
      }
      { print }' "$command_slice"
  } > "$work/slice.cs"
  mv "$work/slice.cs" "$command_slice"

  cat > "$app_src/Features/$module/IEmailSender.cs" <<EOF
using $app_name.Shared.Messaging;

namespace $app_name.Features.$module;

// The port of the e-mails of module $module: only an after-commit handler receives it (HS020).
public interface IEmailSender : IExternalEffect
{
    Task Send(string to, string subject, Guid idempotencyKey, CancellationToken cancellationToken);
}

// The adapter of the provider, which the module registers: the solution under test sends nothing.
internal sealed class UnsentEmailSender : IEmailSender
{
    public Task Send(string to, string subject, Guid idempotencyKey, CancellationToken cancellationToken) => Task.CompletedTask;
}
EOF
  awk '
    /^        services$/ && !registered { print; print "            .AddScoped<IEmailSender, UnsentEmailSender>()"; registered = 1; next }
    { print }
    END { if (!registered) exit 1 }' "$module_file" > "$work/module.cs"
  mv "$work/module.cs" "$module_file"

  awk '
    /^internal sealed class SendInvitationHandler : / { sub(/SendInvitationHandler : /, "SendInvitationHandler(IEmailSender sender) : ") }
    /^        throw new NotImplementedException\($/ { skipping = 1; next }
    skipping {
      if ($0 ~ /SaveChangesAsync\."\);$/) {
        skipping = 0
        print "        sender.Send(domainEvent.Email, \"Your invitation\", delivery.Key, cancellationToken);"
      }
      next
    }
    { print }' "$slice" > "$work/slice.cs"
  mv "$work/slice.cs" "$slice"

  {
    printf 'using System.Net.Http.Json;\nusing Microsoft.Extensions.DependencyInjection.Extensions;\nusing %s.Features.%s;\nusing %s.Features.%s.InviteMember;\n' \
      "$app_name" "$module" "$app_name" "$module"
    EVENT="$event" MODULE="$module" awk '
      /^    private static void ReplaceThePortOfTheEffect\(/ {
        print
        print "        services.RemoveAll<IEmailSender>().AddSingleton<IEmailSender>(new FakeEmailSender(effects));"
        skipping = 1
        next
      }
      /^    private static Task SendTheCommandThatRaises[A-Za-z0-9]+Async\(HttpClient client\) =>$/ {
        sub(/static Task /, "static async Task ")
        sub(/ =>$/, "")
        print
        print "    {"
        print "        var response = await client.PostAsJsonAsync(" ENVIRON["MODULE"] "Module.Route + \"/invitations\", new InviteMemberCommand(Guid.NewGuid()), TestContext.Current.CancellationToken);"
        print "        response.EnsureSuccessStatusCode();"
        print "    }"
        skipping = 1
        next
      }
      skipping { if ($0 ~ /"\);$/) skipping = 0; next }
      /^        Assert\.Fail\("TODO\(hardslice\): / { asserting = 1 }
      asserting {
        if ($0 ~ /"\);$/) {
          asserting = 0
          print "        effect.Content.ShouldBeOfType<string>().ShouldEndWith(\"@members.example\");"
        }
        next
      }
      /new [A-Za-z0-9]+\(Guid\.NewGuid\(\)\);$/ && $0 ~ ENVIRON["EVENT"] { sub(/Guid\.NewGuid\(\)\);$/, "Guid.NewGuid(), \"member@members.example\");") }
      /^    \/\/ The calls of the fake port: / {
        print "    private sealed class FakeEmailSender(RecordedEffects effects) : IEmailSender"
        print "    {"
        print "        public Task Send(string to, string subject, Guid idempotencyKey, CancellationToken cancellationToken)"
        print "        {"
        print "            effects.Record(idempotencyKey, to);"
        print "            return Task.CompletedTask;"
        print "        }"
        print "    }"
        print ""
      }
      { print }' "$test_file"
  } > "$work/test.cs"
  mv "$work/test.cs" "$test_file"
}

# Group sample-rules, second part: HS003 to HS011.
group_sample_rules_2() {
echo "==> Checking that HS003 fails both check scripts on an endpoint that receives AppDbContext"
probe_endpoint_database_access Bookings

echo "==> Checking that HS015 fails both check scripts on an endpoint that BookingsModule never maps"
probe_unmapped_endpoint Bookings

echo "==> Checking that HS004 fails both check scripts on a slice whose command is not named after it"
probe_slice_structure Bookings
probe_system_command_rule Bookings

echo "==> Checking that HS004, HS014, HS016 and HS018 accept a reaction slice and fail both check scripts on a faulty one"
probe_reaction_slice Bookings

echo "==> Checking that HS020 fails both check scripts on a domain event handler that receives the port of an external effect, which an after-commit handler receives with its test (HS014)"
probe_external_effect Bookings

echo "==> Checking that HS005 fails both check scripts on a command handler that returns its aggregate in a DTO"
probe_command_response Bookings

echo "==> Checking that HS006 fails both check scripts on a query handler that loads its aggregate without AsNoTracking, a hosted service of a slice that writes and a condition that reads with tracking"
probe_query_tracking Bookings

echo "==> Checking that HS007 fails both check scripts on an aggregate whose state has a public setter"
probe_entity_state Bookings

echo "==> Checking that HS008 fails both check scripts on a child entity that holds another aggregate"
probe_aggregate_reference Bookings

echo "==> Checking that HS009 fails both check scripts on a domain event declared as a class"
probe_domain_event_record Bookings

echo "==> Checking that HS019 suggests a past fact for a domain event named as a command, without failing the check scripts"
probe_domain_event_name Bookings

echo "==> Checking that HS010 fails both check scripts on a slice handler and a domain type that read the system clock"
probe_system_clock Bookings

echo "==> Checking that HS011 fails both check scripts on a domain type that blocks on a task"
probe_blocking_call Bookings
}

# Group sample-hooks: the modes of the check scripts, the hooks of the agents, the pre-commit hook and the generated CI.
group_sample_hooks() {
echo "==> Checking that a solution created at each level of the end of a turn passes the check"
probe_end_of_turn_option

# PB-174: the probes of the end hook expect the integration tests whatever the load of the machine, but for probe_end_of_turn_limit.
cp "$app/hardslice.json" "$work/hardslice.json.end-of-turn"
set_end_of_turn '{ "level": "strict" }'

echo "==> Checking the modes of both check scripts: arguments, --build and the TODO(hardslice): markers"
probe_check_modes Bookings "src/$app_name/Features/Bookings/ConfirmBooking/ConfirmBooking.cs" "tests/$app_name.IntegrationTests/Features/Bookings/ConfirmBooking/ConfirmBookingTests.cs"

echo "==> Checking that check --build skips the OpenAPI document written at build time, and that the application writes it in the environment ApiDocument"
probe_api_document_at_build "src/$app_name/Features/Bookings/ConfirmBooking/ConfirmBooking.cs"

echo "==> Checking the hooks of Claude Code: protected files, the build after an edit and the check before handing back"
probe_claude_hooks Bookings

echo "==> Checking that check --build restores once after an edit of a project that changes no package, then no more"
probe_restore_once

echo "==> Checking the hooks of Codex and Copilot CLI: protected files, the build after an edit and the check before handing back"
probe_codex_and_copilot_hooks Bookings

echo "==> Checking that the hooks of Claude Code, Codex and Copilot CLI refuse the files that would turn the analyzers off"
probe_analyzer_settings_hooks

echo "==> Checking the pre-commit hook and the CI of $app_name in a git repository: a commit that breaks a rule refused, a compliant one accepted, protected files"
probe_pre_commit_and_ci Bookings

mv "$work/hardslice.json.end-of-turn" "$app/hardslice.json"
}

# Group sample-rules, last part: HS000, HS901, HS902, hardslice.json and the analysis modes.
group_sample_rules_3() {
echo "==> Checking that HS000 fails both check scripts on suppressions without justification, in a slice, the domain and a test project"
probe_suppression_justification Bookings

echo "==> Checking that HS902 fails both check scripts on a domain type mapped without contract"
probe_unclassified_entity Bookings

echo "==> Checking that HS901 fails both check scripts on a domain type that is both an entity and an event"
probe_ambiguous_type Bookings

echo "==> Checking that a missing or invalid hardslice.json fails the check scripts explicitly"
mv "$app/hardslice.json" "$work/hardslice.json.backup"
expect_failure "HS900: hardslice.json was not found in '[^']*' or above it." "docs/rules/HS900.md" "a missing hardslice.json" check.sh check.ps1
sed 's/ICommand`1, /ICommandX`1, /' "$work/hardslice.json.backup" > "$app/hardslice.json"
expect_failure "HS900: contract 'contracts.command' of hardslice.json, '$app_name.Shared.Messaging.ICommandX.1', is not declared by assembly '$app_name'." "docs/rules/HS900.md" "a renamed command contract" check.sh check.ps1
# HS004 to HS006 need the handler contract: the build rejects its malformed value before the architecture tests run.
sed 's/IRequestHandler`2, /IRequestHandler`2 /' "$work/hardslice.json.backup" > "$app/hardslice.json"
expect_failure "HS900: 'contracts.requestHandler' in hardslice.json is not '<metadata name>, <assembly>'." "docs/rules/HS900.md" "a malformed handler contract" check.sh check.ps1
# PB-067: the system command contract derives from the command contract, and a file may leave it out.
sed 's/ISystemCommand`1, /IRequest`1, /' "$work/hardslice.json.backup" > "$app/hardslice.json"
expect_failure "HS900: contract 'contracts.systemCommand', 'IRequest', does not derive from contract 'contracts.command', 'ICommand'." "docs/rules/HS900.md" "a system command contract that is no command" check.sh
grep -v '"systemCommand": ' "$work/hardslice.json.backup" > "$app/hardslice.json"
if ! check_output="$(run_check check.sh 2>&1)"; then
  printf '%s\n' "$check_output" >&2
  echo "error: scripts/check.sh failed on a hardslice.json without the optional systemCommand contract." >&2
  exit 1
fi
echo "    a hardslice.json without systemCommand passes the check"
# The analyzers read the contracts only: the architecture tests reject the style.
# PB-055: a later format of hardslice.json is reported with the update to make, before its keys are read.
sed 's/"version": 1,/"version": 2, "baseline": {},/' "$work/hardslice.json.backup" > "$app/hardslice.json"
expect_failure "HS900: hardslice.json declares version 2, which this version of HardSlice.Analyzers does not read: it reads version 1." "docs/rules/HS900.md" "a hardslice.json of a later version" check.sh
sed 's/"style": "slices"/"style": "layers"/' "$work/hardslice.json.backup" > "$app/hardslice.json"
expect_failure "hardslice.json: 'style' must be" "docs/rules/HS017.md" "an invalid hardslice.json" check.ps1
mv "$work/hardslice.json.backup" "$app/hardslice.json"

# The package targets give the compiler the global config of the mode that Directory.Build.props sets.
echo "==> Checking that $app_name compiles with the global config of the All analysis mode"
evaluation="$(cd "$app" && dotnet msbuild "src/$app_name/$app_name.csproj" -getProperty:HardSliceAnalysisMode -getItem:EditorConfigFiles)"
if ! grep -Fq '"HardSliceAnalysisMode": "All"' <<< "$evaluation" ||
  ! grep -Fq 'HardSlice.All.globalconfig' <<< "$evaluation" ||
  grep -Eq 'HardSlice[.](Minimum|Recommended)[.]globalconfig' <<< "$evaluation"; then
  printf '%s\n' "$evaluation" >&2
  echo "error: $app_name does not compile with the global config of the All analysis mode alone." >&2
  exit 1
fi

echo "==> Checking that an unknown analysis mode fails both check scripts with the list of modes"
cp "$app/Directory.Build.props" "$work/Directory.Build.props.backup"
sed 's|<HardSliceAnalysisMode>All</HardSliceAnalysisMode>|<HardSliceAnalysisMode>Strict</HardSliceAnalysisMode>|' "$work/Directory.Build.props.backup" > "$app/Directory.Build.props"
if ! grep -Fq '<HardSliceAnalysisMode>Strict</HardSliceAnalysisMode>' "$app/Directory.Build.props"; then
  echo "error: the Directory.Build.props of $app_name does not set HardSliceAnalysisMode to All." >&2
  exit 1
fi
unknown_mode="HardSliceAnalysisMode is 'Strict', which is not a HardSlice analysis mode. The mode selects the active HardSlice rules: Minimum, Recommended or All."
for script in check.sh check.ps1; do
  if check_output="$(run_check "$script" 2>&1)"; then
    echo "error: scripts/$script passed with an unknown HardSliceAnalysisMode." >&2
    exit 1
  fi
  if ! grep -Fq "$unknown_mode" <<< "$check_output"; then
    printf '%s\n' "$check_output" >&2
    echo "error: scripts/$script failed on an unknown HardSliceAnalysisMode without listing the modes." >&2
    exit 1
  fi
done
echo "    $unknown_mode"
mv "$work/Directory.Build.props.backup" "$app/Directory.Build.props"
}

# The tool verifies the rules of the analyzers it ships with: another analyzer version stops both scripts before the build.
# PB-076: that error, and the one on a missing Directory.HardSlice.props, give the probable cause, a Fix: that runs dotnet hardslice
# upgrade (PB-086), and a Doc: to the section of getting-started.md that describes the HardSlice files.
probe_hardslice_files() {
  local doc="Doc: https://github.com/vincentaugerot/hardslice/blob/v$hardslice_release/docs/getting-started.md#when-check-stops-on-a-hardslice-file"
  local upgrade="'dotnet hardslice upgrade', which rewrites the HardSlice files from the template of this version and lists the files of the application to merge"
  local version_mismatch="error: Directory.HardSlice.props references HardSlice.Analyzers 0.0.1, but dotnet hardslice is version" script check_output expected
  echo "==> Checking that another HardSlice.Analyzers version fails both check scripts before the build, with a fix and its doc"
  cp -p "$app/Directory.HardSlice.props" "$work/Directory.HardSlice.props.backup"
  sed 's|<GlobalPackageReference Include="HardSlice.Analyzers" Version="[^"]*" />|<GlobalPackageReference Include="HardSlice.Analyzers" Version="0.0.1" />|' "$work/Directory.HardSlice.props.backup" > "$app/Directory.HardSlice.props"
  if ! grep -Fq '<GlobalPackageReference Include="HardSlice.Analyzers" Version="0.0.1" />' "$app/Directory.HardSlice.props"; then
    echo "error: the Directory.HardSlice.props of $app_name does not reference HardSlice.Analyzers." >&2
    exit 1
  fi
  for script in check.sh check.ps1; do
    if check_output="$(run_check "$script" 2>&1)"; then
      echo "error: scripts/$script passed with another HardSlice.Analyzers version." >&2
      exit 1
    fi
    if grep -Fq "==> Building" <<< "$check_output"; then
      printf '%s\n' "$check_output" >&2
      echo "error: scripts/$script did not stop before the build on another HardSlice.Analyzers version." >&2
      exit 1
    fi
    for expected in "$version_mismatch" "Fix: a maintainer, since Directory.HardSlice.props and .config/dotnet-tools.json are protected, sets the 'hardslice.tool' entry of .config/dotnet-tools.json back to 0.0.1" \
      "brings the solution to $hardslice_version with $upgrade. $doc"; do
      if ! grep -Fq -- "$expected" <<< "$check_output"; then
        printf '%s\n' "$check_output" >&2
        echo "error: scripts/$script failed on another HardSlice.Analyzers version without '$expected'." >&2
        exit 1
      fi
    done
  done
  echo "    $version_mismatch ... Fix: ... $doc"

  rm "$app/Directory.HardSlice.props"
  expect_check_message "': it must reference HardSlice.Analyzers $hardslice_version, the version of dotnet hardslice. The solution was probably generated by another template or another version of dotnet hardslice" \
    "==> Building" "no Directory.HardSlice.props" --build
  expect_check_message "$upgrade, or sets the 'hardslice.tool' entry of .config/dotnet-tools.json back to the version that generated the solution, then runs 'dotnet tool restore'. $doc" \
    "==> Building" "no Directory.HardSlice.props"
  # PB-078: only a maintainer can fix it, so the Stop hook reports it once, then lets the agent hand back.
  run_claude_hook Stop "$(claude_payload Stop "" false)"
  if [[ "$hook_status" != 2 || "$hook_error" != "HardSlice: the check stops before the build on a protected HardSlice file of the solution"* ||
    "$hook_error" != *"error: Directory.HardSlice.props was not found in"* || "$hook_error" == *"relaunch 1 of 3"* ]]; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the Stop hook did not report the missing Directory.HardSlice.props once, as a failure for a maintainer, with code 2 (code $hook_status)." >&2
    exit 1
  fi
  run_claude_hook Stop "$(claude_payload Stop "" true)"
  if [[ "$hook_status" != 0 || -n "$hook_error" ]] || ! grep -Fq '"systemMessage":"HardSlice: the check stops on a protected HardSlice file of the solution' "$work/hook-output"; then
    printf '%s\n' "$hook_error" >&2
    echo "error: the Stop hook relaunched the agent a second time on the missing Directory.HardSlice.props (code $hook_status)." >&2
    exit 1
  fi
  echo "    Stop: the missing Directory.HardSlice.props reported once with code 2, then the agent hands back"
  restore_root_file Directory.HardSlice.props
}

# Group sample, second part: the HardSlice files, the packages of the application, the isolation of the integration tests and the folders of Shared.
group_sample_solution() {
probe_hardslice_files
probe_application_packages
probe_integration_isolation
probe_shared_folders check.sh
}

# Group sample-items: every item template on the solution with the sample.
group_sample_items() {
# A second module beside Bookings, generated by dotnet new hardslice-module and registered in Program.cs: the check passes.
probe_module_template Rooms MeetingRooms meeting-rooms

# Outside any slice, the contract of module Rooms is out of the analyzer's reach: only HS012 sees this reference.
echo "==> Checking that HS012 fails both check scripts when the generated module Rooms reaches into a slice of Bookings"
cp "$app_src/Features/Rooms/RoomsModule.cs" "$work/RoomsModule.cs.backup"
{
  printf 'using %s.Features.Bookings.GetBooking;\n\n' "$app_name"
  sed '$d' "$work/RoomsModule.cs.backup"
  cat <<EOF

    public static bool IsBooked(BookingDto? booking) => booking is { Status: "Confirmed" };
}
EOF
} > "$app_src/Features/Rooms/RoomsModule.cs"
expect_failure "HS012: 'RoomsModule' in module 'Rooms' uses 'BookingDto'" "docs/rules/HS012.md" "a module using a slice of another module" check.sh check.ps1
rm "$work/RoomsModule.cs.backup"
remove_module Rooms
mv "$work/Program.cs.backup" "$app_src/Program.cs"

probe_command_template Bookings ExtendBooking ArchiveBooking RescheduleBooking ImportBookings PurgeExpiredBookings RemindBookings CollectBookingFeeds ReconcileBookingDay
probe_recurring_commands Bookings CollectBookingStats PurgeBookingDrafts
probe_scheduled_commands Bookings ImportNightlyBookings RetryBookingStats CloseBookingDay ImportBookingFeeds
probe_recurring_condition Bookings CollectGuardedBookingFeeds
probe_condition_template Bookings CollectHeldBookingFeeds ImportHeldBookings CollectBookingFeedsAtStart ImportBookingsAtStart DeclareBookingCodes
probe_query_template Bookings GetBookingSummary ListBookingSummaries GetBookingsOnDate Booking \
  "Booking.Confirm(Guid.NewGuid(), new BookingPeriod(new DateTimeOffset(2099, 11, 2, 9, 0, 0, TimeSpan.Zero), new DateTimeOffset(2099, 11, 2, 10, 0, 0, TimeSpan.Zero)), [])"
probe_slice_routes Timetable schedule ImportSchedule PurgeSchedule Bookings GetBookingTrip Booking \
  "Booking.Confirm(Guid.NewGuid(), new BookingPeriod(new DateTimeOffset(2099, 11, 2, 9, 0, 0, TimeSpan.Zero), new DateTimeOffset(2099, 11, 2, 10, 0, 0, TimeSpan.Zero)), [])" \
  ChangeScheduleRole RemoveScheduleContact CustomizeScheduleTemplate GetBookingByCode UpdateScheduleContact ListBookingsSince BrowseBookings
probe_route_filters Bookings GetBookingDayReadings GetBookingDatedReadings GetBookingWeekReadings GetBookingDayRoomReadings Booking \
  "Booking.Confirm(Guid.NewGuid(), new BookingPeriod(new DateTimeOffset(2099, 11, 2, 9, 0, 0, TimeSpan.Zero), new DateTimeOffset(2099, 11, 2, 10, 0, 0, TimeSpan.Zero)), [])"
probe_not_found_results Bookings ReconcileBookingTally CountBookingFigures Booking \
  "Booking.Confirm(Guid.NewGuid(), new BookingPeriod(new DateTimeOffset(2099, 11, 2, 9, 0, 0, TimeSpan.Zero), new DateTimeOffset(2099, 11, 2, 10, 0, 0, TimeSpan.Zero)), [])"
probe_computed_query Bookings SimulateBookingPrice GetBookingArchetypes GetBookingSources ListBookingRates Booking
probe_protected_endpoints Bookings ProtectBooking ImportProtectedBookings GetProtectedBooking Booking \
  "Booking.Confirm(Guid.NewGuid(), new BookingPeriod(new DateTimeOffset(2099, 11, 2, 9, 0, 0, TimeSpan.Zero), new DateTimeOffset(2099, 11, 2, 10, 0, 0, TimeSpan.Zero)), [])"
probe_module_policy Vaults OpenVault CloseVault GetVaultStatus
probe_module_environment Previews PreviewOffer GetPreviewStatus
probe_aggregate_template Bookings BookingCategory BookingCategories remove --table BookingCategories
probe_entity_template Bookings Booking BookingNote BookingAuditEntry BookingAudit
probe_value_object_template Bookings BookingRate Booking
probe_private_fields Bookings
probe_aggregate_concurrency Bookings
probe_event_template Bookings BookingExtended BookingArchived Housekeeping Booking \
  "Booking.Confirm(Guid.NewGuid(), new BookingPeriod(new DateTimeOffset(2099, 11, 2, 9, 0, 0, TimeSpan.Zero), new DateTimeOffset(2099, 11, 2, 10, 0, 0, TimeSpan.Zero)), [])"
probe_effect_template Members
probe_command_responses Settings CompanySettings GetCompanySettings RemoveCompanyLogo UpdateCompanySettings ForgotPassword OpenSession
probe_query_shapes Gallery Desk Photo
}


sample_name="$app_name"
blank_name="Blank"
blank="$work/$blank_name"

# Generates the solution without the sample, for any of its groups, and checks it before any build.
generate_blank() {
# Same package and hive as $app_name: generate-app.sh installed the template in $work/template-hive, next to the local nuget.config.
echo "==> Generating $blank_name with --no-sample"
dotnet new hardslice-api --name "$blank_name" --output "$blank" --no-sample --debug:custom-hive "$work/template-hive"

# Checked before any build: bin and obj would hold copies of the sources.
echo "==> Checking that $blank_name holds no trace of the Bookings sample"
# The rule sheets keep their Bookings examples: they document the rules, not the generated application.
if sample_files="$(grep -rIil --exclude-dir=rules booking "$blank")"; then
  printf '%s\n' "$sample_files" >&2
  echo "error: $blank_name mentions the Bookings sample outside docs/rules/." >&2
  exit 1
fi
# PB-056: their examples are illustrations; none sends the reader to a type or a file of the sample to follow or copy.
if sample_files="$(grep -rnE '[Ff]ollow `[^`]*Booking[^`]*`|as `[^`]*Booking[^`]*` does|`Booking(Configuration|sModule|ConfigurationTests)`|`(Confirm|Cancel|Get)Booking(Validator)?Tests`' "$blank/docs/rules")"; then
  printf '%s\n' "$sample_files" >&2
  echo "error: a rule sheet of $blank_name sends the reader to the Bookings sample, which --no-sample leaves out." >&2
  exit 1
fi
for sample_path in "src/$blank_name.Domain/Bookings" "src/$blank_name/Features"; do
  if [[ -e "$blank/$sample_path" ]]; then
    echo "error: $blank_name contains $sample_path, which only the Bookings sample needs." >&2
    exit 1
  fi
done
# PB-142: the migrations of the foundation alone, AddOutbox and its snapshot, which the grep above checks free of Bookings.
blank_migrations="$(cd "$blank/src/$blank_name/Shared/Persistence/Migrations" && ls | sed 's/^[0-9]*_//' | LC_ALL=C sort | tr '\n' ' ')"
if [[ "$blank_migrations" != "AddOutbox.Designer.cs AddOutbox.cs AppDbContextModelSnapshot.cs " ]]; then
  echo "error: the migrations of $blank_name are '$blank_migrations' instead of AddOutbox and its snapshot alone." >&2
  exit 1
fi
if ! grep -Fq -- "- None yet: start with [Adding a first module](#adding-a-first-module)." "$blank/AGENTS.md" ||
  ! grep -Fxq "## Adding a first module" "$blank/AGENTS.md"; then
  echo "error: the AGENTS.md of $blank_name does not map an empty application with the steps of a first module." >&2
  exit 1
fi
check_agent_instructions "$blank" "$blank_name"
check_executable_scripts "$blank" "$blank_name"
"$repo_root/scripts/generated-workflow.sh" lint "$blank"
while read -r cited_path; do
  if [[ ! -e "$blank/$cited_path" ]]; then
    echo "error: the AGENTS.md of $blank_name cites $cited_path, which $blank_name does not contain." >&2
    exit 1
  fi
done < <(grep -o '`\(src\|tests\|docs\|scripts\)/[^`<>[:space:]]*`' "$blank/AGENTS.md" | tr -d '`' | sort -u)
}

# Group blank: its check scripts, its migrations, the getting started path and the tests of the foundation.
group_blank_checks() {
echo "==> Verifying $blank_name with scripts/check.sh"
bash "$blank/scripts/check.sh"

echo "==> Verifying $blank_name with scripts/check.ps1"
pwsh -NoProfile -File "$blank/scripts/check.ps1"

echo "==> Checking that the model of $blank_name needs no migration, with the pinned dotnet-ef tool"
(
  cd "$blank"
  dotnet tool restore
  dotnet ef migrations has-pending-model-changes --project "src/$blank_name" --no-build
)

run_documented_path "$blank" "$blank_name" false
probe_container_image "$blank" "$blank_name" false

echo "==> Checking that each test project of $blank_name runs tests of the foundation"
(
  cd "$blank"
  for expected in \
    "$blank_name.Tests:Shared.Messaging.MediatorTests.Runs_the_behaviors_in_registration_order_around_the_handler" \
    "$blank_name.Tests:Shared.Behaviors.BehaviorsServiceCollectionExtensionsTests.Commands_go_through_logging_then_validation_then_the_transaction" \
    "$blank_name.Tests:Shared.Http.ExceptionHandlersTests.Answers_a_broken_rule_with_400_and_a_conflict_with_409" \
    "$blank_name.Tests:Shared.Http.ExplicitOffsetJsonConverterTests.Refuses_a_date_without_offset_or_that_is_no_ISO_8601_string" \
    "$blank_name.IntegrationTests:ProgramTests.Starts_and_answers_HTTP_requests_on_its_migrated_database" \
    "$blank_name.IntegrationTests:Shared.Behaviors.TransactionBehaviorTests.Answers_a_conflict_to_the_second_of_two_concurrent_creations_under_the_same_key" \
    "$blank_name.IntegrationTests:Shared.Behaviors.TransactionBehaviorTests.Keeps_the_exception_of_a_handler_that_translates_a_unique_violation_itself" \
    "$blank_name.IntegrationTests:Shared.Persistence.MigrationsTests.Model_has_no_changes_missing_from_the_migrations" \
    "$blank_name.IntegrationTests:Shared.Persistence.IsolatedDatabaseTests.Gives_each_test_a_migrated_database_without_the_rows_of_the_shared_database_or_of_another_test" \
    "$blank_name.IntegrationTests:Shared.Persistence.IsolatedDatabaseTests.Runs_an_AppFactory_on_the_isolated_database_and_drops_it_when_the_test_disposes_of_it" \
    "$blank_name.IntegrationTests:HoldBeforeCommitTests.Commits_a_second_change_of_the_same_row_and_answers_a_conflict_to_the_held_one_released_after_it" \
    "$blank_name.IntegrationTests:HoldBeforeCommitTests.Never_holds_a_command_of_another_type" \
    "$blank_name.Tests:Shared.Messaging.OutboxTests.Doubles_the_delay_before_each_attempt_up_to_the_longest_one" \
    "$blank_name.IntegrationTests:Shared.Messaging.OutboxPublisherTests.Writes_a_message_per_handler_in_the_transaction_and_publishes_it_after_the_commit_only" \
    "$blank_name.IntegrationTests:Shared.Messaging.OutboxPublisherTests.Publishes_each_message_once_when_two_instances_publish_at_the_same_time" \
    "$blank_name.IntegrationTests:Shared.Http.OutboxHealthCheckTests.Answers_503_while_a_message_failed_for_good" \
    "$blank_name.Tests:Shared.Persistence.BuiltAtStartServiceCollectionExtensionsTests.Builds_the_service_once_when_the_server_starts_from_a_service_registered_after_it" \
    "$blank_name.IntegrationTests:Shared.Persistence.BuiltAtStartTests.Fails_the_start_of_the_application_when_its_factory_throws" \
    "$blank_name.ArchitectureTests:SliceTests.Slices_never_use_types_of_another_slice" \
    "$blank_name.ArchitectureTests:TestLayoutTests.Every_slice_has_tests_at_its_path"; do
    project="${expected%%:*}"
    test="${expected#*:}"
    listed_tests="$(dotnet test --project "tests/$project/$project.csproj" --no-build --list-tests)"
    if ! grep -Fq ".$test" <<< "$listed_tests"; then
      echo "error: $project has no test $test." >&2
      exit 1
    fi
  done
)
}

# The probes of the groups of Blank run on it.
use_blank() {
# The probes below run on the empty application: each rule must still find its target and fail both scripts.
app_name="$blank_name"
app="$blank"
app_src="$app/src/$app_name"
domain_project="$app/src/$app_name.Domain/$app_name.Domain.csproj"
}

# Group blank, second part: the isolation of its integration tests.
group_blank_isolation() {
probe_integration_isolation
}

# Group blank-rules: each rule on the first slice, aggregate and event of the empty application.
group_blank_rules() {
echo "==> Checking that the HS016 analyzer fails both check scripts on a cross-slice reference in $app_name"
mkdir -p "$app_src/Features/Orders/PlaceOrder" "$app_src/Features/Orders/CancelOrder"
cat > "$app_src/Features/Orders/PlaceOrder/PlaceOrder.cs" <<EOF
namespace $app_name.Features.Orders.PlaceOrder;

internal static class PlaceOrderRules
{
    internal static int MaxLines => 20;
}
EOF
cat > "$app_src/Features/Orders/CancelOrder/CancelOrder.cs" <<EOF
namespace $app_name.Features.Orders.CancelOrder;

internal static class CancelOrderRules
{
    internal static int MaxLines => $app_name.Features.Orders.PlaceOrder.PlaceOrderRules.MaxLines;
}
EOF
expect_failure "error HS016: 'CancelOrderRules' in slice 'Orders/CancelOrder' uses 'PlaceOrderRules' from slice 'Orders/PlaceOrder'." "docs/rules/HS016.md" "a cross-slice reference in $app_name" check.sh check.ps1

echo "==> Checking that the HS016 architecture test reports the same reference in the compiled assembly of $app_name"
if check_output="$(
  cd "$app"
  dotnet build "$app_name.slnx" -p:RunAnalyzers=false 2>&1 &&
    dotnet test --project "tests/$app_name.ArchitectureTests/$app_name.ArchitectureTests.csproj" --no-build 2>&1
)"; then
  echo "error: the architecture tests of $app_name passed despite a cross-slice reference in the compiled assembly." >&2
  exit 1
fi
if ! grep -Fq "HS016: 'CancelOrderRules' in slice 'Orders/CancelOrder' uses 'PlaceOrderRules' from slice 'Orders/PlaceOrder'." <<< "$check_output"; then
  printf '%s\n' "$check_output" >&2
  echo "error: the architecture tests of $app_name failed without reporting the cross-slice reference as HS016." >&2
  exit 1
fi
rm -r "$app_src/Features/Orders"

echo "==> Checking that HS018 fails both check scripts on the first slice of $app_name without tests"
mkdir -p "$app_src/Features/Orders/ExportOrders"
cat > "$app_src/Features/Orders/ExportOrders/ExportOrders.cs" <<EOF
using $app_name.Shared.Messaging;

namespace $app_name.Features.Orders.ExportOrders;

public sealed record ExportOrdersQuery : IQuery<string>;

internal sealed class ExportOrdersHandler : IRequestHandler<ExportOrdersQuery, string>
{
    public Task<string> Handle(ExportOrdersQuery query, CancellationToken cancellationToken) => Task.FromResult("text/csv");
}

internal static class ExportOrdersEndpoint;
EOF
expect_failure "HS018: slice 'Orders/ExportOrders' has no tests" "docs/rules/HS018.md" "the first slice of $app_name without tests" check.sh check.ps1
rm -r "$app_src/Features/Orders"

# The slice has a test folder, so HS018 passes: HS013, then HS014, see the command and its handler.
echo "==> Checking that HS013 and HS014 fail both check scripts on the first command of $app_name"
mkdir -p "$app_src/Features/Orders/PlaceOrder" "$app/tests/$app_name.Tests/Features/Orders/PlaceOrder"
cat > "$app_src/Features/Orders/PlaceOrder/PlaceOrder.cs" <<EOF
using $app_name.Shared.Messaging;

namespace $app_name.Features.Orders.PlaceOrder;

public sealed record PlaceOrderCommand(Guid CustomerId) : ICommand<bool>;

internal sealed class PlaceOrderHandler : IRequestHandler<PlaceOrderCommand, bool>
{
    public Task<bool> Handle(PlaceOrderCommand command, CancellationToken cancellationToken) => Task.FromResult(true);
}

internal static class PlaceOrderEndpoint;
EOF
cat > "$app/tests/$app_name.Tests/Features/Orders/PlaceOrder/PlaceOrderFixture.cs" <<EOF
namespace $app_name.Tests.Features.Orders.PlaceOrder;

internal static class PlaceOrderFixture
{
    internal static readonly Guid CustomerId = Guid.NewGuid();
}
EOF
expect_failure "HS013: command 'PlaceOrderCommand' in slice 'Orders/PlaceOrder' has parameters (CustomerId) but no validator." "docs/rules/HS013.md" "the first command of $app_name without a validator" check.sh check.ps1
cat > "$app_src/Features/Orders/PlaceOrder/PlaceOrderValidator.cs" <<EOF
using FluentValidation;

namespace $app_name.Features.Orders.PlaceOrder;

internal sealed class PlaceOrderValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderValidator() => RuleFor(command => command.CustomerId).NotEmpty();
}
EOF
expect_failure "HS014: command handler 'PlaceOrderHandler' in slice 'Orders/PlaceOrder' has no test" "docs/rules/HS014.md" "the first command handler of $app_name without tests" check.sh check.ps1
rm -r "$app_src/Features/Orders" "$app/tests/$app_name.Tests/Features/Orders"

probe_shared_folders check.sh check.ps1

echo "==> Checking that HS003 fails both check scripts on the first endpoint of $app_name that receives AppDbContext"
probe_endpoint_database_access Rooms

echo "==> Checking that HS015 fails both check scripts on the first endpoint of $app_name, which no RoomsModule maps"
probe_unmapped_endpoint Rooms

echo "==> Checking that HS004 fails both check scripts on the first slice of $app_name whose command is not named after it"
probe_slice_structure Rooms
probe_system_command_rule Rooms

echo "==> Checking that HS004, HS014, HS016 and HS018 accept the first reaction slice of $app_name and fail both check scripts on a faulty one"
probe_reaction_slice Rooms

echo "==> Checking that HS020 fails both check scripts on the first domain event handler of $app_name that receives the port of an external effect, which an after-commit handler receives with its test (HS014)"
probe_external_effect Rooms

echo "==> Checking that HS005 fails both check scripts on the first command handler of $app_name that returns its aggregate in a DTO"
probe_command_response Rooms

echo "==> Checking that HS006 fails both check scripts on the first query handler of $app_name that loads its aggregate without AsNoTracking"
probe_query_tracking Rooms

echo "==> Checking that HS007 fails both check scripts on the first aggregate of $app_name whose state has a public setter"
probe_entity_state Rooms

echo "==> Checking that HS008 fails both check scripts on a child entity of the first aggregate of $app_name that holds another aggregate"
probe_aggregate_reference Rooms

echo "==> Checking that HS009 fails both check scripts on the first domain event of $app_name declared as a class"
probe_domain_event_record Rooms

echo "==> Checking that HS019 suggests a past fact for the first domain event of $app_name named as a command, without failing the check scripts"
probe_domain_event_name Rooms

echo "==> Checking that HS010 fails both check scripts on the first slice handler and domain type of $app_name that read the system clock"
probe_system_clock Rooms

echo "==> Checking that HS011 fails both check scripts on the first domain type of $app_name that blocks on a task"
probe_blocking_call Rooms

echo "==> Checking the modes of both check scripts on $app_name: arguments, --build and the TODO(hardslice): markers"
probe_check_modes Rooms "src/$app_name/Shared/Behaviors/LoggingBehavior.cs" "tests/$app_name.Tests/Shared/Behaviors/LoggingBehaviorTests.cs"

echo "==> Checking that HS000 fails both check scripts on suppressions without justification in the first slice, domain type and test class of $app_name"
probe_suppression_justification Rooms

echo "==> Checking that HS902 fails both check scripts on the first domain type of $app_name mapped without contract"
probe_unclassified_entity Rooms
rm -r "$app/src/$app_name.Domain/Rooms" "$app_src/Features"

echo "==> Checking that HS901 fails both check scripts on the first domain type of $app_name that is both an entity and an event"
probe_ambiguous_type Rooms
rm -r "$app/src/$app_name.Domain/Rooms"

echo "==> Checking that HS001 fails both check scripts when the domain of $app_name depends on dependency injection"
cp "$domain_project" "$work/domain-project.backup"
cat > "$domain_project" <<EOF
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

</Project>
EOF
cat > "$app/src/$app_name.Domain/Hs001Probe.cs" <<EOF
using Microsoft.Extensions.DependencyInjection;

namespace $app_name.Domain;

public static class Hs001Probe
{
    public static bool IsEmpty(IServiceCollection services) => services.Count == 0;
}
EOF
expect_failure "HS001: 'Hs001Probe' in the domain uses 'IServiceCollection'" "docs/rules/HS001.md" "a domain type of $app_name using dependency injection" check.sh check.ps1
mv "$work/domain-project.backup" "$domain_project"
rm "$app/src/$app_name.Domain/Hs001Probe.cs"
}

# Group blank-items: a first module, then the item templates in it.
group_blank_items() {
# PB-142: the migrations of the foundation, which the probes below extend then remove, restored at the end.
cp -r "$app_src/Shared/Persistence/Migrations" "$work/blank-items-migrations.backup"
# PB-152: as Brenier Demo Location, $app_name serves its modules under /api, the prefix of routes.prefix in hardslice.json, which
# dotnet new hardslice-module puts before the route of each module, and its health checks under /api/health: the tests that the
# item templates generate call the route of their module, and the tests of the template the constants of Shared/Http, so every
# check below passes on them. Both are restored at the end.
health_file="$app_src/Shared/Http/ApiHealthCheckServiceCollectionExtensions.cs"
cp "$app/hardslice.json" "$work/blank-items-hardslice.json.backup"
cp "$health_file" "$work/blank-items-health.backup"
set_route_prefix /api
sed -e 's|HealthPath = "/health";|HealthPath = "/api/health";|' -e 's|OutboxHealthPath = "/health/outbox";|OutboxHealthPath = "/api/health/outbox";|' \
  "$work/blank-items-health.backup" > "$health_file"
if [[ "$(grep -c '"/api/health' "$health_file")" != 2 ]]; then
  echo "error: the health paths of $app_name were not moved under /api in $health_file." >&2
  exit 1
fi
# The first module of $app_name is generated by dotnet new hardslice-module, as "Adding a first module" of AGENTS.md says, and
# registered in Program.cs with the lines it prints: dotnet new hardslice-command then adds its first command slice, and
# hardslice-query its first query slices.
probe_module_template Rooms MeetingRooms meeting-rooms

probe_command_template Rooms RenameRoom CloseRoom ResizeRoom ImportRooms CountRooms RemindRooms CollectRoomFeeds ReconcileRoomDay
probe_recurring_commands Rooms CollectRoomStats PurgeRoomDrafts
probe_scheduled_commands Rooms ImportNightlyRooms RetryRoomStats CloseRoomDay ImportRoomFeeds
probe_recurring_condition Rooms CollectGuardedRoomFeeds
probe_condition_template Rooms CollectHeldRoomFeeds ImportHeldRooms CollectRoomFeedsAtStart ImportRoomsAtStart DeclareRoomCodes

# The aggregate that the query slices read is generated by dotnet new hardslice-aggregate in the domain of Rooms, mapped by the
# module and migrated with the command it prints, as "Adding a first module" of AGENTS.md says.
probe_aggregate_template Rooms Room Rooms keep
# Its child entities, generated by dotnet new hardslice-entity in both forms, then removed with their migration.
probe_entity_template Rooms Room RoomSeat RoomVisit RoomVisitLog
# PB-107: a value object of Rooms, generated by dotnet new hardslice-value-object beside its aggregate Room, then removed.
probe_value_object_template Rooms RoomOccupancy Room
# PB-087: the concurrency token of a generated aggregate, through its root and its children.
probe_aggregate_concurrency Rooms
probe_query_template Rooms GetRoomSummary ListRoomSummaries GetRoomsOnDate Room 'Room.Create()'
probe_slice_routes Timetable schedule ImportSchedule PurgeSchedule Rooms GetRoomTrip Room 'Room.Create()' \
  ChangeScheduleRole RemoveScheduleContact CustomizeScheduleTemplate GetRoomByCode UpdateScheduleContact ListRoomsSince BrowseRooms
probe_route_filters Rooms GetRoomDayReadings GetRoomDatedReadings GetRoomWeekReadings GetRoomDayNeighbourReadings Room 'Room.Create()'
probe_not_found_results Rooms ReconcileRoomTally CountRoomFigures Room 'Room.Create()'
# PB-122: the computed queries and lists of Rooms, without stored aggregate.
probe_computed_query Rooms SimulateRoomPrice GetRoomArchetypes GetRoomSources ListRoomRates Room
probe_protected_endpoints Rooms ProtectRoom ImportProtectedRooms GetProtectedRoom Room 'Room.Create()'
probe_module_policy Lockers OpenLocker CloseLocker GetLockerStatus
probe_module_environment Drafts PreviewDraft GetDraftStatus
# The events of Rooms are generated by dotnet new hardslice-event, with a reaction in Rooms and one in a second module, both
# completed with the aggregate Room.
probe_event_template Rooms RoomRenamed RoomClosed Housekeeping Room 'Room.Create()'
# PB-143: the effect slice of the invitation of a member, after the commit of its command.
probe_effect_template Members
probe_command_responses Settings CompanySettings GetCompanySettings RemoveCompanyLogo UpdateCompanySettings ForgotPassword OpenSession
probe_query_shapes Gallery Desk Photo
rm -r "$app_src/Shared/Persistence/Migrations"
mv "$work/blank-items-migrations.backup" "$app_src/Shared/Persistence/Migrations"
mv "$work/blank-items-hardslice.json.backup" "$app/hardslice.json"
mv "$work/blank-items-health.backup" "$health_file"
route_prefix=""

# PB-073: the module Rooms, its aggregate, its child entities, its slices and its events leave no .gitkeep in its folders.
echo "==> Checking that the module Rooms of $app_name and the elements generated in it leave no .gitkeep, and no C# file that starts with a blank line"
if [[ ! -f "$app/src/$app_name.Domain/Rooms/Room.cs" ]]; then
  echo "error: the domain of the module Rooms of $app_name has no aggregate Room to check the folders of the module with." >&2
  exit 1
fi
expect_no_placeholder "the generation of the module Rooms, its aggregate, its entities, its slices and its events"
expect_no_leading_blank_line "the generation of the module Rooms, its aggregate, its entities, its slices and its events"
echo "    $(module_folders Rooms | while read -r folder; do [[ ! -d "$app/$folder" ]] || printf '%s ' "$folder"; done)hold their files alone"

remove_module Rooms
mv "$work/Program.cs.backup" "$app_src/Program.cs"
if [[ -e "$app_src/Features" ]]; then
  echo "error: removing the module Rooms of $app_name left src/$app_name/Features." >&2
  exit 1
fi
}

# PB-052: dotnet new turns the name of the application into one safe namespace, <form>, which names every folder, project,
# assembly and namespace; only the output folder keeps <name>. Generates <name> with the remaining options next to $sample_name,
# from the same hive, and checks that form, that the check passes, that a module and a command slice generated by the item
# templates land in its projects and pass the check once completed, and that a cross-slice reference fails the analyzer and the
# architecture test, whose namespace prefix comes from the name of the assembly.
probe_application_name() {
  local name="$1"
  local form="$2"
  local module="$3"
  local command="$4"
  shift 4
  local expected lower
  local check_output

  app="$work/$name"
  app_name="$form"
  app_src="$app/src/$form"

  echo "==> Generating $name $*, whose single form is $form"
  dotnet new hardslice-api --name "$name" --output "$app" "$@" --debug:custom-hive "$work/template-hive"
  for expected in "$form.slnx" "src/$form/$form.csproj" "src/$form.Domain/$form.Domain.csproj" "tests/$form.Tests/$form.Tests.csproj" \
    "tests/$form.IntegrationTests/$form.IntegrationTests.csproj" "tests/$form.IntegrationTests/AppFactory.cs" \
    "tests/$form.ArchitectureTests/$form.ArchitectureTests.csproj"; do
    if [[ ! -f "$app/$expected" ]]; then
      echo "error: $name has no $expected: its folders and projects do not take its single form $form." >&2
      exit 1
    fi
  done
  if [[ "$name" != "$form" ]] && { find "$app" -mindepth 1 -name "*$name*" | grep . || grep -rIlF -- "$name" "$app"; }; then
    echo "error: $name keeps its raw name in the paths or files above instead of $form." >&2
    exit 1
  fi
  if ! grep -Fq "\"command\": \"$form.Shared.Messaging.ICommand\`1, $form\"," "$app/hardslice.json"; then
    echo "error: the contracts of hardslice.json in $name do not name the namespaces and assemblies $form." >&2
    exit 1
  fi
  # PB-095: the generation that the solution records for dotnet hardslice upgrade holds its files of the application under the
  # same name, in its safe form and in the lower case form of the local database, and no protected file.
  lower="$(tr '[:upper:]' '[:lower:]' <<< "$form" | sed 's/^_*//')"
  for expected in "$form.slnx" "src/$form/$form.csproj" "src/$form/Program.cs" "tests/$form.IntegrationTests/AppFactory.cs" AGENTS.md; do
    if ! cmp -s "$app/.hardslice/generation/$expected" "$app/$expected"; then
      echo "error: the generation recorded in $name has no $expected, or not the one of the solution." >&2
      exit 1
    fi
  done
  if [[ -e "$app/.hardslice/generation/tests/$form.ArchitectureTests" || -e "$app/.hardslice/generation/scripts" ||
    -e "$app/.hardslice/generation/hardslice.json" || -e "$app/.hardslice/generation/GEMINI.md" ]] ||
    ! grep -Fq -- "--name $lower-postgres " "$app/.hardslice/generation/AGENTS.md" ||
    ! grep -Fq "Database=$lower;" "$app/.hardslice/generation/src/$form/appsettings.Development.json"; then
    echo "error: the generation recorded in $name holds a protected file or an instruction file, or does not name its database $lower." >&2
    exit 1
  fi
  echo "    .hardslice/generation/ holds the files of the application of $form, its database $lower, and no protected file"

  echo "==> Verifying $name with scripts/check.sh"
  bash "$app/scripts/check.sh"

  echo "==> Generating the module $module and the command slice $module/$command of $name with the item templates"
  generate_module "$module"
  register_module "$module_output"
  generate_command "$module" "$command"
  register_slice hardslice-command "$command_output"
  complete_command "$module" "$command"
  bash "$app/scripts/check.sh"

  echo "==> Checking that HS016 fails the check of $name and its architecture test on a cross-slice reference"
  mkdir -p "$app_src/Features/$module/Hs016Probe"
  cat > "$app_src/Features/$module/Hs016Probe/Hs016Probe.cs" <<EOF
namespace $form.Features.$module.Hs016Probe;

internal static class Hs016Probe
{
    internal static readonly Type Target = typeof($form.Features.$module.$command.${command}Handler);
}
EOF
  expect_failure "error HS016: " "docs/rules/HS016.md" "a cross-slice reference in $name" check.sh
  if check_output="$(
    cd "$app"
    dotnet build "$form.slnx" -p:RunAnalyzers=false 2>&1 &&
      dotnet test --project "tests/$form.ArchitectureTests/$form.ArchitectureTests.csproj" --no-build 2>&1
  )"; then
    echo "error: the architecture tests of $name passed despite a cross-slice reference in the compiled assembly." >&2
    exit 1
  fi
  if ! grep -Fq "HS016: 'Hs016Probe' in slice '$module/Hs016Probe' uses '${command}Handler' from slice '$module/$command'." <<< "$check_output"; then
    printf '%s\n' "$check_output" >&2
    echo "error: the architecture tests of $name failed without reporting the cross-slice reference as HS016." >&2
    exit 1
  fi
  echo "    architecture test: HS016 on '${command}Handler' in $form"
  rm -r "$app_src/Features/$module/Hs016Probe"
}

# Group names: names that are not plain identifiers.
group_names() {
probe_application_name Acme.Rooms Acme.Rooms Rooms RenameRoom
probe_application_name my-app my_app Guests RegisterGuest --no-sample
}

# PB-086: dotnet hardslice upgrade, from a solution that an earlier build of the template generated under the same version, as
# Ghostline was: the template of commit a1d50f4 (PB-074), packed from its sources, before the HTTP answers moved from
# Shared/Behaviors to Shared/Http and before PB-079 to PB-087. Needs the history of the repository (fetch-depth: 0 in CI).
upgrade_base_commit=a1d50f477e0929e89dae8a19970898eb5c337032
earlier_hive="$work/earlier-template-hive"

# Packs HardSlice.Templates from the sources of $upgrade_base_commit, under the version of the current packages, and installs it
# in a hive of its own, once.
install_earlier_template() {
  local source="$work/earlier-template-source"
  [[ ! -d "$earlier_hive" ]] || return 0
  if ! git -C "$repo_root" cat-file -e "$upgrade_base_commit^{commit}" 2> /dev/null; then
    echo "error: commit $upgrade_base_commit, whose template the upgrade starts from, is not in the repository: fetch its history (fetch-depth: 0)." >&2
    exit 1
  fi
  echo "==> Packing HardSlice.Templates from commit ${upgrade_base_commit:0:7}, an earlier build of the template"
  mkdir -p "$source"
  git -C "$repo_root" archive --format=tar "$upgrade_base_commit" Directory.Build.props Directory.Packages.props global.json assets src/HardSlice.Templates |
    tar -x -C "$source"
  # The version of the current pack: the earlier commit names the release in Directory.Build.props, which a local pack never takes.
  dotnet pack "$source/src/HardSlice.Templates/HardSlice.Templates.csproj" --configuration Release --output "$work/earlier-feed" "-p:Version=$hardslice_version"
  dotnet new install "$work/earlier-feed/HardSlice.Templates.$hardslice_version.nupkg" --debug:custom-hive "$earlier_hive"
}

# The paths listed by the upgrade under the title that starts with <title>, from its output in $upgrade_output.
upgrade_list() {
  local title="$1"
  TITLE="$title" awk 'index($0, "==> " ENVIRON["TITLE"]) == 1 { listing = 1; next } /^==> / { listing = 0 } listing && /^    / { print substr($0, 5) }' <<< "$upgrade_output"
}

# The diff that the upgrade printed from <old> to <new> (<old> when not given), from its 'diff --git' line to the next '==> ' line.
upgrade_diff() {
  local old="$1" new="${2:-$1}"
  HEADER="diff --git a/$old b/$new" awk '$0 == ENVIRON["HEADER"] { printing = 1 } printing && /^==> / { exit } printing { print }' <<< "$upgrade_output"
}

run_upgrade() {
  upgrade_status=0
  upgrade_output="$(cd "$app" && dotnet hardslice upgrade "$@" 2>&1)" || upgrade_status=$?
}

# PB-124: the last line of an upgrade that wrote the solution, the dotnet new install of the item templates at the version of the tool.
upgrade_install_line() {
  printf '%s' "==> Before generating anything with dotnet new, run 'dotnet new install HardSlice.Templates@$hardslice_version' from the root of the solution: " \
    "otherwise dotnet new serves the item templates of the version installed before, and an option that already existed generates the code of that version without a word."
}

# PB-124: the version of HardSlice.Templates that install_other_templates installs, never that of the tool.
other_templates_version=0.0.1-installed

# Packs the template of the earlier commit under another version than the tool, once, and installs it in the hive of dotnet new of
# the run, under the DOTNET_CLI_HOME of isolate_dotnet_cli_home: the item templates of the probes never read it, each of them names
# a hive of its own. The caller uninstalls it.
install_other_templates() {
  local feed="$work/other-templates-feed"
  install_earlier_template
  if [[ ! -d "$feed" ]]; then
    dotnet pack "$work/earlier-template-source/src/HardSlice.Templates/HardSlice.Templates.csproj" --configuration Release --output "$feed" \
      "-p:Version=$other_templates_version" > /dev/null
  fi
  dotnet new install "$feed/HardSlice.Templates.$other_templates_version.nupkg" > /dev/null
}

# Generates <name> with the earlier template and its options, completes it as an application would (a module and a command slice of
# the item templates of that build, AGENTS.md completed, a protected file changed by hand and approved), commits it, then:
# the upgrade refuses a tree with a change; it rewrites every file that the template owns as the current template generates it,
# adds the new files, lists the files the template moved with their diff against the new file, which says that they differ only by
# their namespace, and lists AGENTS.md and Program.cs with their diff in the format of git, left as is. Merged with git apply from
# the listed diffs, the solution passes the check, and a second upgrade rewrites and adds nothing. PB-124: each upgrade ends with the
# dotnet new install of the item templates at the version of the tool, and the check warns while those installed are at another one.
probe_upgrade() {
  local name="$1"
  shift
  local app="$work/$name"
  local app_name="$name"
  local app_src="$work/$name/src/$name"
  local fresh="$work/$name-fresh"
  local module_output command_output path old expected protected_paths check_output check_status snapshot

  install_earlier_template
  echo "==> Generating $name $* with the template of commit ${upgrade_base_commit:0:7}, then completing it as an application"
  dotnet new hardslice-api --name "$name" --output "$app" "$@" --debug:custom-hive "$earlier_hive"
  (cd "$app" && dotnet restore "$name.slnx" -v:q)
  module_output="$(cd "$app" && dotnet new hardslice-module --project "src/$name/$name.csproj" --name Fleet --debug:custom-hive "$earlier_hive" 2>&1)"
  register_module "$module_output"
  command_output="$(cd "$app" && dotnet new hardslice-command --project "src/$name/$name.csproj" --module Fleet --name RenameVehicle --debug:custom-hive "$earlier_hive" 2>&1)"
  register_slice hardslice-command "$command_output"
  complete_command Fleet RenameVehicle
  printf '\n## %s\n\nThe fleet of vehicles, renamed by RenameVehicle.\n' "$name" >> "$app/AGENTS.md"
  printf '# Changed by hand, with the approval of a maintainer.\n' >> "$app/scripts/check.sh"
  git -C "$app" init --quiet
  app_git add --all
  app_git commit --quiet -m "$name, generated by an earlier template"
  (cd "$app" && dotnet tool restore > /dev/null)

  echo "==> Checking that dotnet hardslice upgrade refuses a git tree with a change in $name"
  printf 'draft\n' > "$app/notes.txt"
  run_upgrade
  if [[ "$upgrade_status" != 1 || "$upgrade_output" != *"error: the git tree of the solution has 1 change not committed: notes.txt."* ||
    "$(git -C "$app" status --porcelain)" != "?? notes.txt" ]]; then
    printf '%s\n' "$upgrade_output" >&2
    echo "error: dotnet hardslice upgrade did not refuse the change of $name with code 1 and without writing anything (code $upgrade_status)." >&2
    exit 1
  fi
  # PB-134: the untracked file is named with the commands that put it aside and bring it back, run here as printed: the stash
  # now, its pop once the upgrade is committed.
  if [[ "$upgrade_output" != *"Git does not track notes.txt: the upgrade refuses it too, since 'git clean' undoes the files that it adds"* ||
    "$upgrade_output" != *"'git stash push --include-untracked -- notes.txt', then 'git stash pop'. Nothing was written."* ]]; then
    printf '%s\n' "$upgrade_output" >&2
    echo "error: dotnet hardslice upgrade did not give the git stash that puts the untracked notes.txt of $name aside." >&2
    exit 1
  fi
  app_git stash push --quiet --include-untracked -- notes.txt
  echo "    refused with code 1, nothing written, notes.txt put aside with the git stash it gives"

  echo "==> Upgrading $name with dotnet hardslice upgrade"
  run_upgrade
  printf '%s\n' "$upgrade_output"
  if [[ "$upgrade_status" != 3 ]]; then
    echo "error: dotnet hardslice upgrade exited with code $upgrade_status on $name instead of 3, files left to merge." >&2
    exit 1
  fi
  if [[ "$(tail -n 1 <<< "$upgrade_output")" != "$(upgrade_install_line)" ]]; then
    echo "error: the last line of dotnet hardslice upgrade on $name is not the dotnet new install of HardSlice.Templates $hardslice_version." >&2
    exit 1
  fi
  dotnet new hardslice-api --name "$name" --output "$fresh" "$@" --debug:custom-hive "$work/template-hive" > /dev/null
  # Every file that the template owns is now the one of the current template: the protected files and the rule sheets.
  protected_paths="$(cd "$fresh" && find . -type f -printf '%P\0' | (cd "$app" && dotnet hardslice protected || true) | sed -n "s/^HardSlice: '\(.*\)' is protected (.*)\.$/\1/p")"
  if [[ "$(grep -c . <<< "$protected_paths")" -lt 40 ]]; then
    echo "error: dotnet hardslice protected found $(grep -c . <<< "$protected_paths") protected files in the generation of $name." >&2
    exit 1
  fi
  for path in $protected_paths $(cd "$fresh" && find docs/rules -type f); do
    # The recorded generation keeps the UserSecretsId of the solution: it is compared below. hardslice.json keeps the values of
    # the solution: compared below too.
    [[ "$path" != .hardslice/generation/* && "$path" != hardslice.json ]] || continue
    if ! cmp -s "$fresh/$path" "$app/$path"; then
      echo "error: dotnet hardslice upgrade left $path of $name different from the current template, which owns it." >&2
      exit 1
    fi
  done
  # PB-152: hardslice.json gains the keys of the current template, the prefix of the routes and, since PB-159, the paths that the CI
  # ignores among them, and keeps the values of the solution: its folders of Shared, then those of the template that it lacks, Http
  # and Monitoring, whose files the upgrade adds.
  if ! python3 - "$fresh/hardslice.json" "$app/hardslice.json" <(git -C "$app" show HEAD:hardslice.json) <<'PY'
import json, sys
fresh, upgraded, before = (json.load(open(path, encoding="utf-8")) for path in sys.argv[1:4])
folders = before["shared"]["allowedFolders"]
fresh["shared"]["allowedFolders"] = folders + [folder for folder in fresh["shared"]["allowedFolders"] if folder not in folders]
sys.exit(0 if upgraded == fresh and "routes" in upgraded and upgraded["ci"]["pathsIgnore"] == ["docs/**"] and upgraded["endOfTurn"] == {"level": "standard"} and "Monitoring" in upgraded["shared"]["allowedFolders"] else 1)
PY
  then
    diff "$fresh/hardslice.json" "$app/hardslice.json" >&2 || true
    echo "error: dotnet hardslice upgrade did not bring the keys of the current template to hardslice.json of $name, keeping its folders of Shared." >&2
    exit 1
  fi
  for expected in "HardSlice files rewritten from the template|scripts/check.sh" \
    "HardSlice settings merged with the template|hardslice.json" \
    "Files added from the template|src/$name/Shared/Http/DomainExceptionHandler.cs" \
    "Files of the solution that the template may have moved|src/$name/Shared/Behaviors/DomainExceptionHandler.cs -> src/$name/Shared/Http/DomainExceptionHandler.cs" \
    "Files of the application that differ from the template|AGENTS.md" \
    "Files of the application that differ from the template|src/$name/Program.cs"; do
    if ! upgrade_list "${expected%%|*}" | grep -Fxq -- "${expected#*|}"; then
      echo "error: dotnet hardslice upgrade did not list ${expected#*|} of $name under '${expected%%|*}'." >&2
      exit 1
    fi
  done
  # PB-160: the template of ${upgrade_base_commit:0:7} had no outbox, and the solution records no generation. With the sample, its
  # snapshot merges from the model of AddBookingConcurrencyToken, the last migration of the template that it holds, gains
  # OutboxMessage and is the one of the template, rather than a file to merge with its diff. Without it, the template generated
  # no snapshot: the upgrade adds the one of the template.
  snapshot="src/$name/Shared/Persistence/Migrations/AppDbContextModelSnapshot.cs"
  if [[ -d "$app_src/Features/Bookings" ]]; then
    expected="EF Core model snapshots merged with the template entity by entity"
  else
    expected="Files added from the template"
  fi
  if ! upgrade_list "$expected" | grep -Fxq -- "$snapshot" || ! cmp -s "$fresh/$snapshot" "$app/$snapshot"; then
    echo "error: dotnet hardslice upgrade did not list $snapshot of $name under '$expected', or left it different from the snapshot of the template." >&2
    exit 1
  fi
  if [[ "$(git -C "$app" show HEAD:AGENTS.md)" != "$(cat "$app/AGENTS.md")" ]] ||
    ! grep -Fxq -- "-The fleet of vehicles, renamed by RenameVehicle." <<< "$upgrade_output"; then
    echo "error: dotnet hardslice upgrade changed the AGENTS.md of $name, or its diff does not show the part that the application wrote." >&2
    exit 1
  fi
  # PB-096: the headers of git, and the diff of a moved file against its new path, which says that only the namespace differs: the
  # answer to an unreadable request, which nothing changed since it moved, unlike DomainExceptionHandler (PB-162).
  old="src/$name/Shared/Behaviors/BadRequestExceptionHandler.cs"
  path="src/$name/Shared/Http/BadRequestExceptionHandler.cs"
  if [[ "$(upgrade_diff AGENTS.md | sed -n '1,3p')" != "diff --git a/AGENTS.md b/AGENTS.md"$'\n'"--- a/AGENTS.md"$'\n'"+++ b/AGENTS.md" ||
    "$upgrade_output" == *" (solution)"* ||
    "$(upgrade_diff "$old" "$path" | grep '^[-+]')" != "--- a/$old"$'\n'"+++ b/$path"$'\n'"-namespace $name.Shared.Behaviors;"$'\n'"+namespace $name.Shared.Http;" ||
    "$upgrade_output" != *$'\n'"==> $old differs from $path only by its namespace declaration: nothing to merge, delete it."$'\n'* ]]; then
    echo "error: dotnet hardslice upgrade did not write the diffs of $name with the headers of git, or the diff of $old against $path with its line of the namespace." >&2
    exit 1
  fi
  echo "    every protected file and rule sheet is the one of the current template, AGENTS.md is left with its diff, the moved files differ only by their namespace"
  # PB-095: the solution had no recorded generation, as Ghostline: the upgrade records the one of the template for the next one,
  # each project with the UserSecretsId of the solution.
  if ! diff -r -I '<UserSecretsId>' "$fresh/.hardslice/generation" "$app/.hardslice/generation" ||
    [[ "$(grep '<UserSecretsId>' "$app/.hardslice/generation/src/$name/$name.csproj")" != "$(grep '<UserSecretsId>' "$app/src/$name/$name.csproj")" ]] ||
    ! grep -Fq "==> The generation of the template is recorded in .hardslice/generation/ (" <<< "$upgrade_output"; then
    echo "error: dotnet hardslice upgrade did not record the generation of the template in .hardslice/generation/ of $name." >&2
    exit 1
  fi
  echo "    .hardslice/generation/ records the generation of the template"

  echo "==> Merging the files that the upgrade of $name lists, each with git apply on its diff, then checking it"
  while read -r path; do
    rm "${app:?}/${path%% -> *}"
  done < <(upgrade_list "Files of the solution that the template may have moved"; upgrade_list "HardSlice files that the template does not generate")
  while read -r path; do
    # The block of the file, cut out of the output, applies with git apply and gives the file of the template.
    if ! upgrade_diff "$path" | git -C "$app" apply - || { [[ "$path" != *.csproj ]] && ! cmp -s "$fresh/$path" "$app/$path"; }; then
      echo "error: the diff of $path that dotnet hardslice upgrade printed for $name does not apply with git apply, or does not give the file of the template." >&2
      exit 1
    fi
    case "$path" in
      AGENTS.md) printf '\n## %s\n\nThe fleet of vehicles, renamed by RenameVehicle.\n' "$name" >> "$app/AGENTS.md" ;;
      "src/$name/Program.cs") register_module "$module_output" ;;
    esac
  done < <(upgrade_list "Files of the application that differ from the template")
  # PB-124: the item templates of dotnet new still at another version, as after an upgrade without the dotnet new install of its
  # last line: the check passes, then warns with that command.
  install_other_templates
  check_status=0
  check_output="$(bash "$app/scripts/check.sh" 2>&1)" || check_status=$?
  dotnet new uninstall HardSlice.Templates > /dev/null
  printf '%s\n' "$check_output"
  if [[ "$check_status" != 0 || "$(tail -n 1 <<< "$check_output")" != "warning: the item templates of dotnet new are those of HardSlice.Templates $other_templates_version, not $hardslice_version as dotnet hardslice: dotnet new hardslice-module, hardslice-command and the other item templates generate the code of $other_templates_version. Run 'dotnet new install HardSlice.Templates@$hardslice_version' from the root of the solution before generating anything. The check does not fail on it." ]]; then
    echo "error: the check of $name merged exited with code $check_status, or did not end with the warning on HardSlice.Templates $other_templates_version installed." >&2
    exit 1
  fi
  echo "    the check passes, then warns that the item templates installed are HardSlice.Templates $other_templates_version"

  echo "==> Checking that a second upgrade of $name rewrites and lists nothing"
  app_git add --all
  app_git commit --quiet -m "Upgrade $name"
  run_upgrade
  # PB-095: from the recorded generation, AGENTS.md and Program.cs, which only the application changed since, are left unlisted.
  if [[ "$upgrade_status" != 0 || "$upgrade_output" != *"==> Upgrade done: 0 HardSlice files rewritten, 0 files added, 0 updated, 0 merged, 0 removed, 0 conflicts to resolve, 0 files left to merge or to review."* ||
    "$(grep -c '^    ' <<< "$upgrade_output")" != 0 || -n "$(git -C "$app" status --porcelain)" ]]; then
    printf '%s\n' "$upgrade_output" >&2
    echo "error: a second upgrade of $name changed the solution or listed a file (code $upgrade_status)." >&2
    exit 1
  fi
  if [[ "$(tail -n 1 <<< "$upgrade_output")" != "$(upgrade_install_line)" ]]; then
    echo "error: the last line of the second upgrade of $name is not the dotnet new install of HardSlice.Templates $hardslice_version." >&2
    exit 1
  fi
  echo "    code 0, nothing rewritten, added nor listed"
  app_git stash pop --quiet
  if [[ "$(cat "$app/notes.txt")" != draft || "$(git -C "$app" status --porcelain)" != "?? notes.txt" ]]; then
    echo "error: 'git stash pop' did not bring the untracked notes.txt of $name back after the upgrade was committed." >&2
    exit 1
  fi
  rm "$app/notes.txt"
  echo "    notes.txt back with 'git stash pop' once the upgrade is committed"
  rm -rf "${fresh:?}"
}

# PB-095: the copy of the template of this commit, changed as a later template would be, packed under the same version into the
# feed three-way-feed-<step> with the analyzers and the tool, once. <step> 2 changes a line of AGENTS.md far from the parts of an
# application, the sentence of the hooks in the paragraph of the protected files (PB-125), a line of Program.cs and Mediator.cs,
# <step> 3 also changes the first paragraph of AGENTS.md and the sentence of the upgrade that an application changed.
pack_changed_template() {
  local step="$1"
  local source="$work/three-way-source-$step"
  local feed="$work/three-way-feed-$step"
  local content="$source/src/HardSlice.Templates/content/hardslice-api"
  [[ ! -d "$feed" ]] || return 0
  echo "==> Packing a copy of HardSlice.Templates $hardslice_version changed as a later template (step $step)"
  mkdir -p "$source" "$feed"
  (cd "$repo_root" && tar -c --exclude=bin --exclude=obj --exclude=TestResults Directory.Build.props Directory.Packages.props global.json assets src/HardSlice.Templates) |
    tar -x -C "$source"
  sed -i 's/^\*\*You are not done until the check script exits 0\.\*\*/**You are not done until the check script exits 0, whatever the template changed.**/' "$content/AGENTS.md"
  sed -i 's/^The hooks refuse any edit of one, its creation included, /The hooks refuse any edit of one, its creation and its deletion included, /' "$content/AGENTS.md"
  sed -i 's|^// The clock handlers inject instead of reading DateTime.UtcNow (HS010); the host does not register it\.$|// The clock that handlers inject instead of reading DateTime.UtcNow (HS010), which the host does not register.|' "$content/src/MyApp/Program.cs"
  printf '// The mediator of the application, as a later template writes it.\n' >> "$content/src/MyApp/Shared/Messaging/Mediator.cs"
  if [[ "$step" == 3 ]]; then
    sed -i '3s/.*/MyApp is an API in vertical slices, as a later template says./' "$content/AGENTS.md"
    sed -i 's/^Never run it on your own initiative\.$/Never run it on your own initiative, as a later template says./' "$content/AGENTS.md"
  fi
  if [[ "$(grep -c 'whatever the template changed' "$content/AGENTS.md")" != 1 || "$(grep -c '^// The clock that handlers inject' "$content/src/MyApp/Program.cs")" != 1 ||
    "$(grep -c '^The hooks refuse any edit of one, its creation and its deletion included, ' "$content/AGENTS.md")" != 1 ||
    ( "$step" == 3 && "$(grep -c '^Never run it on your own initiative, as a later template says\.$' "$content/AGENTS.md")" != 1 ) ]]; then
    echo "error: the copy of the template no longer holds the lines that the three-way upgrade changes." >&2
    exit 1
  fi
  dotnet pack "$source/src/HardSlice.Templates/HardSlice.Templates.csproj" --configuration Release --output "$feed" "-p:Version=$hardslice_version"
  cp "$work/feed/HardSlice.Analyzers.$hardslice_version.nupkg" "$work/feed/HardSlice.Tool.$hardslice_version.nupkg" "$feed/"
}

# The nuget.config of the folder of the three-way solutions, which dotnet hardslice upgrade reads: the HardSlice packages from the
# feed of <step>, the template of this commit for 1, and the NuGet package folder of the scenario.
use_three_way_feed() {
  local feed="$work/feed"
  [[ "$1" == 1 ]] || feed="$work/three-way-feed-$1"
  cat > "$work/three-way/nuget.config" <<CONFIG
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <config>
    <add key="globalPackagesFolder" value="$work/nuget-packages" />
  </config>
  <packageSources>
    <clear />
    <add key="hardslice-local" value="$feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="hardslice-local">
      <package pattern="HardSlice.*" />
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
CONFIG
}

# Generates <name> with the template of this commit and its options, which records its generation, completes it as an application
# (a module, AGENTS.md rewritten at its first paragraph and at the sentence of the upgrade in the paragraph of the protected files,
# as Ottawa vs Gatineau did, and completed at its end, Program.cs changed by the registration), then upgrades it to a template that
# changes a line of AGENTS.md far from those parts, another sentence of that paragraph, a line of Program.cs and Mediator.cs, which
# the application never changed: the changes are applied, the parts of the application stay, nothing is listed to merge, code 0,
# and the check passes. A template that then changes the first paragraph of AGENTS.md and the sentence of the upgrade ends in a
# conflict, code 3, of these two parts alone: the paragraph of the protected files holds one sentence per line (PB-125).
probe_three_way_upgrade() {
  local name="$1"
  shift
  local app="$work/three-way/$name"
  local app_name="$name"
  local app_src="$work/three-way/$name/src/$name"
  local module_output path

  pack_changed_template 2
  pack_changed_template 3
  mkdir -p "$work/three-way"
  use_three_way_feed 1
  echo "==> Generating $name $* with the template of this commit, then completing it as an application"
  dotnet new hardslice-api --name "$name" --output "$app" "$@" --debug:custom-hive "$work/template-hive"
  (cd "$app" && dotnet restore "$name.slnx" -v:q)
  module_output="$(cd "$app" && dotnet new hardslice-module --project "src/$name/$name.csproj" --name Fleet --debug:custom-hive "$work/template-hive" 2>&1)"
  register_module "$module_output"
  sed -i "3s/.*/$name runs the fleet of vehicles./" "$app/AGENTS.md"
  sed -i 's/^Never run it on your own initiative\.$/Never run it on your own initiative: the roadmap says when./' "$app/AGENTS.md"
  if [[ "$(grep -c '^Never run it on your own initiative: the roadmap says when\.$' "$app/AGENTS.md")" != 1 ]]; then
    echo "error: the AGENTS.md of $name no longer holds the sentence of the upgrade that the application changes." >&2
    exit 1
  fi
  printf '\n## %s\n\nThe fleet of vehicles, kept by the upgrade.\n' "$name" >> "$app/AGENTS.md"
  git -C "$app" init --quiet
  app_git add --all
  app_git commit --quiet -m "$name, generated by the template of this commit"
  (cd "$app" && dotnet tool restore > /dev/null)

  echo "==> Upgrading $name to a template that changes AGENTS.md, Program.cs and Mediator.cs"
  use_three_way_feed 2
  run_upgrade
  printf '%s\n' "$upgrade_output"
  if [[ "$upgrade_status" != 0 || "$(upgrade_list "Files of the application merged with the template")" != "AGENTS.md"$'\n'"src/$name/Program.cs" ||
    "$(upgrade_list "Files of the application updated from the template")" != "src/$name/Shared/Messaging/Mediator.cs" ||
    "$upgrade_output" != *", 0 conflicts to resolve, 0 files left to merge or to review."* ]]; then
    echo "error: dotnet hardslice upgrade did not merge AGENTS.md and Program.cs and update Mediator.cs of $name with code 0 (code $upgrade_status)." >&2
    exit 1
  fi
  for path in "AGENTS.md|^\*\*You are not done until the check script exits 0, whatever the template changed\.\*\*" "AGENTS.md|^$name runs the fleet of vehicles\.$" \
    "AGENTS.md|^The fleet of vehicles, kept by the upgrade\.$" "AGENTS.md|^The hooks refuse any edit of one, its creation and its deletion included, " \
    "AGENTS.md|^Never run it on your own initiative: the roadmap says when\.$" "src/$name/Program.cs|^// The clock that handlers inject " "src/$name/Program.cs|^builder\.Services\.AddFleetModule();$" \
    "src/$name/Program.cs|^app\.MapFleetModule();$" "src/$name/Shared/Messaging/Mediator.cs|^// The mediator of the application, as a later template writes it\.$" \
    ".hardslice/generation/AGENTS.md|whatever the template changed"; do
    if [[ "$(grep -c -- "${path#*|}" "$app/${path%%|*}")" != 1 ]]; then
      echo "error: after the upgrade, ${path%%|*} of $name does not hold the line '${path#*|}' once." >&2
      exit 1
    fi
  done
  if grep -q '^<<<<<<<\|^>>>>>>>' "$app/AGENTS.md" "$app/src/$name/Program.cs"; then
    echo "error: the upgrade of $name left conflict markers in a file it merged without conflict." >&2
    exit 1
  fi
  bash "$app/scripts/check.sh"
  echo "    the three changes of the template applied, the parts of the application kept, nothing to merge, the check passes"

  echo "==> Upgrading $name to a template that changes the first paragraph of AGENTS.md and the sentence of the upgrade, which the application rewrote"
  app_git add --all
  app_git commit --quiet -m "Upgrade $name"
  use_three_way_feed 3
  run_upgrade
  printf '%s\n' "$upgrade_output"
  if [[ "$upgrade_status" != 3 || "$(upgrade_list "Conflicts to resolve")" != "AGENTS.md" ||
    "$(sed -n '3,9p' "$app/AGENTS.md")" != "<<<<<<< solution"$'\n'"$name runs the fleet of vehicles."$'\n'"||||||| generation $hardslice_version"$'\n'"$name is an ASP.NET Core API"*$'\n'"======="$'\n'"$name is an API in vertical slices, as a later template says."$'\n'">>>>>>> template $hardslice_version" ]]; then
    sed -n '1,12p' "$app/AGENTS.md" >&2
    echo "error: dotnet hardslice upgrade did not write the conflict of AGENTS.md of $name between the markers of git with code 3 (code $upgrade_status)." >&2
    exit 1
  fi
  if [[ "$(grep -c '^<<<<<<< ' "$app/AGENTS.md")" != 2 ||
    "$(awk '/^<<<<<<< solution$/ { conflict++ } conflict == 2 && shown < 7 { print; shown++ }' "$app/AGENTS.md")" != "<<<<<<< solution"$'\n'"Never run it on your own initiative: the roadmap says when."$'\n'"||||||| generation $hardslice_version"$'\n'"Never run it on your own initiative."$'\n'"======="$'\n'"Never run it on your own initiative, as a later template says."$'\n'">>>>>>> template $hardslice_version" ]]; then
    grep -n -A7 '^<<<<<<< ' "$app/AGENTS.md" >&2
    echo "error: the conflict of AGENTS.md of $name on the paragraph of the protected files holds more than the sentence of the upgrade that both changed." >&2
    exit 1
  fi
  echo "    AGENTS.md holds the conflicts between the markers of git, code 3, the one of the protected files on the sentence of the upgrade alone"
  rm -rf "${app:?}"
}

# PB-144: the version of the packages on NuGet.org that the outbox upgrade starts from, the last release before the outbox, and
# the hive of its template.
outbox_upgrade_version=0.3.0-preview.4
published_hive="$work/published-template-hive"

# Installs HardSlice.Templates $outbox_upgrade_version from NuGet.org in a hive of its own, once, and writes the nuget.config of the
# folder of its solutions: the HardSlice packages from the local feed and from NuGet.org, which alone holds that version, both
# mapped to HardSlice.* since the most specific pattern of a mapping chooses its sources.
install_published_template() {
  [[ ! -d "$published_hive" ]] || return 0
  mkdir -p "$work/published"
  cat > "$work/published/nuget.config" <<CONFIG
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <config>
    <add key="globalPackagesFolder" value="$work/nuget-packages" />
  </config>
  <packageSources>
    <clear />
    <add key="hardslice-local" value="$work/feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="hardslice-local">
      <package pattern="HardSlice.*" />
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="HardSlice.*" />
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
CONFIG
  echo "==> Installing HardSlice.Templates $outbox_upgrade_version from NuGet.org"
  (cd "$work/published" && dotnet new install "HardSlice.Templates@$outbox_upgrade_version" --debug:custom-hive "$published_hive")
}

# PB-144: dotnet hardslice upgrade brings the outbox to a solution generated by the packages of $outbox_upgrade_version, with an
# aggregate and a migration of its own, as the section 0.3.0-preview.5 of CHANGELOG.md says. The upgrade adds the files of Shared
# and the migration AddOutbox, merges hardslice.json, which gains its two contracts, and merges Program.cs. PB-160, Brenier 21: it
# merges the snapshot of the model entity by entity, from the snapshot of the generation with the sample, and without it from the
# empty model of a generation that held none, where it left a conflict and a diff that removed the entity of the application. The
# snapshot holds the entity of the application and OutboxMessage once each, the command of dotnet ef that the upgrade gives finds
# no pending change, the check passes, and the tests of the outbox pass on the table that the migration created.
probe_outbox_upgrade() {
  local name="$1"
  shift
  local app="$work/published/$name"
  local app_name="$name"
  local app_src="$work/published/$name/src/$name"
  local migrations="src/$name/Shared/Persistence/Migrations"
  local snapshot="src/$name/Shared/Persistence/Migrations/AppDbContextModelSnapshot.cs"
  local entity="            modelBuilder.Entity(\"$name.Shared.Persistence.OutboxMessage\", b =>"
  local module_output path left test_output

  install_published_template
  echo "==> Generating $name $* with HardSlice.Templates $outbox_upgrade_version, then completing it with an aggregate and its migration"
  dotnet new hardslice-api --name "$name" --output "$app" "$@" --debug:custom-hive "$published_hive"
  (cd "$app" && dotnet restore "$name.slnx" -v:q)
  module_output="$(cd "$app" && dotnet new hardslice-module --project "src/$name/$name.csproj" --name Fleet --debug:custom-hive "$published_hive" 2>&1)"
  register_module "$module_output"
  (cd "$app" && dotnet new hardslice-aggregate --project "src/$name/$name.csproj" --module Fleet --name Vehicle --debug:custom-hive "$published_hive" > /dev/null)
  sed -i '/^        Assert\.Fail("TODO(hardslice): /,/Should\.Throw<DomainException>\.");$/d' "$app/tests/$name.Tests/Domain/Fleet/VehicleTests.cs"
  (
    cd "$app"
    dotnet tool restore > /dev/null
    dotnet ef migrations add AddVehicles --project "src/$name" --output-dir Shared/Persistence/Migrations > /dev/null
  )
  git -C "$app" init --quiet
  app_git add --all
  app_git commit --quiet -m "$name, generated by HardSlice.Templates $outbox_upgrade_version"

  echo "==> Upgrading $name from $outbox_upgrade_version to $hardslice_version, as CHANGELOG.md says"
  (cd "$app" && dotnet tool update hardslice.tool --version "$hardslice_version" > /dev/null)
  run_upgrade
  printf '%s\n' "$upgrade_output"
  if [[ "$upgrade_status" != 3 ]]; then
    echo "error: dotnet hardslice upgrade exited with code $upgrade_status on $name instead of 3, the instructions of Copilot and Gemini CLI left to merge." >&2
    exit 1
  fi
  for path in "Files added from the template|src/$name/Shared/Messaging/OutboxPublisher.cs" \
    "Files added from the template|src/$name/Shared/Messaging/IAfterCommitHandler.cs" \
    "Files added from the template|src/$name/Shared/Persistence/OutboxMessage.cs" \
    "Files added from the template|src/$name/Shared/Http/OutboxHealthCheck.cs" \
    "Files added from the template|src/$name.Domain/DomainEventNameAttribute.cs" \
    "Files added from the template|$migrations/20261208161054_AddOutbox.cs" \
    "Files added from the template|$migrations/20261208161054_AddOutbox.Designer.cs" \
    "Files added from the template|docs/rules/HS020.md" \
    "HardSlice settings merged with the template|hardslice.json" \
    "Files of the application merged with the template|src/$name/Program.cs" \
    "EF Core model snapshots merged with the template entity by entity|$snapshot"; do
    if ! upgrade_list "${path%%|*}" | grep -Fxq -- "${path#*|}"; then
      echo "error: dotnet hardslice upgrade did not list ${path#*|} of $name under '${path%%|*}'." >&2
      exit 1
    fi
  done
  if ! grep -q '"afterCommitHandler"' "$app/hardslice.json" || ! grep -q '"externalEffect"' "$app/hardslice.json" ||
    ! grep -q '^builder\.Services\.AddOutbox();$' "$app_src/Program.cs" || ! grep -q '^builder\.Services\.AddFleetModule();$' "$app_src/Program.cs"; then
    echo "error: after the upgrade, hardslice.json of $name lacks the contracts of the outbox, or Program.cs lacks AddOutbox or the module of the application." >&2
    exit 1
  fi
  # Only the instructions of Copilot and of Gemini CLI are left, which the generation never records: listed with their diff,
  # since PB-150 changed the first and PB-173 both.
  left="$( (upgrade_list "Conflicts to resolve"; upgrade_list "Files of the application that differ from the template"; upgrade_list "EF Core model snapshots that the upgrade could not merge") | LC_ALL=C sort)"
  if [[ "$left" != $'.github/copilot-instructions.md\nGEMINI.md' ]] || grep -q '^<<<<<<< \|^=======$\|^>>>>>>> ' "$app/$snapshot" ||
    [[ "$(grep -cFx -- "$entity" "$app/$snapshot")" != 1 || "$(grep -c '^            modelBuilder\.Entity("'"$name"'\.Domain\.Fleet\.Vehicle", b =>$' "$app/$snapshot")" != 1 ]] ||
    [[ -d "$app_src/Features/Bookings" && "$(grep -c '^            modelBuilder\.Entity("'"$name"'\.Domain\.Bookings\.Booking", b =>$' "$app/$snapshot")" != 1 ]] ||
    ! grep -Fxq -- "==> In $snapshot, the template $hardslice_version adds $name.Shared.Persistence.OutboxMessage. Check it with 'dotnet tool restore', then 'dotnet ef migrations has-pending-model-changes --project src/$name', which finds no pending model change." <<< "$upgrade_output"; then
    echo "error: dotnet hardslice upgrade left on $name ${left//$'\n'/, } to resolve instead of .github/copilot-instructions.md and GEMINI.md alone, or did not merge OutboxMessage into its snapshot beside its entities, with the command of dotnet ef that checks it." >&2
    exit 1
  fi
  echo "    the files of the outbox added, hardslice.json merged with its contracts, Program.cs merged, OutboxMessage merged into the snapshot beside the entities of $name"

  echo "==> Checking the snapshot of $name with the command of dotnet ef that the upgrade gives, then the check"
  (cd "$app" && dotnet tool restore > /dev/null && dotnet ef migrations has-pending-model-changes --project "src/$name")
  bash "$app/scripts/check.sh"
  test_output="$(cd "$app" && dotnet test --project "tests/$name.IntegrationTests/$name.IntegrationTests.csproj" --no-build \
    --filter-class "$name.IntegrationTests.Shared.Messaging.OutboxPublisherTests" 2>&1 | strip_ansi)" || {
    printf '%s\n' "$test_output" >&2
    echo "error: the tests of the outbox fail on $name after its upgrade." >&2
    exit 1
  }
  if ! grep -Eq '^  succeeded: [1-9]' <<< "$test_output"; then
    printf '%s\n' "$test_output" >&2
    echo "error: no test of the outbox ran on $name after its upgrade." >&2
    exit 1
  fi
  echo "    no pending model change, the check passes, and the tests of the outbox pass on the table that AddOutbox created"
  rm -rf "${app:?}"
}

# Group upgrade: dotnet hardslice upgrade, without the sample and with it, from a solution without a recorded generation, then
# from one that records it, then from a solution of the packages of 0.3.0-preview.4 on NuGet.org to the outbox (PB-144).
group_upgrade() {
probe_upgrade Legacy --no-sample
probe_upgrade LegacySample
probe_three_way_upgrade Merged --no-sample
probe_three_way_upgrade MergedSample
probe_outbox_upgrade Outboxless --no-sample
probe_outbox_upgrade OutboxlessSample
}

# The groups run in the order of the full scenario, each from the state the groups before it leave: they restore what their
# probes change. A group run alone builds its solution first, as the first group of that solution would have.
if [[ -n "$only" ]]; then
  echo "==> Running the groups $only of the scenario"
fi
if selected_any sample-rules sample-hooks sample-items && ! selected sample; then
  echo "==> Building $app_name for the groups $only"
  bash "$app/scripts/check.sh" --build
fi
if selected sample; then
  group_sample_checks
fi
if selected sample-rules; then
  group_sample_rules_1
  group_sample_rules_2
fi
if selected sample-hooks; then
  group_sample_hooks
fi
if selected sample-rules; then
  group_sample_rules_3
fi
if selected sample; then
  group_sample_solution
fi
if selected sample-items; then
  group_sample_items
fi
if [[ -z "$only" ]]; then
  echo "==> $app_name OK: it restores the HardSlice packages $hardslice_version from the local feed, passes both check scripts and the getting started path, holds the v0.1 deliverables, sends its commands through its own mediator, and the scripts fail without a container runtime, on HS000, HS001, HS003, HS004, HS005, HS006, HS007, HS008, HS009, HS010, HS011, HS012, HS013, HS014, HS015, HS016, HS017, HS018, HS901 and HS902 with their rule docs, on a missing or invalid hardslice.json and its contracts (HS900), on an unknown analysis mode, and on another analyzer version than the one of dotnet hardslice, which explains every rule, while they pass with the HS019 suggestion in the compiler log"
fi

if selected_any blank blank-rules blank-items; then
  generate_blank
  if selected blank; then
    group_blank_checks
  fi
  use_blank
  if ! selected blank; then
    echo "==> Building $app_name for the groups $only"
    bash "$app/scripts/check.sh" --build
  fi
  if selected blank; then
    group_blank_isolation
  fi
  if selected blank-rules; then
    group_blank_rules
  fi
  if selected blank-items; then
    group_blank_items
  fi
fi

if selected names; then
  group_names
fi
if selected upgrade; then
  group_upgrade
fi

if [[ -z "$only" ]]; then
  echo "==> Template OK: $sample_name and $blank_name, generated with --no-sample, pass both check scripts and the getting started path, and seeded violations fail them in both; Acme.Rooms and my-app, generated as my_app, pass the check with a generated module and command slice, and fail it on HS016; Legacy and LegacySample, generated by an earlier template, pass it once upgraded with dotnet hardslice upgrade and merged, and Merged and MergedSample, which record their generation, are merged in three ways, a conflict between the markers of git"
else
  echo "==> Groups $only OK"
fi
