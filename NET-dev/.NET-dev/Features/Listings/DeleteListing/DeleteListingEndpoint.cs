using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Listings.DeleteListing;

public static class DeleteListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapDelete("/{id}", Handle);

    private static async Task<Results<NoContent, NotFound, BadRequest<ProblemDetails>>> Handle(
        Guid id,
        IListingRepository listings,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(id, cancellationToken);
        if (listing is null)
            return TypedResults.NotFound();

        try
        {
            listing.EnsureCanBeDeleted();
        }
        catch (DomainException ex)
        {
            return ApiProblems.Invalid(ex.Message);
        }

        if (!await listings.DeleteAsync(id, cancellationToken))
            return TypedResults.NotFound();

        return TypedResults.NoContent();
    }
}