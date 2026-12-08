using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MyApp.Domain;
using MyApp.Shared.Messaging;

namespace MyApp.Tests.Shared.Messaging;

// The settings of the outbox and the stable names of its messages, without a database.
public sealed class OutboxTests
{
    [Fact]
    public void Doubles_the_delay_before_each_attempt_up_to_the_longest_one()
    {
        var options = new OutboxOptions { RetryDelay = TimeSpan.FromSeconds(10), MaxRetryDelay = TimeSpan.FromMinutes(1) };

        Enumerable.Range(1, 6).Select(options.RetryDelayAfter).ShouldBe(
            [TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(40), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1)]);
        options.RetryDelayAfter(int.MaxValue).ShouldBe(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Defaults_to_the_settings_of_the_deployment_sheet()
    {
        var options = Options(new Dictionary<string, string?>());

        options.ShouldBeEquivalentTo(new OutboxOptions
        {
            PollInterval = TimeSpan.FromSeconds(5),
            Lease = TimeSpan.FromMinutes(5),
            RetryDelay = TimeSpan.FromSeconds(10),
            MaxRetryDelay = TimeSpan.FromHours(1),
            MaxAttempts = 10,
            Retention = TimeSpan.FromDays(7),
            MaxPendingAge = TimeSpan.FromMinutes(15),
        });
    }

    [Theory]
    [InlineData("Outbox:PollInterval", "00:00:00", "Outbox:PollInterval, Lease, RetryDelay and MaxRetryDelay must be longer than zero")]
    [InlineData("Outbox:Lease", "-00:00:01", "Outbox:PollInterval, Lease, RetryDelay and MaxRetryDelay must be longer than zero")]
    [InlineData("Outbox:MaxRetryDelay", "00:00:05", "Outbox:MaxRetryDelay, the longest delay before a new attempt, must be at least Outbox:RetryDelay, the first one.")]
    [InlineData("Outbox:MaxAttempts", "0", "Outbox:MaxAttempts, the number of attempts of a message before it fails for good, must be at least 1.")]
    [InlineData("Outbox:Retention", "00:00:00", "Outbox:Retention, how long a published message is kept, and Outbox:MaxPendingAge")]
    [InlineData("Outbox:MaxPendingAge", "00:00:00", "Outbox:Retention, how long a published message is kept, and Outbox:MaxPendingAge")]
    public void Refuses_an_invalid_setting(string key, string value, string message)
    {
        var exception = Should.Throw<OptionsValidationException>(() => Options(new Dictionary<string, string?> { [key] = value }));

        exception.Message.ShouldStartWith(message);
    }

    [Fact]
    public void Gives_each_handler_the_stable_names_of_its_messages_and_reads_back_the_payload_of_its_event()
    {
        var handlers = new AfterCommitHandlers(Registrations(services => services.AddAfterCommitHandler<Invited, InvitationHandler>("members.send-invitation")));
        var invited = new Invited(Guid.NewGuid(), "token");

        var registration = handlers.For(typeof(Invited)).ShouldHaveSingleItem();

        registration.EventName.ShouldBe("members.member-invited");
        registration.HandlerName.ShouldBe("members.send-invitation");
        handlers.Find("members.member-invited", "members.send-invitation").ShouldBeSameAs(registration);
        handlers.Find("members.member-invited", "members.other").ShouldBeNull();
        handlers.For(typeof(IDomainEvent)).ShouldBeEmpty();
        registration.Read(registration.Write(invited)).ShouldBe(invited);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Refuses_a_handler_without_a_name(string name)
    {
        Should.Throw<ArgumentException>(() => new ServiceCollection().AddAfterCommitHandler<Invited, InvitationHandler>(name));
    }

    private static OutboxOptions Options(Dictionary<string, string?> settings)
    {
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build())
            .AddOutbox();
        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<OutboxOptions>>().Value;
    }

    private static IEnumerable<AfterCommitRegistration> Registrations(Action<IServiceCollection> register)
    {
        var services = new ServiceCollection();
        register(services);
        return services.Where(service => service.ServiceType == typeof(AfterCommitRegistration))
            .Select(service => (AfterCommitRegistration)service.ImplementationInstance!);
    }

    [DomainEventName("members.member-invited")]
    public sealed record Invited(Guid MemberId, string Token) : IDomainEvent;

    private sealed class InvitationHandler : IAfterCommitHandler<Invited>
    {
        public Task Handle(Invited domainEvent, OutboxDelivery delivery, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
