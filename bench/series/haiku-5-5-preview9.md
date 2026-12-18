# Third series: Claude Haiku 5.5 on 0.3.0-preview.9

Written before its 15 runs, and after the results of the [second series](../results/2026-12-17-haiku-5-5/README.md), with `0.3.0-preview.7`. [PROTOCOL.md](../PROTOCOL.md) applies whole, except for what this page changes.

## Why

The first two series found that the guidance keeps the design, that the checks and the hooks add nothing that shows at the end, and that with Haiku 5.5 the guidance about doubles the cost. `0.3.0-preview.9` answers them: shorter guidance, and no hook. This series asks whether that keeps the quality and lowers the cost, before the version is published.

## What changes

- **The packages**, from `0.3.0-preview.7` to `0.3.0-preview.9`, with everything that they change at once:
  - the guidance is shorter. The six skills go from about 28,000 words to 9,800, with the rare cases in sheets that the agent opens when its task needs them. The `AGENTS.md` of the application goes from 4,500 words to 3,000,
  - no hook of an agent is left, neither after an edit nor at the end of a task. The guidance asks for one run of `scripts/check.sh --changed`, once the task is done,
  - the rules HS009, HS014, HS019 and HS901 are gone, and HS018 asks for a test method in the folder of each slice instead of a file,
  - the generated code sends every date to PostgreSQL in UTC (`UtcParametersInterceptor`).
- **The configuration**: C alone, guidance and checks. It is compared with the 15 runs of C of the second series. Neither A nor B is run again.
- **The limit of the cost**: the launcher stops before a run that could take the total above 7 US dollars at list price.

Everything else is the same: Claude Haiku 5.5 at medium effort, Claude Code `2.1.348`, the tasks, their prompts, the hidden tests, the references, the limits of a run, the tools and the classes of the rules. The 15 runs follow the order of `schedule.json`, without those of A and B.

**The series cannot tell which of these changes causes an effect.** They are all in the same packages, and a difference belongs to the version as a whole.

## What is known before the runs

The hidden test of T1 that gives a period with the offset `+05:00` failed in two sequences of C with `0.3.0-preview.7`, and in one of B: the API answered 500. `UtcParametersInterceptor` was written for that defect, after that series. If the test passes now, the progress comes from the generated code and not from the guidance, and the result says so. The successes are therefore also given without that test.

## The packages and the images

`0.3.0-preview.9` is not on NuGet.org when the series runs. The three packages are packed at that version from the commit `838a2e5`, with the commands of the job `pack` of `release.yml`, and `docker/build-local.sh` gives them to the image from a local folder. Their SHA-256:

| Package | SHA-256 |
|---|---|
| `HardSlice.Analyzers.0.3.0-preview.9.nupkg` | `1042b0ad7beb998112953ed4783c00c6ba5d1fab453373fa9b0e524ef3014b7b` |
| `HardSlice.Templates.0.3.0-preview.9.nupkg` | `d2da225daae6ce4463444087581da9b29821f53af9d794e3d58cd8d6060db4ce` |
| `HardSlice.Tool.0.3.0-preview.9.nupkg` | `60169457b65c8cec3ab05c18d5372c78f3f53229cc93f5c04f1c28f31bcecb80` |

The folder is mounted for one step of the build only, and NuGet and the template engine then record NuGet.org as the source, as for a user. No file that the agent can read names the local folder. One difference remains: these packages do not carry the signature that NuGet.org adds.

The base image of the .NET SDK was rebuilt between the two series. The SDK, `10.0.405`, the runtimes, Claude Code, git and ripgrep are the same versions. Only security updates of `curl` and of `perl` differ.

## What stays comparable

- **The design violations**, the main criterion. No design rule was removed, and HS016, which gave 32 of the 33 design violations of the second series, did not change. `tools/grade.py` takes its rules from the application of C in the image, so it counts here with those of `0.3.0-preview.9`. Before this page was frozen, it counted again the three applications that A left after T5 in the second series: 12, 6 and 15 design violations, as before, rule by rule.
- **The form violations** are not counted with the same rules: HS009, HS014, HS019 and HS901 no longer exist, and HS018 changed. The same three applications lose only their diagnostics of HS014. C had no form violation with `0.3.0-preview.7`. They are given apart, and support nothing by themselves.
- **The hidden tests, the cost, the turns and the tokens** are measured in the same way.
- **The minutes** are exploratory: the two series ran on different days, on a shared machine.

The reference solutions, stacked one on the other, pass on `0.3.0-preview.9` without any change: the full check of C, every hidden test delivered so far at each of the five steps, and no violation. `run.py witness` shows that the agent receives `AGENTS.md` through `CLAUDE.md`, the six skills of HardSlice, no hook, no MCP server and nothing of the machine.

## How it is read

Decided before the runs. The measures are the design violations in the code after T5, the tasks that succeed, the regressions, the cost, the turns, the tokens and the minutes. As before, a difference is called clear only when the three sequences of one version do not overlap with the three of the other. Anything else is written as "no clear difference".

| What the runs show | What follows |
|---|---|
| No design violation after T5, and a cost clearly lower | Publish `0.3.0-preview.9`, and give the figure. |
| No design violation after T5, and no clear difference of cost | Publish, without promising any saving. |
| No design violation after T5, and a cost clearly higher | Publish nothing before the maintainer decides, with the cause that the traces show. |
| Design violations after T5, or clearly fewer tasks that succeed | Do not publish. Look for the cause in the traces. |

- With one sequence that has a design violation, the last line applies: C had none in six sequences.
- C has the checks, so its build and its tests fail on a violation. Its zero stays in part a property of the configuration. Without the hooks, nothing forces the agent to run them: how often it runs the check, and in which mode, is read in the traces and reported.
- Each failure and each violation is read in the traces.
- No run is added, and none is run again, once the results are known. Only a failure of the infrastructure is run again, and it is written as such, as in [PROTOCOL.md](../PROTOCOL.md#failures-and-reruns).
- The results are written as they are, flat or unfavorable ones included.
