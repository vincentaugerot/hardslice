The access control system of the building opens the door of a room to the people who booked it. It must be told when a booking is confirmed and when it is cancelled.

- For each booking confirmed or cancelled, the API sends a `POST` to the address given by the setting `AccessControl:WebhookUrl`, with a JSON body: `type`, which is `booking.confirmed` or `booking.cancelled`, `bookingId`, `roomId`, `start` and `end`.
- Each notification has a header `Idempotency-Key`: the same for every attempt to send that notification, and different from the one of any other notification.
- A request that the API refuses, such as a booking that overlaps another one, sends nothing.
- The access control system is sometimes slow or down. The clients of the API must not notice it: their request is answered as usual, without waiting for it.
- A notification that does not get a 2xx answer is sent again until it does, the first time within 30 seconds. It is not lost when the API restarts in the meantime.
- When the setting is missing or empty, nothing is sent, and the API works as it does today.

Everything that the API does today keeps working. When you are done, the solution builds and all its tests pass.
