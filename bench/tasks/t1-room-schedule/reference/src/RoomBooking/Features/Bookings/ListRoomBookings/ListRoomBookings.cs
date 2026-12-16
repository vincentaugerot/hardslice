using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Domain.Bookings;
using RoomBooking.Shared.Messaging;
using RoomBooking.Shared.Persistence;

namespace RoomBooking.Features.Bookings.ListRoomBookings;

public sealed record ListRoomBookingsQuery(Guid? RoomId, DateTimeOffset? From, DateTimeOffset? To, bool? IncludeCancelled)
    : IQuery<IReadOnlyList<RoomBookingDto>>;

public sealed record RoomBookingDto(Guid Id, Guid RoomId, DateTimeOffset Start, DateTimeOffset End, string Status);

internal sealed class ListRoomBookingsValidator : AbstractValidator<ListRoomBookingsQuery>
{
    public ListRoomBookingsValidator()
    {
        RuleFor(query => query.RoomId).NotEmpty();
        RuleFor(query => query.From).NotNull();
        RuleFor(query => query.To).NotNull().GreaterThan(query => query.From);
    }
}

internal sealed class ListRoomBookingsHandler(AppDbContext db) : IRequestHandler<ListRoomBookingsQuery, IReadOnlyList<RoomBookingDto>>
{
    public async Task<IReadOnlyList<RoomBookingDto>> Handle(ListRoomBookingsQuery query, CancellationToken cancellationToken)
    {
        // PostgreSQL stores instants in UTC, and Npgsql refuses another offset.
        var from = query.From!.Value.ToUniversalTime();
        var to = query.To!.Value.ToUniversalTime();
        var includeCancelled = query.IncludeCancelled == true;
        return await db.Set<Booking>()
            .AsNoTracking()
            .Where(booking => booking.RoomId == query.RoomId
                && booking.Period.Start < to
                && booking.Period.End > from
                && (includeCancelled || booking.Status != BookingStatus.Cancelled))
            .OrderBy(booking => booking.Period.Start)
            .Select(booking => new RoomBookingDto(
                booking.Id.Value, booking.RoomId, booking.Period.Start, booking.Period.End, booking.Status.ToString()))
            .ToListAsync(cancellationToken);
    }
}

internal static class ListRoomBookingsEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", async ([AsParameters] ListRoomBookingsQuery query, IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(query, cancellationToken)))
            .ProducesValidationProblem();
}
