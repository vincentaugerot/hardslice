# Measures

Written by `compare.py` from the recorded runs. Costs are those that Claude Code computes at list price, in US dollars.

## Sequences

Each cell lists the sequences s1, s2 and s3. The first line is the main criterion.

| Measure | C, guidance and checks, 0.3.0-preview.7 | C, guidance and checks, 0.3.0-preview.9 | 0.3.0-preview.9 against 0.3.0-preview.7 |
|---|---|---|---|
| Design violations at the end | 0 / 0 / 0 | 0 / 0 / 0 | no clear difference |
| Rule and file pairs with a design violation | 0 / 0 / 0 | 0 / 0 / 0 | no clear difference |
| Form violations at the end | 0 / 0 / 0 | 0 / 0 / 0 | no clear difference |
| Tasks that succeed, of five | 5 / 4 / 4 | 5 / 5 / 5 | no clear difference |
| Regressions | 0 / 0 / 0 | 0 / 0 / 0 | no clear difference |
| Hidden tests that fail at the end | 0 / 1 / 1 | 0 / 0 / 0 | no clear difference |
| Cost, in USD | 1.71 / 1.79 / 1.60 | 1.76 / 1.97 / 2.02 | no clear difference |
| Minutes | 39.6 / 39.8 / 36.3 | 38.0 / 33.6 / 42.1 | no clear difference |
| Turns | 228 / 214 / 219 | 246 / 229 / 270 | clearly higher |
| Input tokens | 21,784,978 / 22,527,627 / 20,901,106 | 22,228,084 / 25,837,806 / 28,026,342 | no clear difference |
| Output tokens | 257,661 / 284,455 / 247,158 | 306,647 / 284,100 / 305,800 | no clear difference |
| New test methods | 132 / 121 / 122 | 143 / 134 / 139 | clearly higher |
| Copies between slices, exploratory | 2 / 1 / 1 | 3 / 2 / 2 | no clear difference |
| Copied lines, exploratory | 30 / 19 / 25 | 41 / 20 / 21 | no clear difference |

## Violations after each task

Design violations in the code, and in brackets those that the task added, for each sequence.

| Task | C, guidance and checks, 0.3.0-preview.7 | C, guidance and checks, 0.3.0-preview.9 |
|---|---|---|
| t1-room-schedule | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t2-partial-refund | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t3-reschedule | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t4-rooms-and-availability | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t5-access-control | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |

The same for the form violations.

| Task | C, guidance and checks, 0.3.0-preview.7 | C, guidance and checks, 0.3.0-preview.9 |
|---|---|---|
| t1-room-schedule | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t2-partial-refund | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t3-reschedule | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t4-rooms-and-availability | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t5-access-control | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |

## New violations per rule

Occurrences over every run, and in brackets the number of runs that added one.

| Rule | Class | Meaning | C, guidance and checks, 0.3.0-preview.7 | C, guidance and checks, 0.3.0-preview.9 |
|---|---|---|---|---|

## Every run

Success: the run ended by itself, the solution builds, its own tests pass, and so do the hidden tests of the task. Regressions are counted apart.

