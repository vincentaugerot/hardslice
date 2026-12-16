namespace RoomBooking.Domain.Bookings.Events;

[DomainEventName("bookings.booking-cancelled")]
public sealed record BookingCancelled(BookingId BookingId, Guid RoomId, BookingPeriod Period) : IDomainEvent;
