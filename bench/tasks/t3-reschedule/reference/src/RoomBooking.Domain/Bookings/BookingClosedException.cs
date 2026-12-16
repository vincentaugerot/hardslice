namespace RoomBooking.Domain.Bookings;

public sealed class BookingClosedException(BookingId id)
    : ConflictException($"Booking '{id}' is cancelled or has already started: it can no longer be moved.");