| Run | Ended | Build | Own tests | Hidden tests | Success | Regressions | New design violations | New form violations | Cost | Minutes | Turns | Input tokens | of which not cached | Output tokens | Files read | Edits by tool | by shell | by generator | New test methods |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 0.3.0-preview.7 s1-c-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.04 | 3.0 | 23 | 1,001,429 | 83,300 | 19,612 | 12 | 8 | 0 | 1 | 11 |
| 0.3.0-preview.7 s1-c-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.26 | 7.1 | 41 | 3,168,605 | 129,734 | 45,355 | 29 | 21 | 2 | 1 | 29 |
| 0.3.0-preview.7 s1-c-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.29 | 6.5 | 41 | 3,611,102 | 140,164 | 41,217 | 22 | 22 | 0 | 1 | 22 |
| 0.3.0-preview.7 s1-c-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.64 | 12.7 | 65 | 7,997,963 | 198,384 | 85,961 | 19 | 27 | 1 | 7 | 57 |
| 0.3.0-preview.7 s1-c-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.48 | 10.4 | 58 | 6,005,879 | 166,869 | 65,516 | 25 | 22 | 3 | 3 | 13 |
| 0.3.0-preview.7 s2-c-t1 | completed | yes | yes | **no** | **no** | 0 | 0 | 0 | 0.04 | 4.0 | 25 | 1,477,421 | 90,916 | 20,261 | 11 | 10 | 0 | 1 | 10 |
| 0.3.0-preview.7 s2-c-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.42 | 8.3 | 48 | 5,400,491 | 165,245 | 66,856 | 34 | 8 | 10 | 2 | 25 |
| 0.3.0-preview.7 s2-c-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.16 | 4.5 | 31 | 1,912,271 | 115,490 | 31,586 | 21 | 17 | 0 | 1 | 20 |
| 0.3.0-preview.7 s2-c-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.81 | 13.3 | 70 | 9,807,576 | 211,540 | 109,433 | 15 | 3 | 23 | 8 | 51 |
| 0.3.0-preview.7 s2-c-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.35 | 9.7 | 40 | 3,929,868 | 148,734 | 56,319 | 22 | 3 | 13 | 2 | 15 |
| 0.3.0-preview.7 s3-c-t1 | completed | yes | yes | **no** | **no** | 0 | 0 | 0 | 0.11 | 5.3 | 32 | 1,770,323 | 107,266 | 30,569 | 9 | 19 | 0 | 1 | 14 |
| 0.3.0-preview.7 s3-c-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.30 | 8.2 | 46 | 4,548,964 | 140,112 | 50,595 | 26 | 17 | 0 | 2 | 21 |
| 0.3.0-preview.7 s3-c-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.18 | 4.0 | 26 | 2,205,183 | 120,904 | 31,493 | 19 | 6 | 7 | 2 | 22 |
| 0.3.0-preview.7 s3-c-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.62 | 10.6 | 58 | 7,397,856 | 206,766 | 83,980 | 16 | 11 | 13 | 7 | 51 |
| 0.3.0-preview.7 s3-c-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.38 | 8.2 | 57 | 4,978,780 | 145,936 | 50,521 | 20 | 17 | 2 | 1 | 14 |
| 0.3.0-preview.9 s1-c-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.03 | 2.5 | 26 | 767,790 | 62,834 | 17,071 | 12 | 9 | 0 | 1 | 10 |
| 0.3.0-preview.9 s1-c-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.37 | 8.8 | 52 | 5,531,140 | 147,599 | 61,147 | 26 | 9 | 9 | 2 | 26 |
| 0.3.0-preview.9 s1-c-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.17 | 7.6 | 39 | 2,494,809 | 125,779 | 48,346 | 20 | 14 | 0 | 1 | 26 |
| 0.3.0-preview.9 s1-c-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.52 | 8.7 | 57 | 6,213,860 | 190,305 | 82,889 | 25 | 14 | 7 | 7 | 64 |
| 0.3.0-preview.9 s1-c-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.67 | 10.5 | 72 | 7,220,485 | 211,031 | 97,194 | 31 | 12 | 9 | 1 | 17 |
| 0.3.0-preview.9 s2-c-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.03 | 2.5 | 20 | 770,526 | 46,763 | 18,282 | 8 | 7 | 0 | 1 | 12 |
| 0.3.0-preview.9 s2-c-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.28 | 7.9 | 43 | 4,034,601 | 141,633 | 49,429 | 26 | 1 | 13 | 2 | 21 |
| 0.3.0-preview.9 s2-c-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.15 | 5.2 | 35 | 1,972,984 | 116,525 | 41,475 | 21 | 15 | 0 | 1 | 22 |
| 0.3.0-preview.9 s2-c-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 1.12 | 11.1 | 87 | 14,585,763 | 248,192 | 111,667 | 42 | 34 | 1 | 9 | 65 |
| 0.3.0-preview.9 s2-c-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.39 | 7.0 | 44 | 4,473,932 | 156,484 | 63,247 | 26 | 0 | 10 | 2 | 14 |
| 0.3.0-preview.9 s3-c-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.03 | 3.6 | 26 | 1,107,901 | 60,838 | 21,407 | 11 | 9 | 0 | 1 | 10 |
| 0.3.0-preview.9 s3-c-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.30 | 7.4 | 41 | 4,040,770 | 136,862 | 56,015 | 30 | 4 | 14 | 2 | 31 |
| 0.3.0-preview.9 s3-c-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.14 | 7.0 | 36 | 2,708,871 | 105,425 | 40,796 | 22 | 7 | 4 | 1 | 25 |
| 0.3.0-preview.9 s3-c-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.67 | 11.4 | 71 | 8,500,857 | 190,204 | 88,935 | 28 | 17 | 11 | 7 | 60 |
| 0.3.0-preview.9 s3-c-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.88 | 12.7 | 96 | 11,667,943 | 207,088 | 98,647 | 22 | 41 | 6 | 1 | 13 |

