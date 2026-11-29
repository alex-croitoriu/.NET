using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Members.GetMyReservations;

public static class GetMyReservationsEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{memberId:guid}/reservations", Handle).WithName("GetMyReservations")
        .WithSummary("List your reservations")
        .WithDescription("Reservations you made as a buyer. `memberId` must be your own id.")
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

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