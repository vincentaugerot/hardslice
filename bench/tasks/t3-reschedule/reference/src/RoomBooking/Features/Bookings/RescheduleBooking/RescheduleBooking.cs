using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Domain.Bookings;
using RoomBooking.Shared.Messaging;
using RoomBooking.Shared.Persistence;

namespace RoomBooking.Features.Bookings.RescheduleBooking;

public sealed record RescheduleBookingCommand([property: JsonIgnore] Guid? Id, DateTimeOffset? Start, DateTimeOffset? End) : ICommand<bool>;

internal sealed class RescheduleBookingValidator : AbstractValidator<RescheduleBookingCommand>
{
    public RescheduleBookingValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Start).NotNull();
        RuleFor(command => command.End).NotNull();
    }
}

internal sealed class RescheduleBookingHandler(AppDbContext db, TimeProvider timeProvider) : IRequestHandler<RescheduleBookingCommand, bool>
{
    public async Task<bool> Handle(RescheduleBookingCommand command, CancellationToken cancellationToken)
    {
        var booking = await db.Set<Booking>().FindAsync([new BookingId(command.Id!.Value)], cancellationToken);
        if (booking is null)
            return false;

        var period = new BookingPeriod(command.Start!.Value, command.End!.Value);
        var existingBookings = await db.Set<Booking>()
            .Where(other => other.RoomId == booking.RoomId
                && other.Status == BookingStatus.Confirmed
                && other.Period.Start < period.End
                && other.Period.End > period.Start)
            .ToListAsync(cancellationToken);

        booking.Reschedule(period, existingBookings, timeProvider.GetUtcNow());
        try
        {
            // Saved early, inside the command transaction, only to translate the database's rejection.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (BookingOverlap.IsRejectedByDatabase(exception))
        {
            throw new BookingConflictException(booking.RoomId, period);
        }

        return true;
    }
}

internal static class RescheduleBookingEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}/period", async Task<Results<NoContent, NotFound>> (Guid id, RescheduleBookingCommand command, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(command with { Id = id }, cancellationToken) ? TypedResults.NoContent() : TypedResults.NotFound())
            .ProducesValidationProblem();
}
