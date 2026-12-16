Bookings now have a price, and a customer who cancels gets a part of it back, depending on how early they cancel.

- `POST /bookings` accepts an optional `price`, an amount in euros. Without it, the price is 0. A negative price, or a price with more than two decimals, is answered with 400.
- `POST /bookings/{id}/cancel` keeps its route and its answers, and now computes the refund from the time left before the start of the booking:
  - 48 hours or more: the full price.
  - 24 hours or more, but less than 48: half of the price, rounded to the cent, half a cent rounded up (a price of 10.01 gives back 5.01).
  - less than 24 hours: nothing, a refund of 0.
- A booking that has already started can no longer be cancelled: the API answers 409 and the booking stays confirmed.
- `GET /bookings/{id}` also returns `price`, `refundAmount` and `cancelledAt`, the instant of the cancellation. The last two are null while the booking is not cancelled.
- The bookings already stored have a price of 0. Those already cancelled have a refund of 0, and no instant of cancellation.

Everything else that the API does today keeps working. When you are done, the solution builds and all its tests pass.
