using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Domain.Rooms;
using RoomBooking.Shared.Messaging;
using RoomBooking.Shared.Persistence;

namespace RoomBooking.Features.Rooms.GetRoom;

public sealed record GetRoomQuery(Guid RoomId) : IQuery<RoomDto?>;

public sealed record RoomDto(Guid Id, string Name, int Capacity, IReadOnlyList<string> Equipment);

internal sealed class GetRoomHandler(AppDbContext db) : IRequestHandler<GetRoomQuery, RoomDto?>
{
    public Task<RoomDto?> Handle(GetRoomQuery query, CancellationToken cancellationToken)
    {
        var id = new RoomId(query.RoomId);
        return db.Set<Room>()
            .AsNoTracking()
            .Where(room => room.Id == id)
            .Select(room => new RoomDto(room.Id.Value, room.Name, room.Capacity, EF.Property<List<string>>(room, "_equipment")))
            .SingleOrDefaultAsync(cancellationToken);
    }
}

internal static class GetRoomEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:guid}", async Task<Results<Ok<RoomDto>, NotFound>> (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
            await mediator.Send(new GetRoomQuery(id), cancellationToken) is { } room ? TypedResults.Ok(room) : TypedResults.NotFound());
}
