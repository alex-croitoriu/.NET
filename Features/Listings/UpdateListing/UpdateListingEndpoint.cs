using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.UpdateListing;

public static class UpdateListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPut("/{id:guid}", Handle);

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