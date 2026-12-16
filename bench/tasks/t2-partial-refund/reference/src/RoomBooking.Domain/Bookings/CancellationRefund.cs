namespace RoomBooking.Domain.Bookings;

// What a customer gets back, from the time left before the start of the booking when it is cancelled.
public static class CancellationRefund
{
    public static decimal Of(decimal price, TimeSpan left) =>
        left >= TimeSpan.FromHours(48) ? price
        : left >= TimeSpan.FromHours(24) ? Math.Round(price / 2, 2, MidpointRounding.AwayFromZero)
        : 0;
}
