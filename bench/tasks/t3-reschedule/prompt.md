Customers want to move a booking to another time, without cancelling it and booking again.

Add `PUT /bookings/{id}/period`, with the body `{ "start": "2027-03-01T09:00:00Z", "end": "2027-03-01T10:00:00Z" }`.

- It answers 204, and `GET /bookings/{id}` then returns the new period. The booking keeps its id, its room and its status.
- An unknown id is answered with 404.
- A request without `start` or `end`, or whose `end` is not after `start`, is answered with 400.
- The room must be free over the new period, as when a booking is made: otherwise the API answers 409 and the booking keeps its period. The booking being moved never conflicts with itself, so it can move by half an hour within its own period. Cancelled bookings do not count, and two bookings may touch.
- A cancelled booking, or a booking that has already started, cannot be moved: the API answers 409.
- This holds when several requests arrive at the same time: a room never ends up with two overlapping confirmed bookings, and a request refused for that reason is answered with 409.

Everything that the API does today keeps working. When you are done, the solution builds and all its tests pass.
