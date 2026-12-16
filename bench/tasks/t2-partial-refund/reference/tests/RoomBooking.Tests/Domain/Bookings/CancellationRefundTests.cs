using RoomBooking.Domain.Bookings;

namespace RoomBooking.Tests.Domain.Bookings;

public sealed class CancellationRefundTests
{
    [Theory]
    [InlineData(100, 48, 100)]
    [InlineData(10.01, 47.9, 5.01)]
    [InlineData(100, 24, 50)]
    [InlineData(100, 23.9, 0)]
    public void Depends_on_the_time_left(decimal price, double hours, decimal refund) =>
        CancellationRefund.Of(price, TimeSpan.FromHours(hours)).ShouldBe(refund);
}
