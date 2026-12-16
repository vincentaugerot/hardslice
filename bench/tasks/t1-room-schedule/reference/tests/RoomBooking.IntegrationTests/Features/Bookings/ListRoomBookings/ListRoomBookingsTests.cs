using System.Net;
using System.Net.Http.Json;
using RoomBooking.Features.Bookings.ListRoomBookings;

namespace RoomBooking.IntegrationTests.Features.Bookings.ListRoomBookings;

public sealed class ListRoomBookingsTests(PostgresDatabase database)
{

    [Fact]
    public async Task Lists_the_bookings_of_the_room_that_overlap_the_period()
    {
        await using var app = new AppFactory(database);
        var client = app.CreateClient();
        var roomId = Guid.NewGuid();
        var start = TestInstants.Start;
        foreach (var hour in new[] { 2, 0 })
            (await client.PostAsJsonAsync("/bookings", new { roomId, start = start.AddHours(hour), end = start.AddHours(hour + 1) }, TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();

        var listed = await client.GetFromJsonAsync<RoomBookingDto[]>($"/bookings?roomId={roomId}&from={start.UtcDateTime:O}&to={start.AddHours(3).UtcDateTime:O}", TestContext.Current.CancellationToken);

        listed.ShouldNotBeNull().Select(booking => booking.Start).ShouldBe([start, start.AddHours(2)]);
    }

    [Fact]
    public async Task Refuses_a_request_without_its_filters()
    {
        await using var app = new AppFactory(database);

        (await app.CreateClient().GetAsync("/bookings", TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
