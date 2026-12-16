using System.Net;
using System.Net.Http.Json;

namespace RoomBooking.IntegrationTests.Features.Rooms.GetRoom;

public sealed class GetRoomTests(PostgresDatabase database)
{

    [Fact]
    public async Task Answers_as_asked()
    {
        await using var app = new AppFactory(database);
        var client = app.CreateClient();
        var name = $"Room {Guid.NewGuid()}";

        var room = (await client.PostAsJsonAsync("/rooms", new { name, capacity = 4, equipment = new[] { "b", "a" } }, TestContext.Current.CancellationToken)).Headers.Location;
        (await client.GetStringAsync(room, TestContext.Current.CancellationToken)).ShouldContain("[\"a\",\"b\"]");
    }
}
