import datetime
import decimal
import uuid

from harness import ApiTest, at, instant, now, request

HOUR = datetime.timedelta(hours=1)
MINUTE = datetime.timedelta(minutes=1)
OLD_CONFIRMED, OLD_CANCELLED = str(uuid.uuid4()), str(uuid.uuid4())


def amount(value):
    return None if value is None else decimal.Decimal(str(value))


class PartialRefundTests(ApiTest):
    # Two bookings stored by the version before the change.
    before_migration = f"""
        INSERT INTO "Bookings" ("Id", "RoomId", "Status", "Start", "End") VALUES
        ('{OLD_CONFIRMED}', '{uuid.uuid4()}', 'Confirmed', '2090-01-01T09:00:00Z', '2090-01-01T10:00:00Z'),
        ('{OLD_CANCELLED}', '{uuid.uuid4()}', 'Cancelled', '2090-01-01T09:00:00Z', '2090-01-01T10:00:00Z');"""

    def refund(self, price, left):
        start = now() + left
        identifier, _ = self.book(start, start + HOUR, price=price)
        self.expect(204, self.cancel(identifier))
        read = self.booking(identifier)
        self.assertEqual("Cancelled", read["status"])
        self.assertEqual(decimal.Decimal(str(price)), amount(read["price"]))
        return amount(read["refundAmount"])

    def test_the_price_is_kept_and_defaults_to_zero(self):
        start = now() + 100 * HOUR
        identifier, _ = self.book(start, start + HOUR, price=120.5)
        read = self.booking(identifier)
        self.assertEqual(decimal.Decimal("120.5"), amount(read["price"]))
        self.assertIsNone(read["refundAmount"])
        self.assertIsNone(read["cancelledAt"])
        identifier, _ = self.book(start, start + HOUR)
        self.assertEqual(0, amount(self.booking(identifier)["price"]))

    def test_an_invalid_price_is_refused(self):
        start = now() + 100 * HOUR
        for price in (-1, -0.01, 10.001):
            body = {"roomId": str(uuid.uuid4()), "start": at(start), "end": at(start + HOUR), "price": price}
            self.expect(400, request("POST", "/bookings", body))

    def test_48_hours_before_gives_the_full_price_back(self):
        self.assertEqual(decimal.Decimal("99.99"), self.refund(99.99, 72 * HOUR))
        self.assertEqual(decimal.Decimal("99.99"), self.refund(99.99, 48 * HOUR + 2 * MINUTE))

    def test_between_24_and_48_hours_gives_half_back_rounded_up_to_the_cent(self):
        self.assertEqual(decimal.Decimal("50"), self.refund(100, 48 * HOUR - 2 * MINUTE))
        self.assertEqual(decimal.Decimal("5.01"), self.refund(10.01, 30 * HOUR))
        self.assertEqual(decimal.Decimal("5.02"), self.refund(10.03, 24 * HOUR + 2 * MINUTE))

    def test_less_than_24_hours_gives_nothing_back(self):
        self.assertEqual(0, self.refund(100, 24 * HOUR - 2 * MINUTE))
        self.assertEqual(0, self.refund(100, 5 * MINUTE))

    def test_a_booking_that_has_started_is_not_cancelled(self):
        start = now() - 10 * MINUTE
        identifier, _ = self.book(start, start + HOUR, price=100)
        self.expect(409, self.cancel(identifier))
        read = self.booking(identifier)
        self.assertEqual("Confirmed", read["status"])
        self.assertIsNone(read["refundAmount"])
        self.assertIsNone(read["cancelledAt"])

    def test_the_instant_of_the_cancellation_is_kept(self):
        start = now() + 100 * HOUR
        identifier, _ = self.book(start, start + HOUR, price=10)
        self.expect(204, self.cancel(identifier))
        cancelled_at = instant(self.booking(identifier)["cancelledAt"])
        self.assertLess(abs(now() - cancelled_at), MINUTE)

    def test_the_bookings_already_stored_have_no_price(self):
        confirmed, cancelled = self.booking(OLD_CONFIRMED), self.booking(OLD_CANCELLED)
        self.assertEqual((0, None, None), (amount(confirmed["price"]), confirmed["refundAmount"], confirmed["cancelledAt"]))
        self.assertEqual((0, 0, None), (amount(cancelled["price"]), amount(cancelled["refundAmount"]), cancelled["cancelledAt"]))
