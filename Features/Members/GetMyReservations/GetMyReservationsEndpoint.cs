using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Members.GetMyReservations;

public static class GetMyReservationsEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{memberId:guid}/reservations", Handle).WithName("GetMyReservations");

    private static async Task<Results<Ok<GetMyReservationsResponse>, ProblemHttpResult>> Handle(
        Guid memberId,
        ICurrentUser currentUser,
        IQueryHandler<GetMyReservationsQuery, GetMyReservationsResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new GetMyReservationsQuery(memberId, currentUser.MemberId), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}