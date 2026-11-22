using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.GetListings;

public static class GetListingsEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/", Handle).AllowAnonymous();

    private static async Task<Results<Ok<GetListingsResponse>, ProblemHttpResult>> Handle(
        IQueryHandler<GetListingsQuery, GetListingsResponse> handler,
        ListingCategory? category,
        decimal? minPrice,
        decimal? maxPrice,
        ListingStatus? status,
        ListingSort sort = ListingSort.Oldest,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await handler.HandleAsync(
            new GetListingsQuery(category, minPrice, maxPrice, page, pageSize, status, sort), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
