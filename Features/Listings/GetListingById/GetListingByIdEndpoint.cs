using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.GetListingById;

public static class GetListingByIdEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{id:guid}", Handle).WithName("GetListingById").AllowAnonymous()
        .WithSummary("Get a listing")
        .WithDescription("Returns one listing with its reservations. No token is needed.")
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<Results<Ok<GetListingByIdResponse>, ProblemHttpResult>> Handle(
        Guid id,
        IQueryHandler<GetListingByIdQuery, GetListingByIdResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetListingByIdQuery(id), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
