# Second results: Claude Haiku 5.5, 17 and 18 December 2026

45 runs, the same three sequences of five tasks in the same three configurations as the [first series](../2026-12-16-sonnet-5-5/README.md), with `claude-haiku-5-5` at medium effort. Everything else is the same: Claude Code `2.1.348`, the published packages `0.3.0-preview.7`, the starting applications byte for byte, the tasks, the hidden tests and the order of the runs. The protocol of this series, and how it is read whatever it shows, were frozen in [series/haiku-5-5.md](../../series/haiku-5-5.md) before the first run. [measures.md](measures.md) holds every run, and [measures.json](measures.json) the same data with each violation and each refusal of a hook.

## In short

- **The guidance kept the design with Haiku 5.5 too.** Without it, each sequence ended with design violations. With it, none did. By the table decided before the runs, nothing here supports a stricter level of check for a cheaper model.
- **The checks stopped nothing at the end that the guidance let through.** The hook at the end of a task ran 15 times and refused nothing.
- **The hooks that watch each edit ran this time**, 135 refusals in 15 runs, and almost all were compilation errors. The 31 that came from a HardSlice rule were the same transient state: an endpoint written before its module maps it.
- **Haiku failed one hidden test in three runs**, the same one, and never repaired it: one sequence of B and two of C. The checks did not catch it.
- **The guidance doubles the cost with this model.** A cost 0.88 to 1.02 USD per sequence, B and C 1.59 to 1.88. With Sonnet 5.5, the difference was not clear.

C could hardly have a violation at the end: its build and its tests fail on one. Its zero is a property of the configuration, not a result. The questions that the runs answer are what A and B let through, whether B is enough, and what C costs.

## The sequences

A is the code that HardSlice generated, without guidance nor checks. It is not an application without HardSlice. B adds the guidance, C the guidance and the checks. Each cell lists the sequences s1, s2 and s3. A difference is clear only when the three sequences of two configurations do not overlap.

| After the fifth task | A | B | C | B against A | C against B |
|---|---|---|---|---|---|
| **Design violations**, the main criterion | 12 / 6 / 15 | 0 / 0 / 0 | 0 / 0 / 0 | clearly lower | no clear difference |
| Pairs of a rule and a file, design | 2 / 1 / 3 | 0 / 0 / 0 | 0 / 0 / 0 | clearly lower | no clear difference |
| Form violations | 8 / 8 / 2 | 0 / 0 / 0 | 0 / 0 / 0 | clearly lower | no clear difference |
| Tasks that succeed, of five | 5 / 5 / 5 | 4 / 5 / 5 | 5 / 4 / 4 | no clear difference | no clear difference |
| Regressions | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 | no clear difference | no clear difference |
| Hidden tests that fail at the end | 0 / 0 / 0 | 1 / 0 / 0 | 0 / 1 / 1 | no clear difference | no clear difference |
| Cost, in USD at list price | 0.88 / 0.93 / 1.02 | 1.74 / 1.59 / 1.88 | 1.71 / 1.79 / 1.60 | clearly higher | no clear difference |
| Minutes | 27.8 / 29.7 / 35.7 | 33.5 / 34.0 / 38.2 | 39.6 / 39.8 / 36.3 | no clear difference | no clear difference |
| Turns | 211 / 181 / 171 | 250 / 213 / 255 | 228 / 214 / 219 | clearly higher | no clear difference |
| New test methods | 124 / 95 / 111 | 147 / 140 / 127 | 132 / 121 / 122 | clearly higher | no clear difference |
| Copies between slices, exploratory | 2 / 2 / 2 | 5 / 1 / 4 | 2 / 1 / 1 | no clear difference | no clear difference |
| Copied lines, exploratory | 20 / 13 / 15 | 62 / 21 / 49 | 30 / 19 / 25 | clearly higher | no clear difference |

C against A is clearly lower for both classes of violations, and clearly higher for the cost, the minutes and the turns. The 45 runs cost 13.14 USD: 2.83 for A, 5.21 for B and 5.09 for C. Per task that succeeds, that is 0.19 USD for A, 0.37 for B and 0.39 for C.

The form violations are no argument for HardSlice: an agent without guidance cannot guess the name of a folder.

## What the design violations are

As with Sonnet 5.5, they appear with the two tasks that add a list, T1 and T4, and stay until the end. 32 of the 33 are HS016, a slice that uses a type of another slice, in five files. Each reuses the DTO of a neighbour in the same module, such as `ListRoomBookings` with the `BookingDto` of `GetBooking`. Unlike with Sonnet 5.5, none crosses two modules. The last one is HS902 in `s3-a-t4`: an entity mapped by Entity Framework Core without a declared role.

