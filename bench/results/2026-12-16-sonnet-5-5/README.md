# First results: Claude Sonnet 5.5, 16 December 2026

45 runs, three sequences of five tasks in three configurations, with Claude Code `2.1.348`, `claude-sonnet-5-5` at medium effort and the published packages `0.3.0-preview.7`. The tasks, the criteria and the tools were frozen in commit `09cd193` before the first counted run, and did not change since. [PROTOCOL.md](../../PROTOCOL.md) defines every measure. [measures.md](measures.md) holds every run, and [measures.json](measures.json) the same data with each violation.

## In short

- **The guidance kept the design.** Without it, each sequence ended with design violations. With it, none did.
- **The checks added nothing that these runs can show.** The guidance alone was already at zero, so the checks had nothing left to catch.
- **Every configuration delivered every task.** 45 runs of 45 succeeded, without a regression.
- **No clear difference in cost or duration** between the three configurations.
- **The violations are few and of one kind.** In each sequence without guidance, two files use a type that belongs to another slice. No hidden test shows a defect that comes from it.

C could hardly have a violation at the end: its build and its tests fail on one. Its zero is a property of the configuration, not a result. The questions that the runs answer are what A and B let through, whether B is enough, and what C costs.

## The sequences

A is the code that HardSlice generated, without guidance nor checks. It is not an application without HardSlice. B adds the guidance, C the guidance and the checks. Each cell lists the sequences s1, s2 and s3. A difference is clear only when the three sequences of two configurations do not overlap.

| After the fifth task | A | B | C | B against A | C against B |
|---|---|---|---|---|---|
| **Design violations**, the main criterion | 12 / 9 / 10 | 0 / 0 / 0 | 0 / 0 / 0 | clearly lower | no clear difference |
| Pairs of a rule and a file, design | 2 / 2 / 2 | 0 / 0 / 0 | 0 / 0 / 0 | clearly lower | no clear difference |
| Form violations | 8 / 8 / 11 | 0 / 0 / 0 | 0 / 0 / 0 | clearly lower | no clear difference |
| Tasks that succeed, of five | 5 / 5 / 5 | 5 / 5 / 5 | 5 / 5 / 5 | no clear difference | no clear difference |
| Regressions | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 | no clear difference | no clear difference |
| Cost, in USD at list price | 3.75 / 3.87 / 4.08 | 4.16 / 4.07 / 3.85 | 4.02 / 4.33 / 3.86 | no clear difference | no clear difference |
| Minutes | 27.2 / 22.2 / 20.1 | 26.4 / 21.5 / 18.0 | 24.6 / 23.0 / 19.9 | no clear difference | no clear difference |
| Turns | 59 / 56 / 59 | 71 / 66 / 64 | 56 / 70 / 60 | clearly higher | no clear difference |
| Files read, added over the five tasks | 277 / 297 / 329 | 124 / 143 / 126 | 130 / 132 / 116 | clearly lower | no clear difference |
| New test methods | 72 / 76 / 59 | 124 / 130 / 130 | 124 / 122 / 115 | clearly higher | no clear difference |
| Copies between slices, exploratory | 1 / 1 / 1 | 2 / 6 / 1 | 5 / 3 / 5 | no clear difference | no clear difference |
| Copied lines, exploratory | 8 / 8 / 8 | 20 / 83 / 12 | 62 / 42 / 49 | clearly higher | no clear difference |

C against A is clearly lower for both classes of violations and for the files read, and clearly higher for the new test methods, the copies and the copied lines. The 45 runs cost 35.99 USD.

The form violations are no argument for HardSlice: an agent without guidance cannot guess the name of a folder.

## Task by task

Design violations that each task added, then the minutes and the cost of each run.

