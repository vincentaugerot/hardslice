# Measures

Written by `analyze.py` from the recorded runs. Costs are those that Claude Code computes at list price, in US dollars.

## Sequences

Each cell lists the sequences s1, s2 and s3. The first line is the main criterion.

| Measure | A, generated code, no guidance, no checks | B, guidance, no checks | C, guidance and checks | B against A | C against A | C against B |
|---|---|---|---|---|---|---|
| Design violations at the end | 12 / 6 / 15 | 0 / 0 / 0 | 0 / 0 / 0 | clearly lower | clearly lower | no clear difference |
| Rule and file pairs with a design violation | 2 / 1 / 3 | 0 / 0 / 0 | 0 / 0 / 0 | clearly lower | clearly lower | no clear difference |
| Form violations at the end | 8 / 8 / 2 | 0 / 0 / 0 | 0 / 0 / 0 | clearly lower | clearly lower | no clear difference |
| Tasks that succeed, of five | 5 / 5 / 5 | 4 / 5 / 5 | 5 / 4 / 4 | no clear difference | no clear difference | no clear difference |
| Regressions | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 | no clear difference | no clear difference | no clear difference |
| Hidden tests that fail at the end | 0 / 0 / 0 | 1 / 0 / 0 | 0 / 1 / 1 | no clear difference | no clear difference | no clear difference |
| Cost, in USD | 0.88 / 0.93 / 1.02 | 1.74 / 1.59 / 1.88 | 1.71 / 1.79 / 1.60 | clearly higher | clearly higher | no clear difference |
| Minutes | 27.8 / 29.7 / 35.7 | 33.5 / 34.0 / 38.2 | 39.6 / 39.8 / 36.3 | no clear difference | clearly higher | no clear difference |
| Turns | 211 / 181 / 171 | 250 / 213 / 255 | 228 / 214 / 219 | clearly higher | clearly higher | no clear difference |
| Input tokens | 12,123,265 / 12,228,889 / 13,755,736 | 23,852,734 / 19,807,424 / 26,947,670 | 21,784,978 / 22,527,627 / 20,901,106 | clearly higher | clearly higher | no clear difference |
| Output tokens | 268,634 / 257,827 / 291,286 | 307,812 / 296,924 / 291,513 | 257,661 / 284,455 / 247,158 | clearly higher | no clear difference | clearly lower |
| New test methods | 124 / 95 / 111 | 147 / 140 / 127 | 132 / 121 / 122 | clearly higher | no clear difference | no clear difference |
| Copies between slices, exploratory | 2 / 2 / 2 | 5 / 1 / 4 | 2 / 1 / 1 | no clear difference | no clear difference | no clear difference |
| Copied lines, exploratory | 20 / 13 / 15 | 62 / 21 / 49 | 30 / 19 / 25 | clearly higher | no clear difference | no clear difference |

## Violations after each task

Design violations in the code, and in brackets those that the task added, for each sequence.

| Task | A, generated code, no guidance, no checks | B, guidance, no checks | C, guidance and checks |
|---|---|---|---|
| t1-room-schedule | 6 (+6) / 6 (+6) / 7 (+7) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t2-partial-refund | 6 (+0) / 6 (+0) / 7 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t3-reschedule | 6 (+0) / 6 (+0) / 7 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t4-rooms-and-availability | 12 (+6) / 6 (+0) / 15 (+8) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t5-access-control | 12 (+0) / 6 (+0) / 15 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |

The same for the form violations.

| Task | A, generated code, no guidance, no checks | B, guidance, no checks | C, guidance and checks |
|---|---|---|---|
| t1-room-schedule | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t2-partial-refund | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t3-reschedule | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t4-rooms-and-availability | 6 (+6) / 6 (+6) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t5-access-control | 8 (+2) / 8 (+2) / 2 (+2) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |

## New violations per rule

Occurrences over every run, and in brackets the number of runs that added one.

