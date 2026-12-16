using System.Net;
using System.Net.Http.Json;

namespace RoomBooking.IntegrationTests.Features.Rooms.ListAvailableRooms;

public sealed class ListAvailableRoomsTests(PostgresDatabase database)
{

    [Fact]
    public async Task Answers_as_asked()
    {
        await using var app = new AppFactory(database);
        var client = app.CreateClient();
        var name = $"Room {Guid.NewGuid()}";

        (await client.PostAsJsonAsync("/rooms", new { name, capacity = 4 }, TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();
        (await client.GetStringAsync("/rooms/available?from=2090-01-01T09:00:00Z&to=2090-01-01T10:00:00Z", TestContext.Current.CancellationToken)).ShouldContain(name);
        (await client.GetAsync("/rooms/available", TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
