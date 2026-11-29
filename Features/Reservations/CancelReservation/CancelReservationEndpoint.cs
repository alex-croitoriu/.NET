using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Reservations.CancelReservation;

public static class CancelReservationEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapDelete("/{id:guid}", Handle)
        .WithSummary("Cancel a reservation")
        .WithDescription("Cancels your active reservation and makes the listing Active again. Only the buyer who made it can cancel it.")
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(
        Guid id,
        ICurrentUser currentUser,
        ICommandHandler<CancelReservationCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CancelReservationCommand(id, currentUser.MemberId), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.NoContent();
    }
}