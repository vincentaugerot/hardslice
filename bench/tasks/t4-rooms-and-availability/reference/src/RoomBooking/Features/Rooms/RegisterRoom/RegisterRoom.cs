using FluentValidation;
using RoomBooking.Domain.Rooms;
using RoomBooking.Shared.Messaging;
using RoomBooking.Shared.Persistence;

namespace RoomBooking.Features.Rooms.RegisterRoom;

public sealed record RegisterRoomCommand(string? Name, int Capacity, IReadOnlyList<string>? Equipment) : ICommand<Guid>;

internal sealed class RegisterRoomValidator : AbstractValidator<RegisterRoomCommand>
{
    public RegisterRoomValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(Room.NameLength);
        RuleFor(command => command.Capacity).GreaterThanOrEqualTo(1);
        RuleForEach(command => command.Equipment).NotEmpty().MaximumLength(Room.EquipmentLength);
    }
}

// The unique index on the name answers 409 to a name already taken, through the pipeline.
internal sealed class RegisterRoomHandler(AppDbContext db) : IRequestHandler<RegisterRoomCommand, Guid>
{
    public Task<Guid> Handle(RegisterRoomCommand command, CancellationToken cancellationToken)
    {
        var room = Room.Register(command.Name!, command.Capacity, command.Equipment ?? []);
        db.Set<Room>().Add(room);
        return Task.FromResult(room.Id.Value);
    }
}

internal static class RegisterRoomEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/", async (RegisterRoomCommand command, IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Created($"{RoomsModule.Route}/{await mediator.Send(command, cancellationToken)}"))
            .ProducesValidationProblem();
}
