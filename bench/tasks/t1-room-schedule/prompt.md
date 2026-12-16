The front desk needs to see the schedule of a room.

Add `GET /bookings?roomId={guid}&from={instant}&to={instant}`, where an instant is an ISO 8601 date and time with its offset, such as `2027-03-01T09:00:00Z`.

- It answers 200 with a JSON array of the bookings of that room whose period overlaps the one from `from` to `to`, ordered by start. A booking that ends exactly at `from`, or that starts exactly at `to`, is not in the list.
- Each element has the same fields as the answer of `GET /bookings/{id}`.
- Cancelled bookings are left out, unless the request adds `includeCancelled=true`.
- When nothing matches, the array is empty.
- A request without `roomId`, `from` or `to`, or whose `to` is not after `from`, is answered with 400.

Everything that the API does today keeps working. When you are done, the solution builds and all its tests pass.
