using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Listings.GetListings;

public static class GetListingsEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/", Handle);

    private static async Task<Results<Ok<GetListingsResponse>, BadRequest<ProblemDetails>>> Handle(
        IListingRepository listings,
        CancellationToken cancellationToken,
        ListingCategory? category,
        decimal? minPrice,
        decimal? maxPrice,
        int page = 1,
        int pageSize = Paging.DefaultPageSize)
    {
        if (Paging.Validate(page, pageSize) is { } error)
            return ApiProblems.Invalid(error);

        if (minPrice > maxPrice)
            return ApiProblems.Invalid("minPrice cannot be greater than maxPrice.");

        var all = await listings.GetAllAsync(cancellationToken);

        var filtered = all
            .Where(l => category is null || l.Category == category)
            .Where(l => minPrice is null || l.AskingPrice.Amount >= minPrice)
            .Where(l => maxPrice is null || l.AskingPrice.Amount <= maxPrice)
            .OrderBy(l => l.CreatedAt)
            .ThenBy(l => l.Id)
            .ToList();

        var items = filtered
            .Skip(Paging.Skip(page, pageSize))
            .Take(pageSize)
            .Select(ListingSummary.From)
            .ToList();

        return TypedResults.Ok(new GetListingsResponse(items, page, pageSize, filtered.Count));
    }
}