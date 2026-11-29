using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.UpdateListing;

public static class UpdateListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPut("/{id:guid}", Handle)
        .WithSummary("Update a listing")
        .WithDescription("Replaces the details of your listing. Reserved and Sold listings cannot be edited (400). 409 when someone else changed it at the same time.")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Ok<UpdateListingResponse>, ProblemHttpResult>> Handle(
        Guid id,
        UpdateListingRequest request,
        ICurrentUser currentUser,
        ICommandHandler<UpdateListingCommand, UpdateListingResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new UpdateListingCommand(
            id, currentUser.MemberId, request.Title, request.Description,
            request.Category, request.Condition, request.Price, request.Currency,
            request.OriginalPrice, request.PurchasedOn), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}