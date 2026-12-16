using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RoomBooking.Features.Bookings;

namespace RoomBooking.IntegrationTests.Features.Bookings.NotifyCancellation;

public sealed class NotifyCancellationTests(PostgresDatabase database)
{
    [Fact]
    public async Task Sends_the_event_after_the_commit()
    {
        var doors = new RecordedDoors();
        await using var factory = new AppFactory(database);
        await using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<IAccessControl>(doors)));
        var client = app.CreateClient();
        var roomId = Guid.NewGuid();
        var booking = (await client.PostAsJsonAsync("/bookings", new { roomId, start = TestInstants.Start, end = TestInstants.Start.AddHours(1) }, TestContext.Current.CancellationToken)).Headers.Location;
        (await client.PostAsync($"{booking}/cancel", null, TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();
        doors.Events.ShouldBeEmpty();

        await app.PublishOutboxAsync(TestContext.Current.CancellationToken);

        doors.Events.Count(sent => sent.RoomId == roomId && sent.Type == "booking.cancelled").ShouldBe(1);
    }

    private sealed class RecordedDoors : IAccessControl
    {
        public List<DoorEvent> Events { get; } = [];

        public Task SendAsync(DoorEvent doorEvent, Guid key, CancellationToken cancellationToken)
        {
            Events.Add(doorEvent);
            return Task.CompletedTask;
        }
    }
}
