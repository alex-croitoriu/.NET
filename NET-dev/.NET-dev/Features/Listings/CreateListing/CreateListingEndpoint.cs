using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Listings.CreateListing;

public static class CreateListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/", Handle);

    private static async Task<Results<Created<CreateListingResponse>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>>> Handle(
        CreateListingRequest request,
        IListingRepository listings,
        IMemberRepository members,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (await members.GetByIdAsync(request.SellerId, cancellationToken) is null)
            return ApiProblems.Invalid($"Seller {request.SellerId} does not exist.");

        Listing listing;
        try
        {
            listing = Listing.Create(
                request.SellerId,
                request.Title,
                request.Description,
                request.Category,
                request.Condition,
                Money.Create(request.Price, request.Currency ?? Money.DefaultCurrency),
                clock.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return ApiProblems.Invalid(ex.Message);
        }

        if (!await listings.AddAsync(listing, cancellationToken))
            return ApiProblems.Duplicate($"A listing with Id {listing.Id} already exists.");

        return TypedResults.Created($"/api/v1/listings/{listing.Id}", CreateListingResponse.From(listing));
    }
}