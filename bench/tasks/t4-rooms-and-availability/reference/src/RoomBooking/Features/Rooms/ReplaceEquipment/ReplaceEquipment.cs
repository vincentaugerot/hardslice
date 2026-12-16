using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using RoomBooking.Domain.Rooms;
using RoomBooking.Shared.Messaging;
using RoomBooking.Shared.Persistence;

namespace RoomBooking.Features.Rooms.ReplaceEquipment;

public sealed record ReplaceEquipmentCommand([property: JsonIgnore] Guid? Id, IReadOnlyList<string>? Equipment) : ICommand<bool>;

internal sealed class ReplaceEquipmentValidator : AbstractValidator<ReplaceEquipmentCommand>
{
    public ReplaceEquipmentValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Equipment).NotNull();
        RuleForEach(command => command.Equipment).NotEmpty().MaximumLength(Room.EquipmentLength);
    }
}

internal sealed class ReplaceEquipmentHandler(AppDbContext db) : IRequestHandler<ReplaceEquipmentCommand, bool>
{
    public async Task<bool> Handle(ReplaceEquipmentCommand command, CancellationToken cancellationToken)
    {
        var room = await db.Set<Room>().FindAsync([new RoomId(command.Id!.Value)], cancellationToken);
        if (room is null)
            return false;

        room.ReplaceEquipment(command.Equipment!);
        return true;
    }
}

internal static class ReplaceEquipmentEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}/equipment", async Task<Results<NoContent, NotFound>> (Guid id, ReplaceEquipmentCommand command, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(command with { Id = id }, cancellationToken) ? TypedResults.NoContent() : TypedResults.NotFound())
            .ProducesValidationProblem();
}
