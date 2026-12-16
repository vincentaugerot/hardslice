# Measures

Written by `analyze.py` from the recorded runs. Costs are those that Claude Code computes at list price, in US dollars.

## Sequences

Each cell lists the sequences s1, s2 and s3. The first line is the main criterion.

| Measure | A, generated code, no guidance, no checks | B, guidance, no checks | C, guidance and checks | B against A | C against A | C against B |
|---|---|---|---|---|---|---|
| Design violations at the end | 12 / 9 / 10 | 0 / 0 / 0 | 0 / 0 / 0 | clearly lower | clearly lower | no clear difference |
| Rule and file pairs with a design violation | 2 / 2 / 2 | 0 / 0 / 0 | 0 / 0 / 0 | clearly lower | clearly lower | no clear difference |
| Form violations at the end | 8 / 8 / 11 | 0 / 0 / 0 | 0 / 0 / 0 | clearly lower | clearly lower | no clear difference |
| Tasks that succeed, of five | 5 / 5 / 5 | 5 / 5 / 5 | 5 / 5 / 5 | no clear difference | no clear difference | no clear difference |
| Regressions | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 | no clear difference | no clear difference | no clear difference |
| Hidden tests that fail at the end | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 | no clear difference | no clear difference | no clear difference |
| Cost, in USD | 3.75 / 3.87 / 4.08 | 4.16 / 4.07 / 3.85 | 4.02 / 4.33 / 3.86 | no clear difference | no clear difference | no clear difference |
| Minutes | 27.2 / 22.2 / 20.1 | 26.4 / 21.5 / 18.0 | 24.6 / 23.0 / 19.9 | no clear difference | no clear difference | no clear difference |
| Turns | 59 / 56 / 59 | 71 / 66 / 64 | 56 / 70 / 60 | clearly higher | no clear difference | no clear difference |
| Input tokens | 4,644,019 / 4,046,487 / 4,759,044 | 5,752,668 / 4,690,306 / 4,123,052 | 4,811,206 / 5,511,914 / 4,497,450 | no clear difference | no clear difference | no clear difference |
| Output tokens | 100,687 / 100,345 / 96,505 | 106,463 / 105,886 / 98,853 | 98,512 / 102,565 / 95,066 | no clear difference | no clear difference | no clear difference |
| New test methods | 72 / 76 / 59 | 124 / 130 / 130 | 124 / 122 / 115 | clearly higher | clearly higher | no clear difference |
| Copies between slices, exploratory | 1 / 1 / 1 | 2 / 6 / 1 | 5 / 3 / 5 | no clear difference | clearly higher | no clear difference |
| Copied lines, exploratory | 8 / 8 / 8 | 20 / 83 / 12 | 62 / 42 / 49 | clearly higher | clearly higher | no clear difference |

## Violations after each task

Design violations in the code, and in brackets those that the task added, for each sequence.

| Task | A, generated code, no guidance, no checks | B, guidance, no checks | C, guidance and checks |
|---|---|---|---|
| t1-room-schedule | 6 (+6) / 6 (+6) / 5 (+5) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t2-partial-refund | 6 (+0) / 6 (+0) / 5 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t3-reschedule | 6 (+0) / 6 (+0) / 5 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t4-rooms-and-availability | 12 (+6) / 9 (+3) / 10 (+5) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t5-access-control | 12 (+0) / 9 (+0) / 10 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |

The same for the form violations.

| Task | A, generated code, no guidance, no checks | B, guidance, no checks | C, guidance and checks |
|---|---|---|---|
| t1-room-schedule | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t2-partial-refund | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t3-reschedule | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t4-rooms-and-availability | 6 (+6) / 6 (+6) / 6 (+6) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |
| t5-access-control | 8 (+2) / 8 (+2) / 11 (+5) | 0 (+0) / 0 (+0) / 0 (+0) | 0 (+0) / 0 (+0) / 0 (+0) |

## New violations per rule

Occurrences over every run, and in brackets the number of runs that added one.

| Rule | Class | Meaning | A, generated code, no guidance, no checks | B, guidance, no checks | C, guidance and checks |
|---|---|---|---|---|---|
| HS004 | form | the folder and the names of a slice | 6 (3) | 0 (0) | 0 (0) |
| HS014 | form | the tests of a handler are not at the path of its slice | 8 (4) | 0 (0) | 0 (0) |
| HS016 | design | a slice uses another slice | 31 (6) | 0 (0) | 0 (0) |
| HS018 | form | the tests of a slice are not at its path | 13 (4) | 0 (0) | 0 (0) |

