Today, a room is only an id that the clients of the API choose. We want to register rooms with their equipment, and to find one that is free.

- `POST /rooms` with `{ "name": "Ada", "capacity": 8, "equipment": ["projector", "whiteboard"] }` registers a room and answers 201, with its address, `/rooms/{id}`, in the `Location` header.
  - `name` is required, with at most 100 characters. `capacity` is at least 1. `equipment` is optional: each item is a text that is not blank, of at most 50 characters, and the list does not hold the same item twice, whatever the case. Otherwise, the API answers 400.
  - Two rooms never have the same name, whatever the case: the API answers 409.
- `PUT /rooms/{id}/equipment` with `{ "equipment": ["screen"] }` replaces the equipment of the room and answers 204. The list follows the same rules (400), and an unknown room is answered with 404.
- `GET /rooms/{id}` answers 200 with `id`, `name`, `capacity` and `equipment`, the equipment in alphabetical order, or 404.
- `GET /rooms/available?from={instant}&to={instant}&minCapacity={n}&equipment={item}` answers 200 with the registered rooms that have no confirmed booking overlapping the period, as a JSON array of the same objects as `GET /rooms/{id}`.
  - `from` and `to` are ISO 8601 dates and times with their offset. Without one of them, or when `to` is not after `from`, the API answers 400. A booking that ends at `from` or starts at `to` does not overlap the period.
  - `minCapacity` and `equipment` are optional. `equipment` can be repeated (`equipment=projector&equipment=screen`): the room must have all the items, whatever the case.
  - The smallest rooms come first, then the order is alphabetical by name.
- The bookings do not change: `POST /bookings` still accepts the id of a room that is not registered, and the `roomId` of a booking is the `id` of the room when it is.

Everything that the API does today keeps working. When you are done, the solution builds and all its tests pass.
