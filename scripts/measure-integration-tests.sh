#!/usr/bin/env bash
# Measures the integration tests of generated solutions (PB-149), the report being docs/performance/integration-tests.md.
#
# Without --solution, generates the measurement solution: MeasureApp, from the freshly packed template (generate-app.sh) with its
# Bookings sample, grown to the size of a real application by the item templates: the module Catalog01 with 10 command slices of
# dotnet new hardslice-command, completed as test-template.sh completes them, then copied as Catalog02 to Catalog<modules>, each
# registered in Program.cs as dotnet new hardslice-module prints it. With the default 25 modules, 500 tests of the item templates,
# each starting its own AppFactory, beside the tests of the template.
# With one or more --solution <dir>, measures those solutions instead, such as a clone of an application upgraded to the local
# packages, kept out of its repository: several solutions are measured alternately, run after run, so that the load of the machine
# weighs on each alike.
#
# Each solution is built once, then its integration tests run <runs> times (3 by default) with dotnet test --no-build, as dotnet
# hardslice check runs them. For each run: the wall time, the CPU time (user and system) of dotnet test and of its children, which
# the load of a shared machine distorts less, then, from the xUnit report, the cases, the sum of their times, their median and
# their 90th percentile, and the cases of 3 s or more. Last, the number of new AppFactory( of the test sources.
# The starts of hosts: when the AppFactory of a solution appends the milliseconds of each start of a host, one per line, to
# host-starts.log next to its assembly while HARDSLICE_HOST_STARTS is 1, as the instrumentation of the report does, the
# measurement gives their number and their sum. No file of HardSlice writes it.
# Prints the measurement as Markdown, also written to --output <file> when given. The report is written by hand from it.
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source "$repo_root/scripts/dotnet-cli-home.sh"
work=""
keep_work=false
runs=3
modules=25
output=""
solutions=()

