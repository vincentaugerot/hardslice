using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using RoomBooking.Shared.Messaging;

namespace RoomBooking.Features.Bookings;

public sealed record DoorEvent(string Type, Guid BookingId, Guid RoomId, DateTimeOffset Start, DateTimeOffset End);

// The access control system of the building. key is the same for every attempt to send the same event.
public interface IAccessControl : IExternalEffect
{
    Task SendAsync(DoorEvent doorEvent, Guid key, CancellationToken cancellationToken);
}

internal sealed class AccessControlOptions
{
    public const string Section = "AccessControl";

    public string? WebhookUrl { get; set; }
}

internal sealed class AccessControlWebhook(IHttpClientFactory clients, IOptions<AccessControlOptions> options) : IAccessControl
{
    public async Task SendAsync(DoorEvent doorEvent, Guid key, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.Value.WebhookUrl))
            return;

        using var request = new HttpRequestMessage(HttpMethod.Post, options.Value.WebhookUrl) { Content = JsonContent.Create(doorEvent) };
        request.Headers.Add("Idempotency-Key", key.ToString());
        using var response = await clients.CreateClient(nameof(AccessControlWebhook)).SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