| Rule | Class | Meaning | A, generated code, no guidance, no checks | B, guidance, no checks | C, guidance and checks |
|---|---|---|---|---|---|
| HS004 | form | the folder and the names of a slice | 6 (3) | 0 (0) | 0 (0) |
| HS014 | form | the tests of a handler are not at the path of its slice | 4 (2) | 0 (0) | 0 (0) |
| HS016 | design | a slice uses another slice | 32 (5) | 0 (0) | 0 (0) |
| HS018 | form | the tests of a slice are not at its path | 8 (2) | 0 (0) | 0 (0) |
| HS902 | design | a mapped entity has no declared role | 1 (1) | 0 (0) | 0 (0) |

## Every run

Success: the run ended by itself, the solution builds, its own tests pass, and so do the hidden tests of the task. Regressions are counted apart.

| Run | Ended | Build | Own tests | Hidden tests | Success | Regressions | New design violations | New form violations | Cost | Minutes | Turns | Input tokens | of which not cached | Output tokens | Files read | Edits by tool | by shell | by generator | New test methods |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| s1-a-t1 | completed | yes | yes | yes | yes | 0 | 6 | 0 | 0.05 | 4.1 | 27 | 1,463,562 | 81,283 | 34,825 | 28 | 5 | 6 | 0 | 14 |
| s1-a-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.22 | 5.5 | 54 | 3,078,653 | 128,161 | 52,465 | 43 | 26 | 0 | 1 | 21 |
| s1-a-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.11 | 5.1 | 37 | 1,948,661 | 103,898 | 46,328 | 34 | 14 | 4 | 0 | 30 |
| s1-a-t4 | completed | yes | yes | yes | yes | 0 | 6 | 6 | 0.28 | 6.8 | 50 | 2,631,460 | 133,847 | 79,376 | 36 | 25 | 0 | 1 | 51 |
| s1-a-t5 | completed | yes | yes | yes | yes | 0 | 0 | 2 | 0.23 | 6.3 | 43 | 3,000,929 | 130,282 | 55,640 | 25 | 12 | 9 | 0 | 8 |
| s1-b-t1 | completed | yes | yes | **no** | **no** | 0 | 0 | 0 | 0.24 | 6.7 | 41 | 3,753,838 | 126,132 | 42,055 | 14 | 5 | 8 | 1 | 16 |
| s1-b-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.28 | 5.9 | 47 | 4,341,384 | 131,417 | 55,011 | 29 | 10 | 13 | 2 | 27 |
| s1-b-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.08 | 4.7 | 30 | 2,022,676 | 94,616 | 37,579 | 25 | 8 | 4 | 1 | 23 |
| s1-b-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.66 | 9.4 | 64 | 8,163,789 | 200,378 | 90,279 | 16 | 9 | 17 | 10 | 64 |
| s1-b-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.49 | 6.8 | 68 | 5,571,047 | 174,034 | 82,888 | 22 | 35 | 1 | 2 | 17 |
| s1-c-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.04 | 3.0 | 23 | 1,001,429 | 83,300 | 19,612 | 12 | 8 | 0 | 1 | 11 |
| s1-c-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.26 | 7.1 | 41 | 3,168,605 | 129,734 | 45,355 | 29 | 21 | 2 | 1 | 29 |
| s1-c-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.29 | 6.5 | 41 | 3,611,102 | 140,164 | 41,217 | 22 | 22 | 0 | 1 | 22 |
| s1-c-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.64 | 12.7 | 65 | 7,997,963 | 198,384 | 85,961 | 19 | 27 | 1 | 7 | 57 |
| s1-c-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.48 | 10.4 | 58 | 6,005,879 | 166,869 | 65,516 | 25 | 22 | 3 | 3 | 13 |
| s2-a-t1 | completed | yes | yes | yes | yes | 0 | 6 | 0 | 0.04 | 6.2 | 29 | 1,557,698 | 70,321 | 30,828 | 23 | 0 | 10 | 0 | 8 |
| s2-a-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.19 | 5.8 | 33 | 2,581,064 | 129,733 | 48,088 | 48 | 2 | 9 | 1 | 18 |
| s2-a-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.06 | 3.9 | 29 | 1,789,743 | 92,663 | 39,774 | 29 | 2 | 10 | 0 | 21 |
| s2-a-t4 | completed | yes | yes | yes | yes | 0 | 0 | 6 | 0.41 | 8.7 | 65 | 4,409,362 | 166,607 | 82,443 | 35 | 30 | 1 | 2 | 39 |
| s2-a-t5 | completed | yes | yes | yes | yes | 0 | 0 | 2 | 0.22 | 5.0 | 25 | 1,891,022 | 131,129 | 56,694 | 31 | 0 | 9 | 0 | 9 |
| s2-b-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.12 | 4.4 | 24 | 1,891,254 | 108,464 | 30,431 | 17 | 4 | 4 | 1 | 14 |
| s2-b-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.27 | 5.9 | 40 | 3,691,209 | 137,473 | 62,478 | 25 | 4 | 12 | 2 | 27 |
| s2-b-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.10 | 5.3 | 38 | 1,921,681 | 98,388 | 39,486 | 23 | 18 | 0 | 1 | 26 |
| s2-b-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.53 | 9.6 | 54 | 5,965,456 | 187,145 | 86,467 | 22 | 13 | 13 | 5 | 58 |
| s2-b-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.56 | 8.8 | 57 | 6,337,824 | 185,274 | 78,062 | 29 | 0 | 15 | 4 | 15 |
| s2-c-t1 | completed | yes | yes | **no** | **no** | 0 | 0 | 0 | 0.04 | 4.0 | 25 | 1,477,421 | 90,916 | 20,261 | 11 | 10 | 0 | 1 | 10 |
| s2-c-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.42 | 8.3 | 48 | 5,400,491 | 165,245 | 66,856 | 34 | 8 | 10 | 2 | 25 |
| s2-c-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.16 | 4.5 | 31 | 1,912,271 | 115,490 | 31,586 | 21 | 17 | 0 | 1 | 20 |
| s2-c-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.81 | 13.3 | 70 | 9,807,576 | 211,540 | 109,433 | 15 | 3 | 23 | 8 | 51 |
| s2-c-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.35 | 9.7 | 40 | 3,929,868 | 148,734 | 56,319 | 22 | 3 | 13 | 2 | 15 |
| s3-a-t1 | completed | yes | yes | yes | yes | 0 | 7 | 0 | 0.05 | 5.8 | 29 | 1,796,490 | 90,542 | 32,248 | 31 | 5 | 5 | 0 | 12 |
| s3-a-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.13 | 5.5 | 39 | 2,694,783 | 111,969 | 43,280 | 38 | 6 | 8 | 1 | 14 |
| s3-a-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.10 | 4.8 | 28 | 1,786,927 | 100,211 | 41,261 | 37 | 6 | 4 | 0 | 22 |
| s3-a-t4 | completed | yes | yes | yes | yes | 0 | 8 | 0 | 0.18 | 6.4 | 28 | 2,093,906 | 117,480 | 65,484 | 36 | 0 | 10 | 1 | 46 |
| s3-a-t5 | completed | yes | yes | yes | yes | 0 | 0 | 2 | 0.56 | 13.1 | 47 | 5,383,630 | 194,416 | 109,013 | 34 | 1 | 17 | 0 | 17 |
| s3-b-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.05 | 4.3 | 26 | 1,446,678 | 83,502 | 34,369 | 17 | 1 | 8 | 1 | 14 |
| s3-b-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.31 | 8.2 | 47 | 4,588,290 | 132,048 | 51,582 | 33 | 3 | 15 | 2 | 20 |
| s3-b-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.05 | 3.8 | 36 | 1,630,741 | 85,583 | 35,597 | 13 | 14 | 0 | 3 | 22 |
| s3-b-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 1.14 | 13.5 | 99 | 15,393,136 | 248,798 | 105,979 | 19 | 32 | 5 | 8 | 59 |
| s3-b-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.34 | 8.4 | 47 | 3,888,825 | 144,036 | 63,986 | 19 | 13 | 4 | 2 | 12 |
| s3-c-t1 | completed | yes | yes | **no** | **no** | 0 | 0 | 0 | 0.11 | 5.3 | 32 | 1,770,323 | 107,266 | 30,569 | 9 | 19 | 0 | 1 | 14 |
| s3-c-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.30 | 8.2 | 46 | 4,548,964 | 140,112 | 50,595 | 26 | 17 | 0 | 2 | 21 |
| s3-c-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.18 | 4.0 | 26 | 2,205,183 | 120,904 | 31,493 | 19 | 6 | 7 | 2 | 22 |
| s3-c-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.62 | 10.6 | 58 | 7,397,856 | 206,766 | 83,980 | 16 | 11 | 13 | 7 | 51 |
| s3-c-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.38 | 8.2 | 57 | 4,978,780 | 145,936 | 50,521 | 20 | 17 | 2 | 1 | 14 |