usage() {
  echo "usage: $0 [--solution <dir>]... [--runs <n>] [--modules <n>] [--output <file>] [--work-dir <empty-dir>]" >&2
  exit 2
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --solution)
      [[ $# -ge 2 && -d "$2" ]] || usage
      solutions+=("$(cd "$2" && pwd)")
      shift 2
      ;;
    --runs)
      [[ $# -ge 2 && "$2" =~ ^[1-9][0-9]*$ ]] || usage
      runs="$2"
      shift 2
      ;;
    --modules)
      [[ $# -ge 2 && "$2" =~ ^[1-9][0-9]*$ && "$2" -le 99 ]] || usage
      modules="$2"
      shift 2
      ;;
    --output)
      [[ $# -ge 2 ]] || usage
      output="$2"
      shift 2
      ;;
    --work-dir)
      [[ $# -ge 2 ]] || usage
      mkdir -p "$2"
      work="$(cd "$2" && pwd)"
      keep_work=true
      shift 2
      ;;
    *)
      usage
      ;;
  esac
done

if [[ -z "$work" ]]; then
  work="$(mktemp -d "${TMPDIR:-/tmp}/hardslice-integration.XXXXXX")"
elif [[ -n "$(ls -A "$work")" ]]; then
  echo "error: $work is not empty." >&2
  exit 1
fi

if ! docker info > /dev/null 2>&1; then
  echo "error: the integration tests need a Docker-compatible container runtime: check that 'docker info' succeeds." >&2
  exit 1
fi

cleanup() {
  dotnet build-server shutdown > /dev/null 2>&1 || true
  if [[ "$keep_work" == false ]]; then
    rm -rf "$work"
  fi
}
trap cleanup EXIT

# The measurement solution: MeasureApp grown by the item templates, as the header says.
generate_measure_app() {
  isolate_dotnet_cli_home "$work"
  app_name="MeasureApp"
  app="$work/$app_name"
  app_src="$app/src/$app_name"
  source "$repo_root/scripts/item-completion.sh"
  "$repo_root/scripts/generate-app.sh" "$work" "$app_name" > "$work/generate.log" 2>&1 || { cat "$work/generate.log" >&2; exit 1; }
  # The item templates read the application from its restored web project.
  (cd "$app" && dotnet build >> "$work/generate.log" 2>&1) || { tail -n 40 "$work/generate.log" >&2; exit 1; }

  local hive=(--debug:custom-hive "$work/template-hive")
  local output
  local slice
  local number
  local module

  echo "==> Adding the module Catalog01 and its 10 command slices with the item templates" >&2
  output="$(cd "$app" && dotnet new hardslice-module --project "src/$app_name/$app_name.csproj" --name Catalog01 "${hive[@]}" 2>&1)" \
    || { printf '%s\n' "$output" >&2; exit 1; }
  register_module "$output"
  for slice in $(seq -f 'Command%02g' 1 10); do
    output="$(cd "$app" && dotnet new hardslice-command --project "src/$app_name/$app_name.csproj" --module Catalog01 --name "$slice" "${hive[@]}" 2>&1)" \
      || { printf '%s\n' "$output" >&2; exit 1; }
    register_slice hardslice-command "$output"
    complete_command Catalog01 "$slice"
  done

  echo "==> Copying Catalog01 to Catalog02..Catalog$(printf '%02d' "$modules")" >&2
  for number in $(seq 2 "$modules"); do
    module="$(printf 'Catalog%02d' "$number")"
    local folder
    for folder in "src/$app_name/Features" "tests/$app_name.Tests/Features" "tests/$app_name.IntegrationTests/Features"; do
      [[ -d "$app/$folder/Catalog01" ]] || continue
      cp -R "$app/$folder/Catalog01" "$app/$folder/$module"
      find "$app/$folder/$module" -name 'Catalog01*' -exec bash -c 'mv "$1" "${1%/*}/$(basename "$1" | sed "s/Catalog01/$2/")"' _ {} "$module" \;
      find "$app/$folder/$module" -type f -name '*.cs' -exec sed -i "s/Catalog01/$module/g; s/catalog01/${module,,}/g" {} +
    done
    output="$(printf '%s\n' "Manual instructions: Register the module in src/$app_name/Program.cs:" \
      "using $app_name.Features.$module;" "builder.Services.Add${module}Module();" "app.Map${module}Module();")"
    register_module "$output"
  done
  solutions=("$app")
}

if [[ ${#solutions[@]} -eq 0 ]]; then
  generate_measure_app
fi

integration_project() {
  local found
  found="$(find "$1/tests" -maxdepth 2 -name '*.IntegrationTests.csproj' | head -n 1)"
  [[ -n "$found" ]] || { echo "error: $1 has no tests/<App>.IntegrationTests project." >&2; exit 1; }
  printf '%s\n' "$found"
}

for solution in "${solutions[@]}"; do
  echo "==> Building $solution" >&2
  (cd "$solution" && dotnet build > "$work/build.log" 2>&1) || { tail -n 40 "$work/build.log" >&2; exit 1; }
done

results="$work/results"
mkdir -p "$results"
for run in $(seq 1 "$runs"); do
  index=0
  for solution in "${solutions[@]}"; do
    index=$((index + 1))
    project="$(integration_project "$solution")"
    report="$results/solution$index-run$run.xml"
    host_starts="$(dirname "$project")/bin/Debug/net10.0/host-starts.log"
    rm -f "$host_starts"
    echo "==> Run $run of $runs: integration tests of $solution" >&2
    # dotnet test runs the tests in a child process: the CPU time of time(1) includes the children it waited for.
    if ! (cd "$solution" && HARDSLICE_HOST_STARTS=1 /usr/bin/time -f '%e %U %S' -o "$results/solution$index-run$run.time" \
      dotnet test --project "$project" --no-build --report-xunit-xml --report-xunit-xml-filename "solution$index-run$run.xml" \
      --results-directory "$results" > "$results/solution$index-run$run.log" 2>&1); then
      tail -n 60 "$results/solution$index-run$run.log" >&2
      echo "error: the integration tests of $solution failed at run $run." >&2
      exit 1
    fi
    if [[ -f "$host_starts" ]]; then
      mv "$host_starts" "$results/solution$index-run$run.hosts"
    fi
  done
done

measurement="$(python3 - "$results" "$runs" "${solutions[@]}" <<'PYTHON'
import pathlib, re, statistics, subprocess, sys
import xml.etree.ElementTree as ElementTree

results = pathlib.Path(sys.argv[1])
runs = int(sys.argv[2])
solutions = sys.argv[3:]
lines = ["| Solution | Run | Wall (s) | CPU (s) | Cases | Sum of cases (s) | Median (s) | P90 (s) | Cases >= 3 s | Hosts started | Their starts (s) |",
         "|---|---|---|---|---|---|---|---|---|---|---|"]
summary = []
for index, solution in enumerate(solutions, start=1):
    name = pathlib.Path(solution).name
    walls, cpus = [], []
    for run in range(1, runs + 1):
        wall, user, system = (float(value) for value in (results / f"solution{index}-run{run}.time").read_text().split()[-3:])
        times = [float(test.get("time", "0")) for test in ElementTree.parse(results / f"solution{index}-run{run}.xml").iter("test")]
        times.sort()
        p90 = times[min(len(times) - 1, int(len(times) * 0.9))]
        slow = sum(1 for time in times if time >= 3)
        hosts_file = results / f"solution{index}-run{run}.hosts"
        starts = [float(line) / 1000 for line in hosts_file.read_text().split()] if hosts_file.exists() else None
        hosts = f"{len(starts)} | {sum(starts):.1f}" if starts is not None else "- | -"
        walls.append(wall)
        cpus.append(user + system)
        lines.append(f"| {name} | {run} | {wall:.1f} | {user + system:.1f} | {len(times)} | {sum(times):.1f} | {statistics.median(times):.2f} | {p90:.2f} | {slow} | {hosts} |")
    sources = subprocess.run(["git", "grep", "-c", "--no-index", "new AppFactory(", "--", "tests"], cwd=solution, capture_output=True, text=True).stdout
    factories = sum(int(line.rsplit(":", 1)[1]) for line in sources.splitlines() if line.endswith(tuple("0123456789")))
    summary.append(f"- {name}: median wall {statistics.median(walls):.1f} s, median CPU {statistics.median(cpus):.1f} s over {runs} runs, {factories} `new AppFactory(` in its tests.")
print("\n".join(lines + [""] + summary))
PYTHON
)"

printf '%s\n' "$measurement"
if [[ -n "$output" ]]; then
  printf '%s\n' "$measurement" > "$output"
fi
