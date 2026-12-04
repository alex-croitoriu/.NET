using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.RemoveListingPhoto;

public static class RemoveListingPhotoEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapDelete("/{id:guid}/photos/{photoId:guid}", Handle)
        .WithSummary("Remove a photo from a listing")
        .WithDescription("Deletes one photo of your Draft or Active listing. 409 when the listing is Reserved or Sold, or was changed at the same moment.")
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(
        Guid id,
        Guid photoId,
        ICurrentUser currentUser,
        ICommandHandler<RemoveListingPhotoCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new RemoveListingPhotoCommand(id, photoId, currentUser.MemberId), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.NoContent();
    }
}
