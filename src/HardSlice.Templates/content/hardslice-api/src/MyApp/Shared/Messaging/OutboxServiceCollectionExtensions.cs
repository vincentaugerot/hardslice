using MyApp.Domain;
using MyApp.Shared.Persistence;

namespace MyApp.Shared.Messaging;

public static class OutboxServiceCollectionExtensions
{
    // The outbox that carries the external effects of the commands: the publication of its messages after the commit, by
    // OutboxPublisher, with the section Outbox of the configuration, checked when the application starts. Without an
    // after-commit handler, it reads nothing.
    public static IServiceCollection AddOutbox(this IServiceCollection services)
    {
        services.AddOptions<OutboxOptions>()
            .BindConfiguration(OutboxOptions.Section)
            .Validate(
                options => IsDelay(options.PollInterval) && IsDelay(options.Lease) && IsDelay(options.RetryDelay) && IsDelay(options.MaxRetryDelay),
                $"{OutboxOptions.Section}:PollInterval, Lease, RetryDelay and MaxRetryDelay must be longer than zero and at most {RecurringCommandServiceCollectionExtensions.LongestDelay}.")
            .Validate(
                options => options.MaxRetryDelay >= options.RetryDelay,
                $"{OutboxOptions.Section}:MaxRetryDelay, the longest delay before a new attempt, must be at least {OutboxOptions.Section}:RetryDelay, the first one.")
            .Validate(
                options => options.MaxAttempts >= 1,
                $"{OutboxOptions.Section}:MaxAttempts, the number of attempts of a message before it fails for good, must be at least 1.")
            .Validate(
                options => options.Retention > TimeSpan.Zero && options.MaxPendingAge > TimeSpan.Zero,
                $"{OutboxOptions.Section}:Retention, how long a published message is kept, and {OutboxOptions.Section}:MaxPendingAge, the age of a pending message that degrades its health check, must be longer than zero.")
            .ValidateOnStart();
        services.AddSingletonBuiltAtStart(provider => new AfterCommitHandlers(provider.GetServices<AfterCommitRegistration>()));
        services.AddSingleton<OutboxSignal>();
        services.AddSingleton<OutboxProcessor>();
        services.AddScoped<OutboxClaims>();
        return services.AddHostedService<OutboxPublisher>();
    }

    // Registers THandler, the after-commit handler of a slice, for the domain event TEvent, under its stable name, such as
    // "members.send-invitation": each message of the outbox names it, so it never changes once a message is written under it,
    // and two handlers never share it. The module of the slice registers it, beside its other handlers.
    public static IServiceCollection AddAfterCommitHandler<TEvent, THandler>(this IServiceCollection services, string name)
        where TEvent : IDomainEvent
        where THandler : class, IAfterCommitHandler<TEvent>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Length > OutboxMessage.NameLength)
            throw new ArgumentException($"AddAfterCommitHandler: the name of {typeof(THandler).Name} is longer than {OutboxMessage.NameLength} characters.", nameof(name));

        services.AddScoped<THandler>();
        return services.AddSingleton<AfterCommitRegistration>(new AfterCommitRegistration<TEvent, THandler>(name));
    }

    private static bool IsDelay(TimeSpan delay) => delay > TimeSpan.Zero && delay <= RecurringCommandServiceCollectionExtensions.LongestDelay;
}

// The section Outbox of the configuration, such as Outbox:MaxAttempts.
internal sealed class OutboxOptions
{
    public const string Section = "Outbox";

    // How often OutboxPublisher looks for messages to publish, besides the commit of a command of this instance that wrote one.
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(5);

    // How long an instance holds the messages it reserved: past it, another instance may publish them.
    public TimeSpan Lease { get; set; } = TimeSpan.FromMinutes(5);

    // The delay before the second attempt of a message, doubled at each attempt after it, up to MaxRetryDelay.
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(10);

    public TimeSpan MaxRetryDelay { get; set; } = TimeSpan.FromHours(1);

    // The attempts of a message before it fails for good.
    public int MaxAttempts { get; set; } = 10;

    // How long a published message is kept before the purge deletes it. A failed one is never purged.
    public TimeSpan Retention { get; set; } = TimeSpan.FromDays(7);

    // The age of the oldest pending message past which GET /health/outbox answers Degraded.
    public TimeSpan MaxPendingAge { get; set; } = TimeSpan.FromMinutes(15);

    // The delay before the next attempt of a message after its attempt attempt failed: RetryDelay after the first one, doubled at
    // each attempt after it, never longer than MaxRetryDelay.
    public TimeSpan RetryDelayAfter(int attempt)
    {
        var delay = RetryDelay;
        for (var failed = 1; failed < attempt && delay < MaxRetryDelay; failed++)
            delay = delay <= MaxRetryDelay / 2 ? delay * 2 : MaxRetryDelay;
        return delay < MaxRetryDelay ? delay : MaxRetryDelay;
    }
}
