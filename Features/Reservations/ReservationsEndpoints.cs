using Asp.Versioning.Builder;
using CampusMarket.Features.Common;
using CampusMarket.Features.Reservations.CancelReservation;

namespace CampusMarket.Features.Reservations;

public static class ReservationsEndpoints
{
    public static IServiceCollection AddReservationsHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CancelReservationCommand>, CancelReservationHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapReservationsEndpoints(this IEndpointRouteBuilder app, ApiVersionSet versionSet)
    {
        var group = app.MapGroup("/api/v{version:apiVersion}/reservations")
            .WithTags("Reservations")
            .WithApiVersionSet(versionSet)
            .RequireAuthorization();        

        CancelReservationEndpoint.Map(group);

        return app;
    }
}