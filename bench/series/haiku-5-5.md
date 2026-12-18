# Second series: Claude Haiku 5.5

Written before its 45 runs, and after the results of the [first series](../results/2026-12-16-sonnet-5-5/README.md), with Claude Sonnet 5.5. [PROTOCOL.md](../PROTOCOL.md) applies whole, except for what this page changes.

## Why

With Sonnet 5.5, the guidance alone kept the design, and the checks had nothing left to catch. That says nothing about a cheaper model. This series asks whether the checks earn their place when the model is less capable, and its answer serves two decisions: which level of check at the end of a turn to recommend for which model, and what the documentation may claim.

## What changes

- The model: `claude-haiku-5-5`, at the same effort, `medium`.
- The launcher stops before a run that could take the total cost above 20 US dollars at list price.

Everything else is the same: Claude Code `2.1.348`, the packages `0.3.0-preview.7`, the starting applications byte for byte, the tasks, their prompts, the hidden tests, the order of the 45 runs, the limits, the tools, the rules and their two classes. C has the checks of `0.3.0-preview.7`, which run in full at the end of a turn. The versions published later are not measured here.

## Questions

1. Does the guidance alone (B) keep the design with Haiku 5.5, as it did with Sonnet 5.5?
2. What do the checks of C stop, that B lets through?
3. Do the guidance and the checks change the tasks that succeed and the regressions?
4. What does each configuration cost, in money, time and turns?

## How it is read

Decided before the runs:

| What the runs show | What it supports |
|---|---|
| B ends without any design violation in the three sequences | The guidance is enough on these tasks for this model too. Nothing here supports a stricter level for a cheaper model. |
| B ends with design violations in the three sequences, and C with none | The checks catch what the guidance lets through with this model. |
| B ends with design violations in one or two sequences | No clear difference. It is reported as a possible effect that three sequences cannot settle. |
| C succeeds in clearly fewer tasks than B, or costs clearly more | The checks have a price with this model, stated next to what they catch. |

- The zero of C stays a property of the configuration. What counts for question 2 is what B lets through, and what the checks of C stopped on the way: each refusal of the end hook and each failed check in the traces is read, and listed with its cause. A compilation error or a failed unit test is not counted as the work of a HardSlice rule.
- The cost of a configuration is also given per task that succeeds.
- The main comparison is between A, B and C of this series. Comparing with Sonnet 5.5 is exploratory: the two series ran on different days, on a shared machine, with a base image of the .NET SDK that may have changed. Durations are not compared between the series.
- No sequence is added after the results are known, whatever they show.
- The results are published as they are, flat or unfavorable ones included.
