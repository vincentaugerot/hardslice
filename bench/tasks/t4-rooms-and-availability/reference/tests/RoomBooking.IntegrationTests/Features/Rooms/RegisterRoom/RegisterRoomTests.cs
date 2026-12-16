using System.Net;
using System.Net.Http.Json;

namespace RoomBooking.IntegrationTests.Features.Rooms.RegisterRoom;

public sealed class RegisterRoomTests(PostgresDatabase database)
{

    [Fact]
    public async Task Answers_as_asked()
    {
        await using var app = new AppFactory(database);
        var client = app.CreateClient();
        var name = $"Room {Guid.NewGuid()}";

        (await client.PostAsJsonAsync("/rooms", new { name, capacity = 4 }, TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await client.PostAsJsonAsync("/rooms", new { name = name.ToUpperInvariant(), capacity = 4 }, TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await client.PostAsJsonAsync("/rooms", new { name, capacity = 0 }, TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
