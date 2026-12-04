using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.RemoveListingPhoto;

public sealed class RemoveListingPhotoHandler(
    IListingRepository listings,
    IListingPhotoStorage storage,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<RemoveListingPhotoCommand>
{
    public async Task<Result> HandleAsync(RemoveListingPhotoCommand command, CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (listing is null)
            return ListingErrors.NotFound(command.ListingId);

        var remove = listing.RemovePhoto(command.CallerId, command.PhotoId, clock.GetUtcNow());
        if (remove.IsFailure)
            return remove.Error;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        // Only after the commit: a failed commit must leave the photo readable.
        await storage.DeleteAsync(command.PhotoId, CancellationToken.None);
        return Result.Success();
    }
}
