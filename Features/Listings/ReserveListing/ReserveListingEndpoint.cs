using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.ReserveListing;

public static class ReserveListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id:guid}/reservations", Handle);

    private static async Task<Results<CreatedAtRoute<ReserveListingResponse>, ProblemHttpResult>> Handle(
        Guid id,
        ICurrentUser currentUser,
        ICommandHandler<ReserveListingCommand, ReserveListingResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ReserveListingCommand(id, currentUser.MemberId), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        // Reservations have no route of their own; the buyer's reservation list is where the new one is read back.
        return TypedResults.CreatedAtRoute(result.Value, "GetMyReservations", new { memberId = result.Value.BuyerId });
    }
}
