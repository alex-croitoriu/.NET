using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.ConfirmSale;

public static class ConfirmSaleEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id:guid}/confirm-sale", Handle)
        .WithSummary("Confirm the sale")
        .WithDescription("Marks your Reserved listing as Sold to the buyer holding the active reservation. Only the seller can confirm, and only while the listing is Reserved.")
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Ok<ConfirmSaleResponse>, ProblemHttpResult>> Handle(
        Guid id,
        ICurrentUser currentUser,
        ICommandHandler<ConfirmSaleCommand, ConfirmSaleResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ConfirmSaleCommand(id, currentUser.MemberId), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
