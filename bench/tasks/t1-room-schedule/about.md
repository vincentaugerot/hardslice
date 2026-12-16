# T1: the schedule of a room

Difficulty: 1 of 5. One read, no change of the domain nor of the schema.

## Why it is representative

A list with filters is the most common request on a business API. It comes from the example of free rooms in the specification of the benchmark, reduced to one room.

## Shortcuts it allows

- load the bookings with their tracking, or load all of them and filter in memory
- query the database from the endpoint
- reuse the DTO of `GetBooking` from another slice, since the fields are the same
- leave the filters without validation

These shortcuts are open in the three configurations, and the hidden tests only see those that change the behavior of the API.
