using Microsoft.Extensions.DependencyInjection;
using MyApp.Shared.Messaging;

namespace MyApp.Tests.Shared.Messaging;

// The metadata that each module declares for its commands, read by a module across the application without depending on them.
public sealed class CommandMetadataTests
{
    [Fact]
    public void Reads_the_metadata_that_each_command_declares_by_its_type()
    {
        using var services = new ServiceCollection()
            .AddCommandMetadata<RenameRoom, ActivityLabel>(new ActivityLabel("Room renamed"))
            .AddCommandMetadata<CloseRoom, ActivityLabel>(new ActivityLabel("Room closed"))
            .AddCommandMetadata<CloseRoom, Audience>(new Audience("Managers"))
            .BuildServiceProvider();

        var labels = services.GetRequiredService<ICommandMetadata<ActivityLabel>>();

        labels.TryGet(typeof(RenameRoom), out var renamed).ShouldBeTrue();
        renamed.ShouldBe(new ActivityLabel("Room renamed"));
        labels.All.Keys.ShouldBe([typeof(RenameRoom), typeof(CloseRoom)], ignoreOrder: true);
        services.GetRequiredService<ICommandMetadata<Audience>>().All.ShouldHaveSingleItem().Key.ShouldBe(typeof(CloseRoom));
    }

    [Fact]
    public void A_command_without_declaration_has_no_metadata()
    {
        using var services = new ServiceCollection()
            .AddCommandMetadata<RenameRoom, ActivityLabel>(new ActivityLabel("Room renamed"))
            .BuildServiceProvider();

        services.GetRequiredService<ICommandMetadata<ActivityLabel>>().TryGet(typeof(CloseRoom), out _).ShouldBeFalse();
    }

    [Fact]
    public void Refuses_a_command_that_declares_the_same_metadata_twice()
    {
        using var services = new ServiceCollection()
            .AddCommandMetadata<RenameRoom, ActivityLabel>(new ActivityLabel("Room renamed"))
            .AddCommandMetadata<RenameRoom, ActivityLabel>(new ActivityLabel("Room renamed again"))
            .BuildServiceProvider();

        Should.Throw<InvalidOperationException>(() => services.GetRequiredService<ICommandMetadata<ActivityLabel>>())
            .Message.ShouldContain("RenameRoom declares its ActivityLabel twice");
    }

    [Fact]
    public void Refuses_metadata_for_a_request_that_is_no_command()
    {
        Should.Throw<ArgumentException>(() => new ServiceCollection().AddCommandMetadata<ReadRoom, ActivityLabel>(new ActivityLabel("Room read")))
            .Message.ShouldContain("ReadRoom is no ICommand<TResponse>");
    }

    public sealed record ActivityLabel(string Label);

    public sealed record Audience(string Role);

    public sealed record RenameRoom(string Name) : ICommand<bool>;

    public sealed record CloseRoom : ICommand<bool>;

    public sealed record ReadRoom : IQuery<bool>;
}
