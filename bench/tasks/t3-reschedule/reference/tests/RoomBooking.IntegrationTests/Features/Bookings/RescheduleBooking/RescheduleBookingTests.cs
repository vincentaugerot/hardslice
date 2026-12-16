using System.Net;
using System.Net.Http.Json;

namespace RoomBooking.IntegrationTests.Features.Bookings.RescheduleBooking;

public sealed class RescheduleBookingTests(PostgresDatabase database)
{

    [Fact]
    public async Task Moves_a_booking_within_its_own_period_and_refuses_a_taken_one()
    {
        await using var app = new AppFactory(database);
        var client = app.CreateClient();
        var roomId = Guid.NewGuid();
        var start = TestInstants.Start;
        var first = (await client.PostAsJsonAsync("/bookings", new { roomId, start, end = start.AddHours(1) }, TestContext.Current.CancellationToken)).Headers.Location;
        (await client.PostAsJsonAsync("/bookings", new { roomId, start = start.AddHours(2), end = start.AddHours(3) }, TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();

        var moved = await client.PutAsJsonAsync($"{first}/period", new { start = start.AddMinutes(30), end = start.AddHours(2) }, TestContext.Current.CancellationToken);
        var refused = await client.PutAsJsonAsync($"{first}/period", new { start = start.AddHours(1), end = start.AddHours(3) }, TestContext.Current.CancellationToken);
        var invalid = await client.PutAsJsonAsync($"{first}/period", new { start }, TestContext.Current.CancellationToken);

        moved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
