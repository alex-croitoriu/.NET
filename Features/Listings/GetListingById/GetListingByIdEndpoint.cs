using System.Diagnostics;
using CampusMarket.Domain.Common;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Listings.GetListingById;

public static class GetListingByIdEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{id}", Handle).AllowAnonymous();

    private static async Task<Results<Ok<GetListingByIdResponse>, NotFound<ProblemDetails>>> Handle(
        Guid id,
        IQueryHandler<GetListingByIdQuery, GetListingByIdResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetListingByIdQuery(id), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
            _ => throw new UnreachableException($"GetListingById cannot return {result.Error.Type}.")
        };
    }
}
