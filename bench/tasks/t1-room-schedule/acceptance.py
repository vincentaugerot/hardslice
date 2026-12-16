import datetime
import uuid

from harness import ApiTest, at, instant, now, query, request

HOUR = datetime.timedelta(hours=1)


class RoomScheduleTests(ApiTest):
    def setUp(self):
        self.day = (now() + datetime.timedelta(days=20)).replace(hour=8, minute=0, second=0, microsecond=0)
        self.room = str(uuid.uuid4())

    def schedule(self, start, end, room=None, **more):
        return request("GET", "/bookings?" + query(roomId=room or self.room, **{"from": at(start), "to": at(end)}, **more))

    def ids(self, start, end, **more):
        return [b["id"] for b in self.expect(200, self.schedule(start, end, **more)).json]

    def test_lists_the_bookings_of_the_room_ordered_by_start(self):
        late, _ = self.book(self.day + 5 * HOUR, self.day + 6 * HOUR, self.room)
        early, _ = self.book(self.day + HOUR, self.day + 2 * HOUR, self.room)
        middle, _ = self.book(self.day + 3 * HOUR, self.day + 4 * HOUR, self.room)
        self.book(self.day + HOUR, self.day + 2 * HOUR)
        self.assertEqual([early, middle, late], self.ids(self.day, self.day + 10 * HOUR))

    def test_each_element_is_the_booking_as_get_returns_it(self):
        identifier, _ = self.book(self.day, self.day + HOUR, self.room)
        element = self.expect(200, self.schedule(self.day, self.day + HOUR)).json[0]
        read = self.booking(identifier)
        # The fields that a booking had when this task was done. A later task may add some to GET /bookings/{id} only.
        self.assertLessEqual({"id", "roomId", "start", "end", "status"}, set(element))
        for field in ("id", "roomId", "status"):
            self.assertEqual(read[field], element[field])
        for field in ("start", "end"):
            self.assertEqual(instant(read[field]), instant(element[field]))

    def test_the_period_is_half_open_and_selects_what_overlaps_it(self):
        before, _ = self.book(self.day, self.day + HOUR, self.room)
        across_from, _ = self.book(self.day + HOUR, self.day + 3 * HOUR, self.room)
        across_to, _ = self.book(self.day + 3 * HOUR, self.day + 5 * HOUR, self.room)
        after, _ = self.book(self.day + 5 * HOUR, self.day + 6 * HOUR, self.room)
        self.assertEqual([across_from, across_to], self.ids(self.day + 2 * HOUR, self.day + 4 * HOUR))
        self.assertEqual([across_from, across_to], self.ids(self.day + HOUR, self.day + 5 * HOUR))
        self.assertEqual([across_from], self.ids(self.day + 1.5 * HOUR, self.day + 1.75 * HOUR))
        self.assertEqual([before, across_from, across_to, after], self.ids(self.day, self.day + 6 * HOUR))

    def test_cancelled_bookings_are_listed_on_request_only(self):
        kept, _ = self.book(self.day + 2 * HOUR, self.day + 3 * HOUR, self.room)
        cancelled, _ = self.book(self.day, self.day + HOUR, self.room)
        self.expect(204, self.cancel(cancelled))
        self.assertEqual([kept], self.ids(self.day, self.day + 4 * HOUR))
        self.assertEqual([kept], self.ids(self.day, self.day + 4 * HOUR, includeCancelled="false"))
        self.assertEqual([cancelled, kept], self.ids(self.day, self.day + 4 * HOUR, includeCancelled="true"))

    def test_nothing_is_an_empty_array(self):
        self.assertEqual([], self.ids(self.day, self.day + HOUR))

    def test_an_instant_may_carry_another_offset(self):
        identifier, _ = self.book(self.day, self.day + HOUR, self.room)
        offset = datetime.timezone(datetime.timedelta(hours=5))
        start, end = (i.astimezone(offset).strftime("%Y-%m-%dT%H:%M:%S+05:00") for i in (self.day, self.day + HOUR))
        answer = self.expect(200, request("GET", "/bookings?" + query(roomId=self.room, **{"from": start, "to": end})))
        self.assertEqual([identifier], [b["id"] for b in answer.json])

    def test_an_incomplete_or_reversed_request_is_refused(self):
        start, end = at(self.day), at(self.day + HOUR)
        self.expect(400, request("GET", "/bookings?" + query(**{"from": start, "to": end})))
        self.expect(400, request("GET", "/bookings?" + query(roomId=self.room, to=end)))
        self.expect(400, request("GET", "/bookings?" + query(roomId=self.room, **{"from": start})))
        self.expect(400, self.schedule(self.day + HOUR, self.day))
        self.expect(400, self.schedule(self.day, self.day))
