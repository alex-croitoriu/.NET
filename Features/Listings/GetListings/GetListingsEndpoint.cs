using System.Diagnostics;
using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Listings.GetListings;

public static class GetListingsEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/", Handle).AllowAnonymous();

    private static async Task<Results<Ok<GetListingsResponse>, BadRequest<ProblemDetails>>> Handle(
        IQueryHandler<GetListingsQuery, GetListingsResponse> handler,
        ListingCategory? category,
        decimal? minPrice,
        decimal? maxPrice,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await handler.HandleAsync(
            new GetListingsQuery(category, minPrice, maxPrice, page, pageSize), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => ApiProblems.Invalid(result.Error.Message),
            _ => throw new UnreachableException($"GetListings cannot return {result.Error.Type}.")
        };
    }
}
