using RoomBooking.Domain.Bookings.Events;
using RoomBooking.Shared.Messaging;

namespace RoomBooking.Features.Bookings.NotifyConfirmation;

internal sealed class NotifyConfirmationHandler(IAccessControl accessControl) : IAfterCommitHandler<BookingConfirmed>
{
    public Task Handle(BookingConfirmed domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken) =>
        accessControl.SendAsync(
            new DoorEvent("booking.confirmed", domainEvent.BookingId.Value, domainEvent.RoomId, domainEvent.Period.Start, domainEvent.Period.End),
            delivery.Key,
            cancellationToken);
}
