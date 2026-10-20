using CampusMarket.Domain.Listings;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.GetListingById;

public static class GetListingByIdEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{id}", Handle);

    private static async Task<Results<Ok<GetListingByIdResponse>, NotFound>> Handle(
        Guid id,
        IListingRepository listings,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(id, cancellationToken);
        if (listing is null)
            return TypedResults.NotFound();

        return TypedResults.Ok(GetListingByIdResponse.From(listing));
    }
}