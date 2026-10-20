using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Listings.PublishListing;

public static class PublishListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id}/publish", Handle);

    private static async Task<Results<Ok<PublishListingResponse>, BadRequest<ProblemDetails>, NotFound>> Handle(
        Guid id,
        IListingRepository listings,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(id, cancellationToken);
        if (listing is null)
            return TypedResults.NotFound();

        try
        {
            listing.Publish();
        }
        catch (DomainException ex)
        {
            return ApiProblems.Invalid(ex.Message);
        }

        if (!await listings.UpdateAsync(listing, cancellationToken))
            return TypedResults.NotFound();

        return TypedResults.Ok(PublishListingResponse.From(listing));
    }
}