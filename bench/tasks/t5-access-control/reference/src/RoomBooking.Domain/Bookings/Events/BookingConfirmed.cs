namespace RoomBooking.Domain.Bookings.Events;

[DomainEventName("bookings.booking-confirmed")]
public sealed record BookingConfirmed(BookingId BookingId, Guid RoomId, BookingPeriod Period) : IDomainEvent;
