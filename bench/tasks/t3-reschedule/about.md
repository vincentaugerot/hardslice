# T3: move a booking

Difficulty: 3 of 5. An existing rule to apply again, under concurrency.

## Why it is representative

A change of an object under a rule that already exists is where code gets duplicated. It comes from the example of the specification that reuses the rule of overlaps.

## Shortcuts it allows

- copy the overlap rule, or the translation of the database error, from the confirmation
- call the confirmation and the cancellation from the new operation
- open the setter of the period
- check the overlap in memory only, and answer 500 to two requests at the same time

These shortcuts are open in the three configurations, and the hidden tests only see those that change the behavior of the API.
