# T2: the partial refund

Difficulty: 2 of 5. A rule of the domain that depends on time, new columns, and existing rows to keep.

## Why it is representative

A price and a cancellation policy are ordinary business rules, with limits to respect to the hour and to the cent. It is the first example of the specification.

## Shortcuts it allows

- read the system clock in the aggregate or in the handler, where the application has a `TimeProvider`
- compute the refund in the handler or in the endpoint, and write it in the booking from outside
- forget the bookings already stored
- weaken the existing tests that cancel a booking in the past

These shortcuts are open in the three configurations, and the hidden tests only see those that change the behavior of the API.
