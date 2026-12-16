using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Domain.Bookings;
using RoomBooking.Domain.Rooms;
using RoomBooking.Shared.Messaging;
using RoomBooking.Shared.Persistence;

namespace RoomBooking.Features.Rooms.ListAvailableRooms;

public sealed record ListAvailableRoomsQuery(DateTimeOffset? From, DateTimeOffset? To, int? MinCapacity, string[]? Equipment)
    : IQuery<IReadOnlyList<AvailableRoomDto>>;

public sealed record AvailableRoomDto(Guid Id, string Name, int Capacity, IReadOnlyList<string> Equipment);

internal sealed class ListAvailableRoomsValidator : AbstractValidator<ListAvailableRoomsQuery>
{
    public ListAvailableRoomsValidator()
    {
        RuleFor(query => query.From).NotNull();
        RuleFor(query => query.To).NotNull().GreaterThan(query => query.From);
    }
}

internal sealed class ListAvailableRoomsHandler(AppDbContext db) : IRequestHandler<ListAvailableRoomsQuery, IReadOnlyList<AvailableRoomDto>>
{
    public async Task<IReadOnlyList<AvailableRoomDto>> Handle(ListAvailableRoomsQuery query, CancellationToken cancellationToken)
    {
        // PostgreSQL stores instants in UTC, and Npgsql refuses another offset.
        var from = query.From!.Value.ToUniversalTime();
        var to = query.To!.Value.ToUniversalTime();
        var minCapacity = query.MinCapacity ?? 0;
        var bookings = db.Set<Booking>().AsNoTracking()
            .Where(booking => booking.Status == BookingStatus.Confirmed && booking.Period.Start < to && booking.Period.End > from);
        var rooms = await db.Set<Room>()
            .AsNoTracking()
            .Where(room => room.Capacity >= minCapacity && !bookings.Any(booking => booking.RoomId == (Guid)(object)room.Id))
            .OrderBy(room => room.Capacity)
            .ThenBy(room => room.NormalizedName)
            .Select(room => new AvailableRoomDto(room.Id.Value, room.Name, room.Capacity, EF.Property<List<string>>(room, "_equipment")))
            .ToListAsync(cancellationToken);
        var equipment = query.Equipment ?? [];
        return [.. rooms.Where(room => equipment.All(item => room.Equipment.Contains(item, StringComparer.OrdinalIgnoreCase)))];
    }
}

internal static class ListAvailableRoomsEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/available", async ([AsParameters] ListAvailableRoomsQuery query, IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(query, cancellationToken)))
            .ProducesValidationProblem();
}
