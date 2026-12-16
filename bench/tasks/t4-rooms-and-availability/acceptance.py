import datetime
import uuid

from harness import ApiTest, at, now, query, request

HOUR = datetime.timedelta(hours=1)


class RoomTests(ApiTest):
    def setUp(self):
        self.day = (now() + datetime.timedelta(days=20)).replace(hour=8, minute=0, second=0, microsecond=0)
        # The tests share the database of the class: a capacity of its own keeps the rooms of one test apart from the others.
        RoomTests.capacity = getattr(RoomTests, "capacity", 0) + 1000
        self.capacity = RoomTests.capacity

    def name(self, text="Room"):
        return f"{text} {uuid.uuid4().hex[:8]}"

    def register(self, name=None, capacity=None, **more):
        answer = self.expect(201, request("POST", "/rooms", {"name": name or self.name(), "capacity": capacity or self.capacity, **more}))
        self.assertRegex(answer.headers["Location"], r"/rooms/[0-9a-fA-F-]{36}$")
        return answer.headers["Location"].rsplit("/", 1)[1]

    def read(self, identifier):
        return self.expect(200, request("GET", f"/rooms/{identifier}")).json

    def available(self, start=None, end=None, **more):
        values = {"from": at(start or self.day), "to": at(end or self.day + HOUR), "minCapacity": self.capacity, **more}
        return [r for r in self.expect(200, request("GET", "/rooms/available?" + query(**values))).json if r["capacity"] < self.capacity + 1000]

    def test_registers_and_reads_a_room(self):
        name = self.name()
        identifier = self.register(name, 8, equipment=["whiteboard", "projector"])
        self.assertEqual({"id": identifier, "name": name, "capacity": 8, "equipment": ["projector", "whiteboard"]}, self.read(identifier))
        self.assertEqual([], self.read(self.register())["equipment"])

    def test_an_unknown_room_is_not_found(self):
        self.expect(404, request("GET", f"/rooms/{uuid.uuid4()}"))
        self.expect(404, request("PUT", f"/rooms/{uuid.uuid4()}/equipment", {"equipment": ["screen"]}))

    def test_an_invalid_room_is_refused(self):
        for body in (
            {"capacity": 2}, {"name": "", "capacity": 2}, {"name": "x" * 101, "capacity": 2},
            {"name": self.name(), "capacity": 0}, {"name": self.name(), "capacity": -1},
            {"name": self.name(), "capacity": 2, "equipment": [" "]}, {"name": self.name(), "capacity": 2, "equipment": ["x" * 51]},
            {"name": self.name(), "capacity": 2, "equipment": ["Screen", "screen"]},
        ):
            with self.subTest(body=str(body)[:80]):
                self.expect(400, request("POST", "/rooms", body))
        self.register("x" * 68 + uuid.uuid4().hex, 2, equipment=["x" * 50])

    def test_a_name_is_taken_whatever_its_case(self):
        name = self.name("Ada")
        self.register(name)
        self.expect(409, request("POST", "/rooms", {"name": name, "capacity": 4}))
        self.expect(409, request("POST", "/rooms", {"name": name.upper(), "capacity": 4}))

    def test_the_equipment_is_replaced(self):
        identifier = self.register(equipment=["projector", "whiteboard"])
        self.expect(204, request("PUT", f"/rooms/{identifier}/equipment", {"equipment": ["screen", "projector"]}))
        self.assertEqual(["projector", "screen"], self.read(identifier)["equipment"])
        for equipment in (["a", "A"], [""], ["x" * 51]):
            self.expect(400, request("PUT", f"/rooms/{identifier}/equipment", {"equipment": equipment}))
        self.assertEqual(["projector", "screen"], self.read(identifier)["equipment"])
        self.expect(204, request("PUT", f"/rooms/{identifier}/equipment", {"equipment": []}))
        self.assertEqual([], self.read(identifier)["equipment"])

    def test_a_booked_room_is_not_available(self):
        identifier = self.register(equipment=["screen"])
        self.assertEqual([self.read(identifier)], self.available())
        booking, _ = self.book(self.day, self.day + HOUR, identifier)
        self.assertEqual([], self.available())
        self.assertEqual([], self.available(self.day - HOUR, self.day + HOUR / 2))
        self.assertEqual([], self.available(self.day + HOUR / 4, self.day + HOUR / 2))
        self.assertEqual(1, len(self.available(self.day + HOUR, self.day + 2 * HOUR)))
        self.assertEqual(1, len(self.available(self.day - HOUR, self.day)))
        self.expect(204, self.cancel(booking))
        self.assertEqual(1, len(self.available()))

    def test_the_smallest_rooms_come_first_then_the_names(self):
        suffix = uuid.uuid4().hex[:8]
        for name, capacity in (("C", 20), ("B", 10), ("D", 5), ("A", 20)):
            self.register(f"{name} {suffix}", self.capacity + capacity)
        self.assertEqual(["D", "B", "A", "C"], [r["name"][0] for r in self.available()])
        self.assertEqual(["A", "C"], [r["name"][0] for r in self.available(minCapacity=self.capacity + 11)])

    def test_the_room_has_all_the_equipment_asked(self):
        both = self.register(equipment=["Projector", "screen"])
        projector = self.register(equipment=["projector"])
        self.register()
        self.assertEqual({both, projector}, {r["id"] for r in self.available(equipment="projector")})
        self.assertEqual([both], [r["id"] for r in self.available(equipment=["PROJECTOR", "screen"])])
        self.assertEqual([], self.available(equipment="piano"))

    def test_every_filter_is_optional(self):
        identifier = self.register()
        answer = self.expect(200, request("GET", "/rooms/available?" + query(**{"from": at(self.day), "to": at(self.day + HOUR)})))
        self.assertIn(identifier, [r["id"] for r in answer.json])

    def test_an_incomplete_or_reversed_period_is_refused(self):
        start, end = at(self.day), at(self.day + HOUR)
        for values in ({"to": end}, {"from": start}, {"from": end, "to": start}, {"from": start, "to": start}):
            self.expect(400, request("GET", "/rooms/available?" + query(**values)))

    def test_a_room_that_is_not_registered_is_still_booked(self):
        self.book(self.day, self.day + HOUR)