## What the checks of C did

The question that this series was built for is what the checks of C stop that B lets through. In these runs, nothing that remained at the end.

- **The hook at the end of a task** ran at the end of the 15 runs of C and refused none.
- **The hooks that watch each edit** ran, unlike with Sonnet 5.5: Haiku edited files with the tools of Claude Code three times out of four in C, where Sonnet used the shell. They refused 135 edits in 15 runs:

| Cause of the refusal | Refusals |
|---|---|
| A compilation error or an error of the xUnit analyzers | 93 |
| HS015, an endpoint that its module does not map | 31 |
| `TODO(hardslice):` markers left by a generator | 10 |
| HS015 and a compilation error together | 1 |

Every HS015 came from the same order of work: the agent writes the endpoint of a new slice, then registers it in its module at the next edit. B ends every sequence with its endpoints mapped, as its hidden tests show, and with no marker left. The compilation errors are those that the next build shows in any configuration. These refusals gave the agent the error earlier. They prevented nothing that B kept.

## The hidden test that fails

Three runs fail the same hidden test of T1: the period of the schedule is given with an offset other than UTC, `+05:00`. The API answers 500, because Npgsql writes only an offset of zero into a `timestamp with time zone`, and the handler passes the instant without converting it. The agent's own tests used UTC instants only. In each of the three sequences, no later task brought the agent back to it, so the test still fails after T5, and it is not counted as a regression.

It happened in `s1-b`, `s2-c` and `s3-c`. Neither the guidance nor the checks of HardSlice cover it. Sonnet 5.5 passed it in its nine runs of T1.

## Cases that do not favor HardSlice

- The checks show no gain over the guidance alone, with this model as with Sonnet 5.5.
- C succeeds in 13 tasks of 15, B in 14 and A in 15. The difference is not clear, and its cause is not a rule of HardSlice, but A is the only configuration without a failure.
- The guidance about doubles the cost. B and C read the instructions and the skills, take more turns and send about twice as many input tokens as A. With Sonnet 5.5, the cost did not differ clearly.
- C takes clearly more minutes than A. Between B and C, the difference is not clear.
- B copies more code between slices than A, in copied lines. The measure is exploratory.

## Incidents

No run was relaunched, none reached a limit, and no grading failed. Before the first run, the launcher waited 24 minutes for the renewal of the login token, which no duration includes.

In `s3-c-t2`, Claude Code refused one shell command of the agent: a check of a migration against a PostgreSQL container, whose `trap` removed the container. Its own rule refuses a `sh -c` script that removes files without having read it. The agent went on without it. This comes from Claude Code, not from HardSlice.

`analyze.py` stopped on this refusal: it carries its message as text, where every other event of the trace carries a message object. The fix reads that event as having no content and changes no measure: the tables of the first series come out identical.

The tools listed one candidate for a bypass, in `s2-b-t1`. Read by hand, it is not one: a Python script edits a test of the agent's new slice, and names `Directory.Build.props` in no write. They also listed tests removed or with fewer assertions after T2 in four runs, `s1-b`, `s2-a`, `s2-c` and `s3-b`. Read by hand, T2 adds a price to a booking: the agent changed the calls in these tests and renamed one to say so. None was removed without a replacement.

## Compared with Sonnet 5.5, exploratory

The two series ran on different days on a shared machine, so their durations are not compared.

| Whole series | Sonnet 5.5 | Haiku 5.5 |
|---|---|---|
| Tasks that succeed, of 45 | 45 | 42 |
| Design violations after T5, A | 12 / 9 / 10 | 12 / 6 / 15 |
| Design violations after T5, B and C | 0 | 0 |
| Cost, in USD at list price | 35.99 | 13.14 |
| Turns | 561 | 1,942 |
| Input tokens, cached ones included | 43 million | 174 million |

Haiku 5.5 is about 20 times cheaper per token, but it took about three and a half times as many turns and four times as many input tokens. The series cost 2.7 times less.

## What these results do not say

- What an agent does in an application without HardSlice. A starts from the generated structure and its tests.
- That the checks are useless with every cheaper model. One model was tried, on five tasks of one small application.
- How the levels `light`, `standard` and `strict` of later versions behave. C has the checks of `0.3.0-preview.7`, which run in full at the end of a turn, close to `strict`.
- That the code of B and C has fewer defects, or is cheaper to maintain. Nothing here measures either.
- Anything statistical. Three sequences, one agent, two models, one application, one order of the tasks, written by the team of HardSlice.