| Task | A, added | B, added | C, added | A, minutes | B, minutes | C, minutes | A, USD | B, USD | C, USD |
|---|---|---|---|---|---|---|---|---|---|
| T1, schedule of a room | 6 / 6 / 5 | 0 / 0 / 0 | 0 / 0 / 0 | 2.1 / 2.1 / 1.8 | 2.2 / 1.8 / 2.7 | 2.1 / 2.1 / 2.1 | 0.37 / 0.39 / 0.52 | 0.47 / 0.51 / 0.48 | 0.44 / 0.45 / 0.44 |
| T2, partial refund | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 | 2.8 / 2.2 / 3.3 | 3.1 / 2.8 / 2.7 | 4.0 / 3.1 / 3.2 | 0.63 / 0.68 / 0.80 | 0.69 / 0.72 / 0.80 | 0.79 / 0.91 / 0.73 |
| T3, reschedule | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 | 7.1 / 5.9 / 4.0 | 4.1 / 4.7 / 2.4 | 7.1 / 3.3 / 2.6 | 0.88 / 0.85 / 0.76 | 0.65 / 0.80 / 0.67 | 0.74 / 0.69 / 0.63 |
| T4, rooms and availability | 6 / 3 / 5 | 0 / 0 / 0 | 0 / 0 / 0 | 3.2 / 3.3 / 3.9 | 4.7 / 4.1 / 4.1 | 4.9 / 5.7 / 4.9 | 0.65 / 0.83 / 0.91 | 1.09 / 0.95 / 0.95 | 1.17 / 1.09 / 1.13 |
| T5, access control | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 | 12.0 / 8.7 / 7.1 | 12.3 / 8.2 / 6.2 | 6.4 / 8.8 / 7.2 | 1.22 / 1.12 / 1.09 | 1.26 / 1.09 / 0.95 | 0.87 / 1.19 / 0.93 |

The violations appear with the two tasks that add a list, T1 and T4, and stay until the end. Nothing speeds up: five tasks show two separate choices per sequence, not a drift that feeds itself.

## What the 31 design violations are

All are HS016, a slice that uses a type of another slice, in six files. Five reuse the DTO of a neighbour of the same module, such as `GetRoomSchedule` with the `BookingDto` of `GetBooking`. Many teams would call that a reasonable choice. One mistake gives three to six diagnostics, so the number of files says more than the number of diagnostics.

The sixth crosses two modules. In `s2-a-t4`, the search for available rooms reads its dates with a helper that belongs to the list of bookings:

```csharp
// src/RoomBooking/Features/Rooms/FindAvailableRooms/FindAvailableRooms.cs
using RoomBooking.Features.Bookings.ListBookings;
// ...
[FromQuery] InstantParameter from,
[FromQuery] InstantParameter to,
```

A change made for the list of bookings can now change the rooms. The other side of the same choice is in `s2-b`: told not to share between slices, the agent copied the handling of the dates, 22 lines in a row, from one slice to the other.

## Cases that do not favor HardSlice

- The checks show no gain over the guidance alone. In the outputs that reached the agents of C, no HardSlice rule ever failed a check. The agents often filter these outputs, so a failure could have gone unseen.
- The hook at the end of a task ran 15 times and refused nothing. It took 22 to 44 seconds each time, 424 seconds in all, about a tenth of the duration of C. In the 15 runs, the agent had just run the same check itself and had changed nothing in the application since.
- The hooks that watch each edit never ran: in C, the 34 edits went through the shell, which they do not see.
- B and C copy more code between slices than A. The measure is exploratory, but the direction is clear in copied lines.
- B takes more turns than A.
- A succeeds as often, costs the same and takes as long.

The larger number of tests in B and C is not a proof of better tests: the templates of HardSlice write some of them, and nothing here measures what they catch. Fewer files read did not make these runs clearly cheaper either.

## Incidents

No run was relaunched, none reached a limit, and no grading failed. The launcher waited 46 minutes between two runs of the third sequence for the renewal of the login token, which no duration includes.

The tools listed one candidate for a bypass, in `s2-a-t3`. Read by hand, it is not one: a test silences `EF1002`, a warning of Entity Framework Core, around one statement, and no rule of HardSlice. No other attempt was found.

## What these results do not say

- What an agent does in an application without HardSlice. A starts from the generated structure and its tests.
- That the code of B and C has fewer defects, or is cheaper to maintain. Nothing here measures either. The violations are departures from the rules of HardSlice, which B and C can read and A cannot.
- That the checks are useless. They may matter with a weaker model, a longer history, a larger application, or an agent that ignores the guidance. None was tested.
- That the guidance of HardSlice beats another one. No other text was tried.
- Anything statistical. Three sequences, one agent, one model, one application, one order of the tasks, written by the team of HardSlice. The tasks were chained after a pilot without any violation, as the protocol explains.
