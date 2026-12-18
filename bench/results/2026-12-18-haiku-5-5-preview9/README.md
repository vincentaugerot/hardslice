# Third results: Claude Haiku 5.5 on 0.3.0-preview.9, 18 December 2026

15 runs of configuration C, guidance and checks: the same three sequences of five tasks as before, with `claude-haiku-5-5` at medium effort, on packages built from the commit `838a2e5` before their publication. They are compared with the 15 runs of C of the [second series](../2026-12-17-haiku-5-5/README.md), on `0.3.0-preview.7`. The protocol, and how it is read whatever it shows, were frozen in [series/haiku-5-5-preview9.md](../../series/haiku-5-5-preview9.md) before the first run. [measures.md](measures.md) holds every run of both, and [measures.json](measures.json) the same data in full.

## In short

- **The quality held.** No design violation after T5, no regression, and 15 tasks of 15 succeed.
- **The shorter guidance did not lower the cost.** A sequence cost 1.76, 1.97 and 2.02 USD, against 1.71, 1.79 and 1.60. The total went from 5.09 to 5.74 USD, 13% more. By the rule decided before the runs, the difference is not clear, but it leans to the wrong side, by a narrow margin: the cheapest new sequence is 0.03 USD under the most expensive earlier one.
- **The two more tasks that succeed come from the generated code, not from the guidance.** Without the hidden test that this version fixes, both versions succeed in 15 tasks of 15.
- **Without any hook, the agent ran the check by itself in the 15 runs**, and each run ended on a check that passed.
- **No diagnostic of a HardSlice rule appears in what the agent received during the 15 runs.** The checks that failed did so on a compilation error, a failed test or a marker left by a generator.

By the table decided before the runs, this means: publish `0.3.0-preview.9`, without promising any saving.

## The sequences

Each cell lists the sequences s1, s2 and s3. A difference is clear only when the three sequences of one version do not overlap with the three of the other.

| After the fifth task | C on 0.3.0-preview.7 | C on 0.3.0-preview.9 | Difference |
|---|---|---|---|
| **Design violations**, the main criterion | 0 / 0 / 0 | 0 / 0 / 0 | no clear difference |
| Form violations | 0 / 0 / 0 | 0 / 0 / 0 | no clear difference |
| Tasks that succeed, of five | 5 / 4 / 4 | 5 / 5 / 5 | no clear difference |
| The same, without the hidden test of the offset | 5 / 5 / 5 | 5 / 5 / 5 | no clear difference |
| Regressions | 0 / 0 / 0 | 0 / 0 / 0 | no clear difference |
| Hidden tests that fail at the end | 0 / 1 / 1 | 0 / 0 / 0 | no clear difference |
| Cost, in USD at list price | 1.71 / 1.79 / 1.60 | 1.76 / 1.97 / 2.02 | no clear difference |
| Turns | 228 / 214 / 219 | 246 / 229 / 270 | clearly higher |
| Input tokens, in millions, cached ones included | 21.8 / 22.5 / 20.9 | 22.2 / 25.8 / 28.0 | no clear difference |
| Output tokens, in thousands | 258 / 284 / 247 | 307 / 284 / 306 | no clear difference |
| Minutes, exploratory | 39.6 / 39.8 / 36.3 | 38.0 / 33.6 / 42.1 | no clear difference |
| New test methods | 132 / 121 / 122 | 143 / 134 / 139 | clearly higher |
| Copies between slices, exploratory | 2 / 1 / 1 | 3 / 2 / 2 | no clear difference |
| Copied lines, exploratory | 30 / 19 / 25 | 41 / 20 / 21 | no clear difference |

The turns are clearly higher by one turn: 229 against 228 for the closest two sequences.

C has the checks, so its build fails on a violation. Its zero stays in part a property of the configuration. What this series adds is that nothing forced the agent to run them any more.

## The hidden test of the offset

With `0.3.0-preview.7`, the two failures of C were the same hidden test of T1, a period given with the offset `+05:00`, which the API answered with 500. It passes in the three sequences now. The handlers that the agent wrote in T1 still pass the instants to the query without converting them, in the three sequences. `UtcParametersInterceptor`, which this version adds to the generated code, converts them. The guidance has no part in it.

## Why the cost did not go down

This part was not decided before the runs. It explains the figures, and proves nothing by itself.

**The guidance is smaller in the context.** The first call of a run sends about 20,800 tokens instead of 25,100, 17% less.

**The price depends on the size of the context.** At list price, Haiku 5.5 costs five times more for a call whose prompt exceeds 100,000 tokens, cache reads and output included. In both series, about nine tenths of the cost come from those calls. A run that stays under the limit costs about 0.03 USD, and the longest one 1.12 USD.

| Whole series | 0.3.0-preview.7 | 0.3.0-preview.9 |
|---|---|---|
| Calls to the model | 563 | 627 |
| of which over 100,000 tokens | 364 | 385 |
| Cost, in USD | 5.09 | 5.74 |

**The short tasks cost less and the long ones more.** What fills the context of a long task is the code it reads, the output of its commands and its own edits, much more than the guidance.

