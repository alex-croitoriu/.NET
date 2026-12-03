using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.AddListingPhoto;

public static class AddListingPhotoEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/{id:guid}/photos", Handle)
        .WithSummary("Add a photo to a listing")
        .WithDescription($"Uploads one photo for your Draft or Active listing as multipart/form-data, in the `file` field. JPEG, PNG or WebP (detected from the file's content), at most {ListingPhoto.MaxSizeBytes / (1024 * 1024)} MB, and at most {Listing.MaxPhotos} photos per listing. The first photo is the cover. 409 when the listing is Reserved or Sold, already has {Listing.MaxPhotos} photos, or was changed at the same moment.")
        .DisableAntiforgery()
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Created<AddListingPhotoResponse>, ProblemHttpResult>> Handle(
        Guid id,
        IFormFile? file,
        ICurrentUser currentUser,
        ICommandHandler<AddListingPhotoCommand, AddListingPhotoResponse> handler,
        CancellationToken cancellationToken)
    {
        await using var content = file?.OpenReadStream() ?? Stream.Null;
        var result = await handler.HandleAsync(
            new AddListingPhotoCommand(id, currentUser.MemberId, content), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Created(result.Value.Url, result.Value);
    }
}
