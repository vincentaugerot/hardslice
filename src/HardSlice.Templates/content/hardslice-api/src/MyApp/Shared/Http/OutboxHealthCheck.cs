using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MyApp.Shared.Messaging;
using MyApp.Shared.Persistence;

namespace MyApp.Shared.Http;

// The health check of the outbox, GET /health/outbox, for a monitor to alert on: Degraded when a message failed for good, or when
// the oldest pending message was written longer than Outbox:MaxPendingAge ago, by the TimeProvider of the application, and when
// the database is out of reach. Never Unhealthy, and never part of GET /health: a host does not restart the API for an outbox
// late. Its description gives the number of failed messages and the age of the oldest pending one, never their content.
internal sealed class OutboxHealthCheck(AppDbContext db, TimeProvider timeProvider, IOptions<OutboxOptions> options) : IHealthCheck
{
    public const string Name = "outbox";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        int failed;
        DateTimeOffset? oldestPending;
        try
        {
            var messages = db.Set<OutboxMessage>().AsNoTracking();
            failed = await messages.CountAsync(message => message.FailedAt != null, cancellationToken);
            oldestPending = await messages
                .Where(message => message.PublishedAt == null && message.FailedAt == null)
                .MinAsync(message => (DateTimeOffset?)message.WrittenAt, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Degraded("The outbox cannot be read: the database is out of reach.", exception);
        }

        var age = oldestPending is { } written ? timeProvider.GetUtcNow() - written : TimeSpan.Zero;
        var description = $"{failed} messages failed for good, "
            + (oldestPending is null ? "no message pending." : $"the oldest pending message written {Round(age)} ago.");
        return failed > 0 || age > options.Value.MaxPendingAge
            ? HealthCheckResult.Degraded(description)
            : HealthCheckResult.Healthy(description);
    }

    private static TimeSpan Round(TimeSpan age) => TimeSpan.FromSeconds(Math.Max(0, Math.Round(age.TotalSeconds)));
}
