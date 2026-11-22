using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Members.GetMyListings;

public static class GetMyListingsEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{memberId:guid}/listings", Handle).WithName("GetMyListings");

    private static async Task<Results<Ok<GetMyListingsResponse>, ProblemHttpResult>> Handle(
        Guid memberId,
        ICurrentUser currentUser,
        IQueryHandler<GetMyListingsQuery, GetMyListingsResponse> handler,
        ListingStatus? status,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new GetMyListingsQuery(memberId, currentUser.MemberId, status), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
