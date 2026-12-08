using Microsoft.EntityFrameworkCore;

namespace MyApp.Shared.Persistence;

// The reads and writes of OutboxPublisher on outbox_messages. ClaimAsync holds the only SQL of the outbox that is proper to
// PostgreSQL: under SQL Server, the same reservation is an UPDATE TOP (@batch) of an ordered CTE WITH (UPDLOCK, READPAST, ROWLOCK)
// and its OUTPUT. Every instant is a parameter, from the TimeProvider of the caller: the SQL never reads the clock of the database.
internal sealed class OutboxClaims(AppDbContext db)
{
    // Reserves at most batch messages due at now, none of them held by another instance, until leaseUntil, under the lease
    // lease, in a short transaction of its own: two instances never reserve the same message while its lease lasts. With only,
    // the messages of these ids alone, as AppFactory publishes those of its instance.
    public Task<List<OutboxClaim>> ClaimAsync(
        Guid lease, DateTimeOffset now, DateTimeOffset leaseUntil, int batch, IReadOnlyCollection<Guid>? only, CancellationToken cancellationToken)
    {
        var query = only is null
            ? db.Database.SqlQuery<OutboxClaim>(
                $"""
                UPDATE outbox_messages AS message
                SET lease_id = {lease}, lease_until = {leaseUntil}
                WHERE message.id IN (
                    SELECT id FROM outbox_messages
                    WHERE published_at IS NULL AND failed_at IS NULL AND next_attempt_at <= {now} AND (lease_until IS NULL OR lease_until <= {now})
                    ORDER BY id
                    LIMIT {batch}
                    FOR UPDATE SKIP LOCKED)
                RETURNING message.id AS "Id", message.event_name AS "EventName", message.handler_name AS "HandlerName",
                    message.payload AS "Payload", message.attempts AS "Attempts"
                """)
            : db.Database.SqlQuery<OutboxClaim>(
                $"""
                UPDATE outbox_messages AS message
                SET lease_id = {lease}, lease_until = {leaseUntil}
                WHERE message.id IN (
                    SELECT id FROM outbox_messages
                    WHERE published_at IS NULL AND failed_at IS NULL AND next_attempt_at <= {now} AND (lease_until IS NULL OR lease_until <= {now})
                        AND id = ANY({only.ToArray()})
                    ORDER BY id
                    LIMIT {batch}
                    FOR UPDATE SKIP LOCKED)
                RETURNING message.id AS "Id", message.event_name AS "EventName", message.handler_name AS "HandlerName",
                    message.payload AS "Payload", message.attempts AS "Attempts"
                """);
        return query.ToListAsync(cancellationToken);
    }

    // Marks the message published, in the transaction of the changes of its handler, and clears its payload: true when the
    // lease is still lease, false when another instance took the message over, and the caller then commits nothing.
    public async Task<bool> MarkPublishedAsync(Guid id, Guid lease, DateTimeOffset now, CancellationToken cancellationToken) =>
        await Held(id, lease).ExecuteUpdateAsync(message => message
            .SetProperty(row => row.PublishedAt, now)
            .SetProperty(row => row.Payload, (string?)null)
            .SetProperty(row => row.LeaseId, (Guid?)null)
            .SetProperty(row => row.LeaseUntil, (DateTimeOffset?)null), cancellationToken) == 1;

    // Counts the failed attempt attempt and sets the instant of the next one, the payload kept.
    public async Task<bool> MarkRetriedAsync(Guid id, Guid lease, int attempt, DateTimeOffset nextAttemptAt, string error, CancellationToken cancellationToken) =>
        await Held(id, lease).ExecuteUpdateAsync(message => message
            .SetProperty(row => row.Attempts, attempt)
            .SetProperty(row => row.NextAttemptAt, nextAttemptAt)
            .SetProperty(row => row.LastError, error)
            .SetProperty(row => row.LeaseId, (Guid?)null)
            .SetProperty(row => row.LeaseUntil, (DateTimeOffset?)null), cancellationToken) == 1;

    // Marks the message failed for good after its attempt attempt, the payload kept for its requeue.
    public async Task<bool> MarkFailedAsync(Guid id, Guid lease, int attempt, DateTimeOffset now, string error, CancellationToken cancellationToken) =>
        await Held(id, lease).ExecuteUpdateAsync(message => message
            .SetProperty(row => row.Attempts, attempt)
            .SetProperty(row => row.FailedAt, now)
            .SetProperty(row => row.LastError, error)
            .SetProperty(row => row.LeaseId, (Guid?)null)
            .SetProperty(row => row.LeaseUntil, (DateTimeOffset?)null), cancellationToken) == 1;

    // Deletes the messages published before before, batch by batch: never a pending or a failed one. Returns how many.
    public async Task<int> PurgeAsync(DateTimeOffset before, int batch, CancellationToken cancellationToken)
    {
        var purged = 0;
        while (true)
        {
            var ids = await db.Set<OutboxMessage>()
                .Where(message => message.PublishedAt != null && message.PublishedAt < before)
                .OrderBy(message => message.Id)
                .Select(message => message.Id)
                .Take(batch)
                .ToListAsync(cancellationToken);
            if (ids.Count == 0)
                return purged;
            purged += await db.Set<OutboxMessage>().Where(message => ids.Contains(message.Id)).ExecuteDeleteAsync(cancellationToken);
        }
    }

    private IQueryable<OutboxMessage> Held(Guid id, Guid lease) =>
        db.Set<OutboxMessage>().Where(message => message.Id == id && message.LeaseId == lease && message.PublishedAt == null && message.FailedAt == null);
}

// A message reserved by OutboxClaims.ClaimAsync: Attempts counts the attempts that failed before this one.
internal sealed record OutboxClaim(Guid Id, string EventName, string HandlerName, string? Payload, int Attempts);
