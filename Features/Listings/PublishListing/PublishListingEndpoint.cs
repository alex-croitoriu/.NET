using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.PublishListing;

public static class PublishListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id:guid}/publish", Handle)
        .WithSummary("Publish a listing")
        .WithDescription("Moves your Draft listing to Active so buyers can reserve it. Only the seller can publish, and only from Draft.")
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Ok<PublishListingResponse>, ProblemHttpResult>> Handle(
        Guid id,
        ICurrentUser currentUser,
        ICommandHandler<PublishListingCommand, PublishListingResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new PublishListingCommand(id, currentUser.MemberId), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
