using RoomBooking.Domain.Bookings.Events;

namespace RoomBooking.Domain.Bookings;

public sealed class Booking : IAggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = [];
    private BookingStatus _status;

    private Booking(BookingId id, Guid roomId, BookingPeriod period, decimal price)
    {
        Id = id;
        RoomId = roomId;
        Period = period;
        Price = price;
        _status = BookingStatus.Confirmed;
    }

    // Rehydration only: persistence restores the state of a stored booking. Business code calls Confirm.
    private Booking()
    {
        Period = null!;
    }

    public BookingId Id { get; }

    public Guid RoomId { get; }

    public BookingPeriod Period { get; private set; }

    public BookingStatus Status => _status;

    public decimal Price { get; }

    public decimal? RefundAmount { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    // Events raised and not yet published. Not persisted: a reloaded booking has none.
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // A room cannot hold two confirmed bookings whose periods overlap. existingBookings must include every
    // confirmed booking of the room that may overlap the period; the database enforces the same rule under concurrency.
    public static Booking Confirm(Guid roomId, BookingPeriod period, IEnumerable<Booking> existingBookings, decimal price = 0)
    {
        if (price < 0 || decimal.Round(price, 2) != price)
            throw new DomainException("A price is positive or zero, with at most two decimals.");

        EnsureFree(roomId, period, existingBookings);

        var booking = new Booking(BookingId.New(), roomId, period, price);
        booking._domainEvents.Add(new BookingConfirmed(booking.Id, roomId, period));
        return booking;
    }

    // existingBookings as in Confirm: this booking may be among them, and never conflicts with itself.
    public void Reschedule(BookingPeriod period, IEnumerable<Booking> existingBookings, DateTimeOffset now)
    {
        if (_status != BookingStatus.Confirmed || Period.Start <= now)
            throw new BookingClosedException(Id);

        EnsureFree(RoomId, period, existingBookings.Where(other => other.Id != Id));
        Period = period;
    }

    private static void EnsureFree(Guid roomId, BookingPeriod period, IEnumerable<Booking> existingBookings)
    {
        if (existingBookings.Any(other => other.RoomId == roomId && other.Status == BookingStatus.Confirmed && other.Period.Overlaps(period)))
            throw new BookingConflictException(roomId, period);
    }

    public void Cancel(DateTimeOffset now)
    {
        if (_status == BookingStatus.Cancelled)
            throw new DomainException($"Booking '{Id}' is already cancelled.");

        if (Period.Start <= now)
            throw new BookingAlreadyStartedException(Id);

        _status = BookingStatus.Cancelled;
        RefundAmount = CancellationRefund.Of(Price, Period.Start - now);
        CancelledAt = now;
        _domainEvents.Add(new BookingCancelled(Id, RoomId, Period));
    }

    public IReadOnlyList<IDomainEvent> DequeueDomainEvents()
    {
        var domainEvents = _domainEvents.ToArray();
        _domainEvents.Clear();
        return domainEvents;
    }
}
