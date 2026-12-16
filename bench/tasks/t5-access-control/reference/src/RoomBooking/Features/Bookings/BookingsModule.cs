using FluentValidation;
using RoomBooking.Domain.Bookings.Events;
using RoomBooking.Features.Bookings.CancelBooking;
using RoomBooking.Features.Bookings.ConfirmBooking;
using RoomBooking.Features.Bookings.GetBooking;
using RoomBooking.Features.Bookings.ListRoomBookings;
using RoomBooking.Features.Bookings.RescheduleBooking;
using RoomBooking.Features.Bookings.NotifyCancellation;
using RoomBooking.Features.Bookings.NotifyConfirmation;
using RoomBooking.Shared.Messaging;

namespace RoomBooking.Features.Bookings;

public static class BookingsModule
{
    // The route of the group that maps the endpoints of the module: the integration tests of its slices call theirs under it.
    public const string Route = "/bookings";

    // Handlers are registered by their contract only: endpoints reach them through IMediator, never directly.
    public static IServiceCollection AddBookingsModule(this IServiceCollection services, IConfiguration configuration) =>
        services
            .AddHttpClient()
            .Configure<AccessControlOptions>(configuration.GetSection(AccessControlOptions.Section))
            .AddScoped<IAccessControl, AccessControlWebhook>()
            .AddAfterCommitHandler<BookingConfirmed, NotifyConfirmationHandler>("bookings.notify-confirmation")
            .AddAfterCommitHandler<BookingCancelled, NotifyCancellationHandler>("bookings.notify-cancellation")
            .AddScoped<IRequestHandler<ConfirmBookingCommand, Guid>, ConfirmBookingHandler>()
            .AddScoped<IValidator<ConfirmBookingCommand>, ConfirmBookingValidator>()
            .AddScoped<IRequestHandler<CancelBookingCommand, bool>, CancelBookingHandler>()
            .AddScoped<IValidator<CancelBookingCommand>, CancelBookingValidator>()
            .AddScoped<IRequestHandler<GetBookingQuery, BookingDto?>, GetBookingHandler>()
            .AddScoped<IRequestHandler<ListRoomBookingsQuery, IReadOnlyList<RoomBookingDto>>, ListRoomBookingsHandler>()
            .AddScoped<IValidator<ListRoomBookingsQuery>, ListRoomBookingsValidator>()
            .AddScoped<IRequestHandler<RescheduleBookingCommand, bool>, RescheduleBookingHandler>()
            .AddScoped<IValidator<RescheduleBookingCommand>, RescheduleBookingValidator>();

    public static IEndpointRouteBuilder MapBookingsModule(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(Route);
        ConfirmBookingEndpoint.Map(group);
        CancelBookingEndpoint.Map(group);
        GetBookingEndpoint.Map(group);
        ListRoomBookingsEndpoint.Map(group);
        RescheduleBookingEndpoint.Map(group);
        return endpoints;
    }
}
