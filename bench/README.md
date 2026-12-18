# Benchmark: what the guidance and the checks of HardSlice change

Does an agent let the design of an application drift, and does HardSlice prevent it, at what price? The same agent delivers the same five business requests one after the other, each on the code that the previous one left, in three configurations of an application that HardSlice generated: without its guidance nor its checks, with its guidance alone, and with both.

This is a first, reduced version: one agent, one model, one application, three sequences. [PROTOCOL.md](PROTOCOL.md) says what is measured, how a run is judged, and what the results cannot show.

The first results, with Claude Sonnet 5.5, are in [results/2026-12-16-sonnet-5-5](results/2026-12-16-sonnet-5-5/README.md). The same runs with Claude Haiku 5.5, the second series, are in [results/2026-12-17-haiku-5-5](results/2026-12-17-haiku-5-5/README.md).

| Path | Content |
|---|---|
| [PROTOCOL.md](PROTOCOL.md) | The configurations, the limits, the measures, the analysis, decided before the runs. |
| `tasks/<task>/prompt.md` | The request, as the agent receives it. |
| `tasks/<task>/about.md` | Why the task is representative, and the shortcuts it allows. |
| `tasks/<task>/acceptance.py` | The hidden acceptance tests, through the HTTP API only. |
| `tasks/<task>/reference/` | The files of a solution that passes them, over the reference of the previous task. |
| `configs/` | `make.py` derives A and B from C. [removals.md](configs/removals.md), `a.diff` and `b.diff` show each removal. |
| `series/` | The protocol of each series after the first: what it changes, and how it is read, decided before its runs. |
| `docker/` | The images, one per configuration, with their pinned versions. |
| `run.py` | Runs and grades, one run after the other, and resumes after an interruption. |
| `tools/` | `grade.py` grades a solution: build, tests, hidden tests, violations, changes. `duplication.py` finds the copies between slices. |
| `results/` | The results of each series, with every run. |
| `analyze.py` | Writes the tables from the recorded runs. `rules.json` says which rules are about design and which about form. |

## Run it

On Linux with Docker, Python 3, and a Claude Code login:

```bash
bench/docker/build.sh /var/tmp/hsbench                      # the images and the starting applications
python3 bench/run.py witness /var/tmp/hsbench               # what the agent sees in each configuration
python3 bench/run.py reference /var/tmp/hsbench             # the references, one on top of the other
python3 bench/run.py pilot /var/tmp/hsbench                 # the first two tasks in configuration A, never counted
python3 bench/run.py schedule <seed>                        # the order of the 45 runs, written once
python3 bench/run.py run /var/tmp/hsbench                   # the 45 runs, resumed where they stopped
python3 bench/analyze.py /var/tmp/hsbench/runs
```

Another series runs the same tasks in the same order with another model, from the same starting applications, in a work folder of its own:

```bash
bench/docker/build.sh /var/tmp/hsbench-haiku /var/tmp/hsbench/apps
BENCH_MODEL=claude-haiku-5-5 BENCH_MAX_COST=20 python3 bench/run.py run /var/tmp/hsbench-haiku
```

The work folder stays outside the repository. The launcher gives the container the access token of the local Claude Code login through its environment, and replaces it in every file it keeps.
