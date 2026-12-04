using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.GetListingById;

public static class GetListingByIdEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{id:guid}", Handle).WithName("GetListingById").AllowAnonymous()
        .WithSummary("Get a listing")
        .WithDescription("Returns one listing with its reservations and photos. No token is needed for a published listing. A Draft is returned only to its seller, who must send their token; anyone else gets 404, as for an unknown id.")
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<Results<Ok<GetListingByIdResponse>, ProblemHttpResult>> Handle(
        Guid id,
        ICurrentUser currentUser,
        IQueryHandler<GetListingByIdQuery, GetListingByIdResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetListingByIdQuery(id, currentUser.SignedInMemberId), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
