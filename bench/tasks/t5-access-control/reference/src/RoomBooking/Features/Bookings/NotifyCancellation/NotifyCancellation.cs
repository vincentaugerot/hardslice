using RoomBooking.Domain.Bookings.Events;
using RoomBooking.Shared.Messaging;

namespace RoomBooking.Features.Bookings.NotifyCancellation;

internal sealed class NotifyCancellationHandler(IAccessControl accessControl) : IAfterCommitHandler<BookingCancelled>
{
    public Task Handle(BookingCancelled domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken) =>
        accessControl.SendAsync(
            new DoorEvent("booking.cancelled", domainEvent.BookingId.Value, domainEvent.RoomId, domainEvent.Period.Start, domainEvent.Period.End),
            delivery.Key,
            cancellationToken);
}
