using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.ReserveListing;

public static class ReserveListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id:guid}/reservations", Handle)
        .WithSummary("Reserve a listing")
        .WithDescription("Reserves an Active listing for you for 48 hours. 409 when it is your own listing, it is not Active, you already hold 3 active reservations, or another buyer reserved it at the same moment.")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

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