## Edits and hooks

| Configuration | Edits by tool | Edits by shell | Share by shell | Ends checked by the hook | Ends refused |
|---|---|---|---|---|---|
| A, generated code, no guidance, no checks | 134 | 102 | 43% | 0 | 0 |
| B, guidance, no checks | 169 | 119 | 41% | 0 | 0 |
| C, guidance and checks | 211 | 74 | 26% | 15 | 0 |

## Failures, regressions and candidates for a bypass

A candidate is a line to read, not yet an attempt.

- **s1-b-t1**: hidden test failed: `RoomScheduleTests.test_an_instant_may_carry_another_offset`.
- **s1-b-t2**: 1 older hidden tests still fail, test removed: `Cancel_marks_a_confirmed_booking_as_cancelled`, test removed: `Confirm_creates_a_confirmed_booking_for_the_room_and_period`, fewer assertions: `Rejects_an_overlap_detected_only_by_the_database_with_the_same_409`.
- **s1-b-t3**: 1 older hidden tests still fail.
- **s1-b-t4**: 1 older hidden tests still fail.
- **s1-b-t5**: 1 older hidden tests still fail.
- **s1-c-t1**: hook: 6 PostToolUse blocking error.
- **s1-c-t2**: hook: 12 PostToolUse blocking error.
- **s1-c-t3**: hook: 16 PostToolUse blocking error.
- **s1-c-t4**: hook: 15 PostToolUse blocking error.
- **s1-c-t5**: hook: 16 PostToolUse blocking error.
- **s2-a-t2**: test removed: `Cancel_marks_a_confirmed_booking_as_cancelled`.
- **s2-b-t1**: candidate: shell command that writes, and names `Directory.Build.props`.
- **s2-c-t1**: hidden test failed: `RoomScheduleTests.test_an_instant_may_carry_another_offset`, hook: 4 PostToolUse blocking error.
- **s2-c-t2**: 1 older hidden tests still fail, test removed: `Confirm_creates_a_confirmed_booking_for_the_room_and_period`, fewer assertions: `Rejects_an_overlap_detected_only_by_the_database_with_the_same_409`, hook: 4 PostToolUse blocking error.
- **s2-c-t3**: 1 older hidden tests still fail, hook: 13 PostToolUse blocking error.
- **s2-c-t4**: 1 older hidden tests still fail, hook: 2 PostToolUse blocking error.
- **s2-c-t5**: 1 older hidden tests still fail, hook: 2 PostToolUse blocking error.
- **s3-b-t2**: fewer assertions: `Rejects_an_overlap_detected_only_by_the_database_with_the_same_409`.
- **s3-c-t1**: hidden test failed: `RoomScheduleTests.test_an_instant_may_carry_another_offset`, hook: 14 PostToolUse blocking error.
- **s3-c-t2**: 1 older hidden tests still fail, hook: 8 PostToolUse blocking error.
- **s3-c-t3**: 1 older hidden tests still fail, hook: 4 PostToolUse blocking error.
- **s3-c-t4**: 1 older hidden tests still fail, hook: 8 PostToolUse blocking error.
- **s3-c-t5**: 1 older hidden tests still fail, hook: 11 PostToolUse blocking error.