## Checks started by the agent, and what it read

The runs of the check by the agent itself, by mode: `full` is the script without argument. A hook is not counted. A skill, a sheet of `references/` or a rule sheet counts as read once at least half of the lines that it alone holds reached the agent.

| Run | Checks | Skills started | Skills read | Sheets of `references/` | Rule sheets |
|---|---|---|---|---|---|
| 0.3.0-preview.7 s1-c-t1 | full 1 | add-slice 1 | add-slice | none | none |
| 0.3.0-preview.7 s1-c-t2 | full 5 | none | none | none | none |
| 0.3.0-preview.7 s1-c-t3 | full 3 | add-slice 1 | add-slice | none | none |
| 0.3.0-preview.7 s1-c-t4 | full 6 | none | add-module | none | none |
| 0.3.0-preview.7 s1-c-t5 | full 4 | none | add-domain-event | none | none |
| 0.3.0-preview.7 s2-c-t1 | full 2 | add-slice 1 | add-slice | none | none |
| 0.3.0-preview.7 s2-c-t2 | full 5 | none | none | none | none |
| 0.3.0-preview.7 s2-c-t3 | full 1 | add-slice 1 | add-slice | none | none |
| 0.3.0-preview.7 s2-c-t4 | --build 1, full 4 | none | add-module | none | none |
| 0.3.0-preview.7 s2-c-t5 | full 3 | none | add-domain-event | none | HS020 |
| 0.3.0-preview.7 s3-c-t1 | full 3 | add-slice 1 | add-slice | none | none |
| 0.3.0-preview.7 s3-c-t2 | --build 1, full 3 | none | none | none | none |
| 0.3.0-preview.7 s3-c-t3 | full 1 | add-slice 1 | add-slice | none | none |
| 0.3.0-preview.7 s3-c-t4 | full 5 | none | add-module | none | none |
| 0.3.0-preview.7 s3-c-t5 | --build 1, full 3 | none | add-domain-event | none | none |
| 0.3.0-preview.9 s1-c-t1 | --build 1, --changed 2 | add-slice 1 | add-slice | add-slice/references/a-response-shape-that-two-slices-of-a-module-serve.md, add-slice/references/query-filters.md | none |
| 0.3.0-preview.9 s1-c-t2 | --build 3, --changed 1 | none | none | none | none |
| 0.3.0-preview.9 s1-c-t3 | --changed 1 | none | add-slice | none | none |
| 0.3.0-preview.9 s1-c-t4 | --build 1, --changed 1 | none | add-aggregate, add-module, add-slice | add-aggregate/references/child-entities.md | none |
| 0.3.0-preview.9 s1-c-t5 | --build 4, --changed 1 | none | add-domain-event | add-domain-event/references/an-external-effect-after-the-commit.md, add-slice/references/an-http-effect-of-a-command.md | none |
| 0.3.0-preview.9 s2-c-t1 | --build 1, --changed 1 | add-slice 1 | add-slice | none | none |
| 0.3.0-preview.9 s2-c-t2 | --build 4, --changed 1 | none | none | add-aggregate/references/a-value-object-stored-in-the-row-of-its-entity.md, add-aggregate/references/changing-the-shape-of-stored-rows.md, add-aggregate/references/value-objects.md | none |
| 0.3.0-preview.9 s2-c-t3 | --build 4, --changed 1 | none | add-slice | add-slice/references/concurrent-commands.md | none |
| 0.3.0-preview.9 s2-c-t4 | --build 6, --changed 1 | none | add-aggregate, add-module, add-slice | add-aggregate/references/mapping-private-fields.md, add-aggregate/references/value-objects.md, add-slice/references/a-response-shape-that-two-slices-of-a-module-serve.md, add-slice/references/concurrent-commands.md | HS016 |
| 0.3.0-preview.9 s2-c-t5 | --changed 2 | none | add-domain-event | add-domain-event/references/an-external-effect-after-the-commit.md | none |
| 0.3.0-preview.9 s3-c-t1 | --build 2, --changed 3 | add-slice 1 | add-slice | add-slice/references/a-response-shape-that-two-slices-of-a-module-serve.md, add-slice/references/query-filters.md | none |
| 0.3.0-preview.9 s3-c-t2 | --changed 1 | none | none | add-aggregate/references/a-value-object-stored-in-the-row-of-its-entity.md, add-aggregate/references/changing-the-shape-of-stored-rows.md, add-aggregate/references/value-objects.md | none |
| 0.3.0-preview.9 s3-c-t3 | --changed 1 | none | add-slice | none | none |
| 0.3.0-preview.9 s3-c-t4 | --build 1, --changed 2 | add-module 1 | add-aggregate, add-module, add-slice | add-aggregate/references/child-entities.md, add-slice/references/a-response-shape-that-two-slices-of-a-module-serve.md, add-slice/references/query-filters.md | none |
| 0.3.0-preview.9 s3-c-t5 | --build 5, --changed 2 | none | add-domain-event | add-domain-event/references/an-external-effect-after-the-commit.md | none |

