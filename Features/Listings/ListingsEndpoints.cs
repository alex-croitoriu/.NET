using Asp.Versioning.Builder;
using CampusMarket.Features.Listings.AddListingPhoto;
using CampusMarket.Features.Listings.ConfirmSale;
using CampusMarket.Features.Listings.CreateListing;
using CampusMarket.Features.Listings.DeleteListing;
using CampusMarket.Features.Listings.GetListingById;
using CampusMarket.Features.Listings.GetListingPhoto;
using CampusMarket.Features.Listings.GetListings;
using CampusMarket.Features.Listings.PublishListing;
using CampusMarket.Features.Listings.RemoveListingPhoto;
using CampusMarket.Features.Listings.ReserveListing;
using CampusMarket.Features.Listings.SuggestPrice;
using CampusMarket.Features.Listings.UpdateListing;

namespace CampusMarket.Features.Listings;

public static class ListingsEndpoints
{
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
        AddListingPhotoEndpoint.Map(group);
        RemoveListingPhotoEndpoint.Map(group);
        GetListingPhotoEndpoint.Map(group);
        SuggestPriceEndpoint.Map(group);

        return app;
    }
}