| Cost of each task, in USD, for s1, s2 and s3 | 0.3.0-preview.7 | 0.3.0-preview.9 | Total |
|---|---|---|---|
| T1, room schedule | 0.04 / 0.04 / 0.11 | 0.03 / 0.03 / 0.03 | 0.19 to 0.09 |
| T2, partial refund | 0.26 / 0.42 / 0.30 | 0.37 / 0.28 / 0.30 | 0.98 to 0.96 |
| T3, reschedule | 0.29 / 0.16 / 0.18 | 0.17 / 0.15 / 0.14 | 0.64 to 0.46 |
| T4, rooms and availability | 0.64 / 0.81 / 0.62 | 0.52 / 1.12 / 0.67 | 2.07 to 2.31 |
| T5, access control | 0.48 / 0.35 / 0.38 | 0.67 / 0.39 / 0.88 | 1.21 to 1.93 |

**The agent verified its work more by itself.** Outside `scripts/check.sh`, it ran `dotnet build` or `dotnet test` in 90 commands instead of 24. With `0.3.0-preview.7`, a hook compiled after each edit and another ran the check at the end. This is compatible with the end of the hooks, but the series cannot attribute it: the guidance changed at the same time.

## What the agent ran and read

| Runs of `scripts/check.sh` by the agent, over 15 runs | 0.3.0-preview.7 | 0.3.0-preview.9 |
|---|---|---|
| Full, without argument | 49 | 0 |
| `--changed` | 0 | 21 |
| `--build` | 3 | 32 |

- **`--changed`** ran at least once in each run, as the guidance asks, and no code was edited after the last one. Ten runs started it once, four twice and one three times. In thirteen runs the last one widened to the full check, because of what the task had changed, and in two, `s3-c-t4` and `s3-c-t5`, it was targeted at one module.
- **Four of the 21 failed, in three runs, each time on a real defect that the agent then fixed.** In `s1-c-t1`, a test of the agent showed that its validator accepted an empty identifier. In `s3-c-t1`, twice in a row, three tests showed a query that Entity Framework Core could not translate, so the endpoint answered 500. In `s2-c-t5`, a test that ships with the application showed that the agent had changed the outbox for every handler, where it wanted to change it for its own. These are the tests of the solution, not the rules of HardSlice.
- **`--build`** failed on compilation errors, and once, in `s2-c-t3`, on `TODO(hardslice):` markers that a generator had left.
- **Sheets of `references/`**: 23 readings in 11 runs of 15, of 10 different sheets. The four runs without any are `s1-c-t2`, `s1-c-t3`, `s2-c-t1` and `s3-c-t3`.

| Sheet | Runs that read it |
|---|---|
| `add-slice`, a response shape that two slices of a module serve | 4 |
| `add-slice`, query filters | 3 |
| `add-aggregate`, value objects | 3 |
| `add-domain-event`, an external effect after the commit | 3 |
| `add-slice`, concurrent commands | 2 |
| `add-aggregate`, child entities | 2 |
| `add-aggregate`, a value object stored in the row of its entity | 2 |
| `add-aggregate`, changing the shape of stored rows | 2 |
| `add-slice`, an HTTP effect of a command | 1 |
| `add-aggregate`, mapping private fields | 1 |

The agent also read one rule sheet, HS016 in `s2-c-t4`, without having met the error. [measures.md](measures.md#checks-started-by-the-agent-and-what-it-read) gives the detail of each run.

## Cases that do not favor HardSlice

- The shorter guidance was expected to lower the cost. It did not, with this model on these tasks.
- The agent takes clearly more turns than with `0.3.0-preview.7`.
- The finding of the second series stands: with Haiku 5.5, configuration A cost 0.88 to 1.02 USD per sequence, about half of what C costs here. A was not run again.
- The rules reported nothing in these 15 runs. What stopped defects were the tests and the compiler.
- When an integration test fails, the check prints the logs of the application with it. In `s2-c-t5`, the agent needed three commands to find the name of the failed test in more than 3,200 lines. In `s3-c-t1`, it ran the whole check again to filter its output.

## Incidents

No run was relaunched, none reached a limit, and no grading failed. The total of 5.74 USD stayed under the limit of 7.

The tools listed two tests to read by hand, both after T2, and neither was weakened. In `s1-c-t2`, a test was renamed to say that a cancellation records its instant, and it gained an assertion. In `s3-c-t2`, the test is unchanged: it is no longer the last of its file, and the tool had counted with it the assertions of the method that follows. No candidate for a bypass was listed.

In three runs, the agent started the check in the background, then tried the `Monitor` tool of Claude Code, which was disabled in its session. It waited with a loop instead.

## What these results do not say

- Which change of the version has which effect. The shorter guidance, the end of the hooks, the removed rules and the dates in UTC came together.
- That the version costs more. The difference is not clear, and three sequences cannot settle a difference of 13%.
- What the version costs with another model. Sonnet 5.5 was not run again, and the price step at 100,000 tokens is that of Haiku 5.5.
- What the guidance alone or no guidance at all gives on `0.3.0-preview.9`. Only C was run.
- That the code has fewer defects, or is cheaper to maintain. Nothing here measures either.
- Anything statistical. Three sequences, one agent, one model, one application, one order of the tasks, written by the team of HardSlice.
