namespace RoomBooking.Domain.Bookings;

public sealed class BookingAlreadyStartedException(BookingId id) : ConflictException($"Booking '{id}' has already started.");
