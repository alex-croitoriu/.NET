using System.ComponentModel;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.GetListings;

public static class GetListingsEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/", Handle).AllowAnonymous()
        .WithSummary("Browse listings")
        .WithDescription("Pages through listings, filtered by a free-text search, category, asking-price range and status (Active, Reserved and Sold when `status` is omitted). Drafts are never listed, even for their seller. No token is needed.")
        .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<Results<Ok<GetListingsResponse>, ProblemHttpResult>> Handle(
        IQueryHandler<GetListingsQuery, GetListingsResponse> handler,
        [Description("Words to find in the title or description. Every word must appear; case and diacritics are ignored (\"carti\" finds \"Cărți\"). At most 100 characters.")] string? search,
        [Description("Only listings in this category.")] ListingCategory? category,
        [Description("Lowest asking price, inclusive.")] decimal? minPrice,
        [Description("Highest asking price, inclusive. Cannot be lower than minPrice.")] decimal? maxPrice,
        [Description("Only listings in this status: Active, Reserved or Sold. Draft is rejected with 400.")] ListingStatus? status,
        [Description("Order by creation time.")] ListingSort sort = ListingSort.Oldest,
        [Description("1-based page number.")] int page = 1,
        [Description("Items per page, 1 to 100.")] int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await handler.HandleAsync(
            new GetListingsQuery(category, minPrice, maxPrice, page, pageSize, status, sort, search), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
