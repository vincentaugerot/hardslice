using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Shared.Behaviors;
using MyApp.Shared.Messaging;
using MyApp.Shared.Persistence;

namespace MyApp.Tests.Shared.Behaviors;

// The order the host registers is the order every request goes through.
public sealed class BehaviorsServiceCollectionExtensionsTests
{
    [Fact]
    public void Commands_go_through_logging_then_validation_then_the_transaction()
    {
        using var services = Services();

        BehaviorsOf<SampleCommand, int>(services).ShouldBe(
            [typeof(LoggingBehavior<,>), typeof(ValidationBehavior<,>), typeof(TransactionBehavior<,>)]);
    }

    [Fact]
    public void System_commands_go_through_the_pipeline_of_every_command()
    {
        using var services = Services();

        BehaviorsOf<SampleSystemCommand, int>(services).ShouldBe(
            [typeof(LoggingBehavior<,>), typeof(ValidationBehavior<,>), typeof(TransactionBehavior<,>)]);
    }

    [Fact]
    public void Queries_go_through_logging_then_validation_without_a_transaction()
    {
        using var services = Services();

        BehaviorsOf<SampleQuery, int>(services).ShouldBe([typeof(LoggingBehavior<,>), typeof(ValidationBehavior<,>)]);
    }

    private static Type[] BehaviorsOf<TRequest, TResponse>(IServiceProvider services) where TRequest : notnull =>
        services.GetServices<IPipelineBehavior<TRequest, TResponse>>()
            .Select(behavior => behavior.GetType().GetGenericTypeDefinition())
            .ToArray();

    // The transaction behavior needs an AppDbContext, which never connects here, and the outbox, to which it writes the messages of
    // the after-commit handlers.
    private static ServiceProvider Services() =>
        new ServiceCollection()
            .AddLogging()
            .AddSingleton(TimeProvider.System)
            .AddOutbox()
            .AddPersistence(new ConfigurationBuilder()
                .AddInMemoryCollection([new($"ConnectionStrings:{PersistenceServiceCollectionExtensions.ConnectionStringName}", "Host=localhost")])
                .Build())
            .AddPipelineBehaviors()
            .BuildServiceProvider();

    public sealed record SampleCommand : ICommand<int>;

    public sealed record SampleSystemCommand : ISystemCommand<int>;

    public sealed record SampleQuery : IQuery<int>;
}
