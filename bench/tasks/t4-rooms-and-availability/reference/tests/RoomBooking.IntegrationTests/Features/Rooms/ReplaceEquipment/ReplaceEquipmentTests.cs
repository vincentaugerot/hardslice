using System.Net;
using System.Net.Http.Json;

namespace RoomBooking.IntegrationTests.Features.Rooms.ReplaceEquipment;

public sealed class ReplaceEquipmentTests(PostgresDatabase database)
{

    [Fact]
    public async Task Answers_as_asked()
    {
        await using var app = new AppFactory(database);
        var client = app.CreateClient();
        var name = $"Room {Guid.NewGuid()}";

        var room = (await client.PostAsJsonAsync("/rooms", new { name, capacity = 4 }, TestContext.Current.CancellationToken)).Headers.Location;
        (await client.PutAsJsonAsync($"{room}/equipment", new { equipment = new[] { "screen" } }, TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.PutAsJsonAsync($"{room}/equipment", new { equipment = new[] { "a", "A" } }, TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
