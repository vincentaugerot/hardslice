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

    // A module registered before AddPipelineBehaviors, or after it, places its behaviors at their stage all the same.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_behavior_of_a_module_runs_at_its_stage_whatever_the_order_of_the_registrations(bool moduleFirst)
    {
        using var services = Services(moduleFirst, services => services
            .AddPipelineBehavior(typeof(InTransactionBehavior<,>), PipelineStage.InTransaction)
            .AddPipelineBehavior(typeof(BeforeTransactionBehavior<,>), PipelineStage.BeforeTransaction)
            .AddPipelineBehavior(typeof(BeforeValidationBehavior<,>), PipelineStage.BeforeValidation));

        BehaviorsOf<SampleCommand, int>(services).ShouldBe([
            typeof(LoggingBehavior<,>), typeof(BeforeValidationBehavior<,>), typeof(ValidationBehavior<,>),
            typeof(BeforeTransactionBehavior<,>), typeof(TransactionBehavior<,>), typeof(InTransactionBehavior<,>)]);
    }

    [Fact]
    public void A_behavior_constrained_to_the_commands_never_runs_for_a_query()
    {
        using var services = Services(moduleFirst: true, services => services
            .AddPipelineBehavior(typeof(InTransactionBehavior<,>), PipelineStage.InTransaction));

        BehaviorsOf<SampleQuery, int>(services).ShouldBe([typeof(LoggingBehavior<,>), typeof(ValidationBehavior<,>)]);
    }

    // A behavior registered by AddScoped keeps the place of its registration: inside the transaction after AddPipelineBehaviors, as
    // before AddPipelineBehavior existed, and outermost before it.
    [Fact]
    public void A_behavior_registered_without_a_stage_keeps_the_place_of_its_registration()
    {
        using var services = Services(moduleFirst: true, services => services
            .AddScoped(typeof(IPipelineBehavior<,>), typeof(BeforeValidationBehavior<,>)), afterAll: services => services
            .AddScoped(typeof(IPipelineBehavior<,>), typeof(InTransactionBehavior<,>)));

        BehaviorsOf<SampleCommand, int>(services).ShouldBe([
            typeof(BeforeValidationBehavior<,>), typeof(LoggingBehavior<,>), typeof(ValidationBehavior<,>),
            typeof(TransactionBehavior<,>), typeof(InTransactionBehavior<,>)]);
    }

    [Fact]
    public void Refuses_a_behavior_registered_twice_or_that_is_no_pipeline_behavior()
    {
        var services = new ServiceCollection().AddPipelineBehavior(typeof(InTransactionBehavior<,>), PipelineStage.InTransaction);

        Should.Throw<InvalidOperationException>(() => services.AddPipelineBehavior(typeof(InTransactionBehavior<,>), PipelineStage.BeforeTransaction))
            .Message.ShouldContain("already registered");
        Should.Throw<ArgumentException>(() => services.AddPipelineBehavior(typeof(SampleCommand), PipelineStage.InTransaction))
            .Message.ShouldContain("does not implement IPipelineBehavior<TRequest, TResponse>");
    }

    // The behaviors that the mediator runs for TRequest, outermost first.
    private static Type[] BehaviorsOf<TRequest, TResponse>(IServiceProvider services) where TRequest : notnull =>
        services.GetRequiredService<PipelineBehaviorPositions>().Order(services.GetServices<IPipelineBehavior<TRequest, TResponse>>())
            .Select(behavior => behavior.GetType().GetGenericTypeDefinition())
            .ToArray();

    private static ServiceProvider Services() => Services(moduleFirst: false, _ => { });

    // The transaction behavior needs an AppDbContext, which never connects here, and the outbox, to which it writes the messages of
    // the after-commit handlers. <module> registers before or after AddPipelineBehaviors, as a module of Program.cs would, and
    // <afterAll> last, as AppFactory does.
    private static ServiceProvider Services(bool moduleFirst, Action<IServiceCollection> module, Action<IServiceCollection>? afterAll = null)
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(TimeProvider.System)
            .AddOutbox()
            .AddPersistence(new ConfigurationBuilder()
                .AddInMemoryCollection([new($"ConnectionStrings:{PersistenceServiceCollectionExtensions.ConnectionStringName}", "Host=localhost")])
                .Build())
            .AddMediator();
        if (moduleFirst)
            module(services);
        services.AddPipelineBehaviors();
        if (!moduleFirst)
            module(services);
        afterAll?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private sealed class BeforeValidationBehavior<TRequest, TResponse> : PassingBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>;

    private sealed class BeforeTransactionBehavior<TRequest, TResponse> : PassingBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>;

    private sealed class InTransactionBehavior<TCommand, TResponse> : PassingBehavior<TCommand, TResponse> where TCommand : ICommand<TResponse>;

    private abstract class PassingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
    {
        public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken) => next();
    }

    public sealed record SampleCommand : ICommand<int>;

    public sealed record SampleSystemCommand : ISystemCommand<int>;

    public sealed record SampleQuery : IQuery<int>;
}
