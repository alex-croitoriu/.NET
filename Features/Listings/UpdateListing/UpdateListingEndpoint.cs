using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Listings.UpdateListing;

public static class UpdateListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPut("/{id}", Handle);

    private static async Task<Results<Ok<UpdateListingResponse>, BadRequest<ProblemDetails>, NotFound>> Handle(
        Guid id,
        UpdateListingRequest request,
        IListingRepository listings,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(id, cancellationToken);
        if (listing is null)
            return TypedResults.NotFound();

        try
        {
            listing.Update(
                request.Title,
                request.Description,
                request.Category,
                request.Condition,
                Money.Create(request.Price, request.Currency ?? Money.DefaultCurrency));
        }
        catch (DomainException ex)
        {
            return ApiProblems.Invalid(ex.Message);
        }

        if (!await listings.UpdateAsync(listing, cancellationToken))
            return TypedResults.NotFound();

        return TypedResults.Ok(UpdateListingResponse.From(listing));
    }
}