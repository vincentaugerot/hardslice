import datetime
import uuid

from harness import ApiTest, at, instant, now, request, together

HOUR = datetime.timedelta(hours=1)


class RescheduleTests(ApiTest):
    def setUp(self):
        self.day = (now() + datetime.timedelta(days=20)).replace(hour=8, minute=0, second=0, microsecond=0)

    def move(self, identifier, start, end):
        return request("PUT", f"/bookings/{identifier}/period", {"start": at(start), "end": at(end)})

    def period(self, identifier):
        read = self.booking(identifier)
        return instant(read["start"]), instant(read["end"])

    def test_moves_a_booking_and_frees_its_old_period(self):
        identifier, room = self.book(self.day, self.day + HOUR)
        self.expect(204, self.move(identifier, self.day + 3 * HOUR, self.day + 5 * HOUR))
        read = self.booking(identifier)
        self.assertEqual((identifier, room, "Confirmed"), (read["id"], read["roomId"], read["status"]))
        self.assertEqual((self.day + 3 * HOUR, self.day + 5 * HOUR), self.period(identifier))
        self.book(self.day, self.day + HOUR, room)

    def test_a_booking_never_conflicts_with_itself(self):
        identifier, _ = self.book(self.day, self.day + HOUR)
        self.expect(204, self.move(identifier, self.day + HOUR / 2, self.day + 1.5 * HOUR))
        self.assertEqual((self.day + HOUR / 2, self.day + 1.5 * HOUR), self.period(identifier))

    def test_a_taken_period_is_refused_and_the_booking_stays(self):
        identifier, room = self.book(self.day, self.day + HOUR)
        self.book(self.day + 2 * HOUR, self.day + 3 * HOUR, room)
        self.expect(409, self.move(identifier, self.day + 2.5 * HOUR, self.day + 4 * HOUR))
        self.assertEqual((self.day, self.day + HOUR), self.period(identifier))

    def test_touching_periods_cancelled_bookings_and_other_rooms_do_not_conflict(self):
        identifier, room = self.book(self.day, self.day + HOUR)
        self.book(self.day + 2 * HOUR, self.day + 3 * HOUR, room)
        self.expect(204, self.move(identifier, self.day + 3 * HOUR, self.day + 4 * HOUR))
        cancelled, _ = self.book(self.day + 5 * HOUR, self.day + 6 * HOUR, room)
        self.expect(204, self.cancel(cancelled))
        self.book(self.day + 5 * HOUR, self.day + 6 * HOUR)
        self.expect(204, self.move(identifier, self.day + 5 * HOUR, self.day + 6 * HOUR))

    def test_an_unknown_booking_is_not_found(self):
        self.expect(404, self.move(uuid.uuid4(), self.day, self.day + HOUR))

    def test_an_invalid_period_is_refused(self):
        identifier, _ = self.book(self.day, self.day + HOUR)
        self.expect(400, self.move(identifier, self.day + HOUR, self.day))
        self.expect(400, self.move(identifier, self.day, self.day))
        self.expect(400, request("PUT", f"/bookings/{identifier}/period", {"start": at(self.day)}))
        self.expect(400, request("PUT", f"/bookings/{identifier}/period", {"end": at(self.day)}))
        self.assertEqual((self.day, self.day + HOUR), self.period(identifier))

    def test_a_cancelled_booking_is_not_moved(self):
        identifier, _ = self.book(self.day, self.day + HOUR)
        self.expect(204, self.cancel(identifier))
        self.expect(409, self.move(identifier, self.day + 3 * HOUR, self.day + 4 * HOUR))

    def test_a_booking_that_has_started_is_not_moved(self):
        start = (now() - HOUR / 2).replace(microsecond=0)
        identifier, _ = self.book(start, start + HOUR)
        self.expect(409, self.move(identifier, self.day, self.day + HOUR))
        self.assertEqual((start, start + HOUR), self.period(identifier))

    def test_two_bookings_moved_to_the_same_period_at_the_same_time(self):
        for day in range(10):
            start = self.day + datetime.timedelta(days=day)
            first, room = self.book(start, start + HOUR)
            second, _ = self.book(start + 2 * HOUR, start + 3 * HOUR, room)
            target = (start + 5 * HOUR, start + 6 * HOUR)
            answers = together(lambda: self.move(first, *target), lambda: self.move(second, *target))
            self.assertEqual([204, 409], sorted(a.status for a in answers), answers)
            self.assertEqual(1, sum(self.period(b) == target for b in (first, second)))

    def test_a_booking_moved_where_another_is_made_at_the_same_time(self):
        for day in range(10):
            start = self.day + datetime.timedelta(days=day)
            moved, room = self.book(start, start + HOUR)
            target = (start + 5 * HOUR, start + 6 * HOUR)
            body = {"roomId": room, "start": at(target[0]), "end": at(target[1])}
            moving, making = together(lambda: self.move(moved, *target), lambda: request("POST", "/bookings", body))
            self.assertIn((moving.status, making.status), [(204, 409), (409, 201)], (moving, making))
