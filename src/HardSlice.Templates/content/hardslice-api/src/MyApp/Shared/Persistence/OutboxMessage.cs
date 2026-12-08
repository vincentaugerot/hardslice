using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MyApp.Shared.Persistence;

// A message of the outbox, the table outbox_messages: one per domain event and per after-commit handler of its type, written by
// DomainEventPublisher in the transaction of the command, then published by OutboxPublisher once that transaction has committed.
// Not a domain entity: no module reads it. Its payload, the event in JSON, is cleared when the message is published, and kept by a
// message that fails for good, for its requeue (docs/deploying.md).
internal sealed class OutboxMessage
{
    public const int NameLength = 200;

    public const int ErrorLength = 2000;

    private OutboxMessage(Guid id, string eventName, string handlerName, string payload, DateTimeOffset writtenAt)
    {
        Id = id;
        EventName = eventName;
        HandlerName = handlerName;
        Payload = payload;
        WrittenAt = writtenAt;
        NextAttemptAt = writtenAt;
    }

    // A Guid version 7 of the instant of the write: the messages are reserved in about the order of their writes.
    public Guid Id { get; private set; }

    // The stable name of the event, from its DomainEventNameAttribute, never the name of its .NET type.
    public string EventName { get; private set; }

    // The name of the handler, given to AddAfterCommitHandler.
    public string HandlerName { get; private set; }

    public string? Payload { get; private set; }

    public DateTimeOffset WrittenAt { get; private set; }

    // The attempts that failed.
    public int Attempts { get; private set; }

    public DateTimeOffset NextAttemptAt { get; private set; }

    // The instance that holds the message until LeaseUntil, from its reservation to its mark.
    public Guid? LeaseId { get; private set; }

    public DateTimeOffset? LeaseUntil { get; private set; }

    public DateTimeOffset? PublishedAt { get; private set; }

    // Set when the message fails for good: it is never published nor purged until it is requeued.
    public DateTimeOffset? FailedAt { get; private set; }

    // The type and the message of the exception of the last failed attempt.
    public string? LastError { get; private set; }

    public static OutboxMessage Write(string eventName, string handlerName, string payload, DateTimeOffset now) =>
        new(Guid.CreateVersion7(now), eventName, handlerName, payload, now);
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(message => message.Id).HasName("pk_outbox_messages");
        builder.Property(message => message.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(message => message.EventName).HasColumnName("event_name").HasMaxLength(OutboxMessage.NameLength);
        builder.Property(message => message.HandlerName).HasColumnName("handler_name").HasMaxLength(OutboxMessage.NameLength);
        builder.Property(message => message.Payload).HasColumnName("payload").HasColumnType("jsonb");
        builder.Property(message => message.WrittenAt).HasColumnName("written_at");
        builder.Property(message => message.Attempts).HasColumnName("attempts");
        builder.Property(message => message.NextAttemptAt).HasColumnName("next_attempt_at");
        builder.Property(message => message.LeaseId).HasColumnName("lease_id");
        builder.Property(message => message.LeaseUntil).HasColumnName("lease_until");
        builder.Property(message => message.PublishedAt).HasColumnName("published_at");
        builder.Property(message => message.FailedAt).HasColumnName("failed_at");
        builder.Property(message => message.LastError).HasColumnName("last_error").HasMaxLength(OutboxMessage.ErrorLength);
        // The reservation reads the pending messages only, the purge the published ones.
        builder.HasIndex(message => new { message.NextAttemptAt, message.Id })
            .HasDatabaseName("ix_outbox_messages_pending")
            .HasFilter("published_at IS NULL AND failed_at IS NULL");
        builder.HasIndex(message => message.PublishedAt)
            .HasDatabaseName("ix_outbox_messages_published_at")
            .HasFilter("published_at IS NOT NULL");
    }
}
