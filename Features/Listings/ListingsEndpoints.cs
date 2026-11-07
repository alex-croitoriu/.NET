using Asp.Versioning.Builder;
using CampusMarket.Features.Common;
using CampusMarket.Features.Listings.ConfirmSale;
using CampusMarket.Features.Listings.CreateListing;
using CampusMarket.Features.Listings.DeleteListing;
using CampusMarket.Features.Listings.GetListingById;
using CampusMarket.Features.Listings.GetListings;
using CampusMarket.Features.Listings.PublishListing;
using CampusMarket.Features.Listings.ReserveListing;
using CampusMarket.Features.Listings.UpdateListing;

namespace CampusMarket.Features.Listings;

public static class ListingsEndpoints
{
    public static IServiceCollection AddListingsHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateListingCommand, CreateListingResponse>, CreateListingHandler>();
        services.AddScoped<ICommandHandler<UpdateListingCommand, UpdateListingResponse>, UpdateListingHandler>();
        services.AddScoped<ICommandHandler<PublishListingCommand, PublishListingResponse>, PublishListingHandler>();
        services.AddScoped<ICommandHandler<DeleteListingCommand>, DeleteListingHandler>();
        services.AddScoped<ICommandHandler<ReserveListingCommand, ReserveListingResponse>, ReserveListingHandler>();
        services.AddScoped<ICommandHandler<ConfirmSaleCommand, ConfirmSaleResponse>, ConfirmSaleHandler>();
        services.AddScoped<IQueryHandler<GetListingByIdQuery, GetListingByIdResponse>, GetListingByIdHandler>();
        services.AddScoped<IQueryHandler<GetListingsQuery, GetListingsResponse>, GetListingsHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapListingsEndpoints(this IEndpointRouteBuilder app, ApiVersionSet versionSet)
    {
        var group = app.MapGroup("/api/v{version:apiVersion}/listings")
            .WithTags("Listings")
            .WithApiVersionSet(versionSet)
            .RequireAuthorization();

        CreateListingEndpoint.Map(group);
        PublishListingEndpoint.Map(group);
        GetListingByIdEndpoint.Map(group);
        GetListingsEndpoint.Map(group);
        UpdateListingEndpoint.Map(group);
        DeleteListingEndpoint.Map(group);
        ReserveListingEndpoint.Map(group);
        ConfirmSaleEndpoint.Map(group);

        return app;
    }
}
