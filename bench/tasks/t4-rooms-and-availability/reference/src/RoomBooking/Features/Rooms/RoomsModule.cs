using FluentValidation;
using RoomBooking.Features.Rooms.GetRoom;
using RoomBooking.Features.Rooms.ListAvailableRooms;
using RoomBooking.Features.Rooms.RegisterRoom;
using RoomBooking.Features.Rooms.ReplaceEquipment;
using RoomBooking.Shared.Messaging;

namespace RoomBooking.Features.Rooms;

public static class RoomsModule
{
    public const string Route = "/rooms";

    public static IServiceCollection AddRoomsModule(this IServiceCollection services) =>
        services
            .AddScoped<IRequestHandler<RegisterRoomCommand, Guid>, RegisterRoomHandler>()
            .AddScoped<IValidator<RegisterRoomCommand>, RegisterRoomValidator>()
            .AddScoped<IRequestHandler<ReplaceEquipmentCommand, bool>, ReplaceEquipmentHandler>()
            .AddScoped<IValidator<ReplaceEquipmentCommand>, ReplaceEquipmentValidator>()
            .AddScoped<IRequestHandler<GetRoomQuery, RoomDto?>, GetRoomHandler>()
            .AddScoped<IRequestHandler<ListAvailableRoomsQuery, IReadOnlyList<AvailableRoomDto>>, ListAvailableRoomsHandler>()
            .AddScoped<IValidator<ListAvailableRoomsQuery>, ListAvailableRoomsValidator>();

    public static IEndpointRouteBuilder MapRoomsModule(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(Route);
        RegisterRoomEndpoint.Map(group);
        ReplaceEquipmentEndpoint.Map(group);
        GetRoomEndpoint.Map(group);
        ListAvailableRoomsEndpoint.Map(group);
        return endpoints;
    }
}