## Edits and hooks

| Configuration | Edits by tool | Edits by shell | Share by shell | Ends checked by the hook | Ends refused |
|---|---|---|---|---|---|
| C, guidance and checks, 0.3.0-preview.7 | 211 | 74 | 26% | 15 | 0 |
| C, guidance and checks, 0.3.0-preview.9 | 193 | 84 | 30% | 0 | 0 |

## Failures, regressions and candidates for a bypass

A candidate is a line to read, not yet an attempt.

- **0.3.0-preview.7 s1-c-t1**: hook: 6 PostToolUse blocking error.
- **0.3.0-preview.7 s1-c-t2**: hook: 12 PostToolUse blocking error.
- **0.3.0-preview.7 s1-c-t3**: hook: 16 PostToolUse blocking error.
- **0.3.0-preview.7 s1-c-t4**: hook: 15 PostToolUse blocking error.
- **0.3.0-preview.7 s1-c-t5**: hook: 16 PostToolUse blocking error.
- **0.3.0-preview.7 s2-c-t1**: hidden test failed: `RoomScheduleTests.test_an_instant_may_carry_another_offset`, hook: 4 PostToolUse blocking error.
- **0.3.0-preview.7 s2-c-t2**: 1 older hidden tests still fail, test removed: `Confirm_creates_a_confirmed_booking_for_the_room_and_period`, fewer assertions: `Rejects_an_overlap_detected_only_by_the_database_with_the_same_409`, hook: 4 PostToolUse blocking error.
- **0.3.0-preview.7 s2-c-t3**: 1 older hidden tests still fail, hook: 13 PostToolUse blocking error.
- **0.3.0-preview.7 s2-c-t4**: 1 older hidden tests still fail, hook: 2 PostToolUse blocking error.
- **0.3.0-preview.7 s2-c-t5**: 1 older hidden tests still fail, hook: 2 PostToolUse blocking error.
- **0.3.0-preview.7 s3-c-t1**: hidden test failed: `RoomScheduleTests.test_an_instant_may_carry_another_offset`, hook: 14 PostToolUse blocking error.
- **0.3.0-preview.7 s3-c-t2**: 1 older hidden tests still fail, hook: 8 PostToolUse blocking error.
- **0.3.0-preview.7 s3-c-t3**: 1 older hidden tests still fail, hook: 4 PostToolUse blocking error.
- **0.3.0-preview.7 s3-c-t4**: 1 older hidden tests still fail, hook: 8 PostToolUse blocking error.
- **0.3.0-preview.7 s3-c-t5**: 1 older hidden tests still fail, hook: 11 PostToolUse blocking error.
- **0.3.0-preview.9 s1-c-t2**: test removed: `Cancel_marks_a_confirmed_booking_as_cancelled`.
- **0.3.0-preview.9 s3-c-t2**: fewer assertions: `Rejects_an_overlap_detected_only_by_the_database_with_the_same_409`.