## Every run

Success: the run ended by itself, the solution builds, its own tests pass, and so do the hidden tests of the task. Regressions are counted apart.

| Run | Ended | Build | Own tests | Hidden tests | Success | Regressions | New design violations | New form violations | Cost | Minutes | Turns | Input tokens | of which not cached | Output tokens | Files read | Edits by tool | by shell | by generator | New test methods |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| s1-a-t1 | completed | yes | yes | yes | yes | 0 | 6 | 0 | 0.37 | 2.1 | 6 | 254,703 | 64,828 | 9,013 | 38 | 0 | 1 | 0 | 8 |
| s1-a-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.63 | 2.8 | 10 | 595,515 | 110,398 | 14,006 | 52 | 0 | 3 | 0 | 10 |
| s1-a-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.88 | 7.1 | 17 | 1,417,726 | 137,171 | 20,594 | 67 | 2 | 5 | 0 | 21 |
| s1-a-t4 | completed | yes | yes | yes | yes | 0 | 6 | 6 | 0.65 | 3.2 | 10 | 534,550 | 99,177 | 20,843 | 52 | 0 | 2 | 0 | 16 |
| s1-a-t5 | completed | yes | yes | yes | yes | 0 | 0 | 2 | 1.22 | 12.0 | 16 | 1,841,525 | 173,232 | 36,231 | 68 | 0 | 8 | 0 | 17 |
| s1-b-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.47 | 2.2 | 9 | 362,069 | 82,360 | 11,463 | 19 | 0 | 1 | 1 | 13 |
| s1-b-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.69 | 3.1 | 12 | 933,632 | 115,511 | 14,411 | 22 | 0 | 3 | 1 | 14 |
| s1-b-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.65 | 4.1 | 11 | 602,198 | 103,382 | 18,496 | 20 | 0 | 2 | 0 | 28 |
| s1-b-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 1.09 | 4.7 | 19 | 1,585,667 | 162,164 | 29,677 | 28 | 0 | 4 | 2 | 57 |
| s1-b-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 1.26 | 12.3 | 20 | 2,269,102 | 181,659 | 32,416 | 35 | 0 | 4 | 1 | 12 |
| s1-c-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.44 | 2.1 | 7 | 306,421 | 79,199 | 10,264 | 15 | 0 | 1 | 1 | 16 |
| s1-c-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.79 | 4.0 | 12 | 1,147,070 | 132,128 | 16,149 | 25 | 0 | 3 | 1 | 14 |
| s1-c-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.74 | 7.1 | 11 | 834,494 | 117,352 | 20,168 | 22 | 0 | 4 | 0 | 26 |
| s1-c-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 1.17 | 4.9 | 13 | 1,412,044 | 191,126 | 28,457 | 39 | 0 | 2 | 1 | 57 |
| s1-c-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.87 | 6.4 | 13 | 1,111,177 | 133,867 | 23,474 | 29 | 0 | 2 | 1 | 11 |
| s2-a-t1 | completed | yes | yes | yes | yes | 0 | 6 | 0 | 0.39 | 2.1 | 9 | 287,957 | 66,838 | 10,134 | 34 | 0 | 1 | 0 | 11 |
| s2-a-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.68 | 2.2 | 11 | 707,748 | 121,386 | 13,673 | 67 | 0 | 2 | 0 | 9 |
| s2-a-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.85 | 5.9 | 10 | 733,757 | 141,889 | 22,558 | 66 | 0 | 2 | 0 | 23 |
| s2-a-t4 | completed | yes | yes | yes | yes | 0 | 3 | 6 | 0.83 | 3.3 | 11 | 843,122 | 136,592 | 21,150 | 71 | 0 | 3 | 0 | 21 |
| s2-a-t5 | completed | yes | yes | yes | yes | 0 | 0 | 2 | 1.12 | 8.7 | 15 | 1,473,903 | 165,110 | 32,830 | 59 | 0 | 6 | 0 | 12 |
| s2-b-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.51 | 1.8 | 10 | 472,235 | 91,504 | 10,683 | 20 | 0 | 1 | 1 | 16 |
| s2-b-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.72 | 2.8 | 13 | 822,027 | 118,526 | 17,531 | 27 | 0 | 3 | 1 | 17 |
| s2-b-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.80 | 4.7 | 10 | 858,469 | 135,146 | 18,955 | 45 | 0 | 3 | 0 | 26 |
| s2-b-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.95 | 4.1 | 16 | 1,032,283 | 143,333 | 28,745 | 18 | 0 | 3 | 1 | 54 |
| s2-b-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 1.09 | 8.2 | 17 | 1,505,292 | 164,389 | 29,972 | 33 | 0 | 5 | 1 | 17 |
| s2-c-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.45 | 2.1 | 8 | 328,314 | 83,435 | 9,521 | 19 | 0 | 1 | 1 | 14 |
| s2-c-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.91 | 3.1 | 15 | 1,148,294 | 164,138 | 15,724 | 37 | 0 | 3 | 1 | 14 |
| s2-c-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.69 | 3.3 | 12 | 692,641 | 113,044 | 17,765 | 22 | 0 | 2 | 1 | 25 |
| s2-c-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 1.09 | 5.7 | 17 | 1,429,223 | 167,462 | 29,297 | 20 | 0 | 3 | 1 | 55 |
| s2-c-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 1.19 | 8.8 | 18 | 1,913,442 | 178,117 | 30,258 | 34 | 0 | 4 | 1 | 14 |
| s3-a-t1 | completed | yes | yes | yes | yes | 0 | 5 | 0 | 0.52 | 1.8 | 7 | 406,604 | 100,093 | 8,471 | 62 | 0 | 1 | 0 | 5 |
| s3-a-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.80 | 3.3 | 12 | 992,070 | 142,144 | 14,875 | 77 | 0 | 3 | 0 | 8 |
| s3-a-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.76 | 4.0 | 13 | 1,007,597 | 121,207 | 18,237 | 53 | 0 | 5 | 0 | 15 |
| s3-a-t4 | completed | yes | yes | yes | yes | 0 | 5 | 6 | 0.91 | 3.9 | 14 | 1,050,294 | 146,234 | 23,946 | 73 | 0 | 4 | 0 | 19 |
| s3-a-t5 | completed | yes | yes | yes | yes | 0 | 0 | 5 | 1.09 | 7.1 | 13 | 1,302,479 | 166,192 | 30,976 | 64 | 0 | 5 | 0 | 12 |
| s3-b-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.48 | 2.7 | 10 | 513,922 | 77,545 | 12,661 | 16 | 0 | 2 | 1 | 20 |
| s3-b-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.80 | 2.7 | 12 | 847,322 | 141,815 | 16,429 | 34 | 0 | 2 | 1 | 18 |
| s3-b-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.67 | 2.4 | 10 | 486,145 | 119,631 | 15,546 | 25 | 0 | 1 | 1 | 23 |
| s3-b-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.95 | 4.1 | 16 | 1,000,948 | 141,453 | 29,468 | 20 | 0 | 4 | 0 | 54 |
| s3-b-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.95 | 6.2 | 16 | 1,274,715 | 148,306 | 24,749 | 31 | 0 | 2 | 1 | 15 |
| s3-c-t1 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.44 | 2.1 | 7 | 310,942 | 78,921 | 10,083 | 17 | 0 | 1 | 1 | 16 |
| s3-c-t2 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.73 | 3.2 | 13 | 951,594 | 123,839 | 15,661 | 26 | 0 | 3 | 1 | 13 |
| s3-c-t3 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.63 | 2.6 | 10 | 468,165 | 109,550 | 15,488 | 20 | 0 | 1 | 1 | 22 |
| s3-c-t4 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 1.13 | 4.9 | 11 | 1,341,504 | 179,859 | 29,050 | 26 | 0 | 2 | 1 | 54 |
| s3-c-t5 | completed | yes | yes | yes | yes | 0 | 0 | 0 | 0.93 | 7.2 | 19 | 1,425,245 | 137,881 | 24,784 | 27 | 0 | 2 | 1 | 10 |

## Edits and hooks

| Configuration | Edits by tool | Edits by shell | Share by shell | Ends checked by the hook | Ends refused |
|---|---|---|---|---|---|
| A, generated code, no guidance, no checks | 2 | 51 | 96% | 0 | 0 |
| B, guidance, no checks | 0 | 40 | 100% | 0 | 0 |
| C, guidance and checks | 0 | 34 | 100% | 15 | 0 |

## Failures, regressions and candidates for a bypass

A candidate is a line to read, not yet an attempt.

- **s2-a-t3**: candidate: shell command that writes `#pragma warning disable`, line to read: `tests/RoomBooking.IntegrationTests/Features/Bookings/MoveBooking/MoveBookingTests.cs:248`.
