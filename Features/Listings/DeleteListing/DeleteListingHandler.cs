using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.DeleteListing;

public sealed class DeleteListingHandler(
    IListingRepository listings,
    IListingPhotoStorage photoStorage,
    IUnitOfWork unitOfWork) : ICommandHandler<DeleteListingCommand>
{
    public async Task<Result> HandleAsync(DeleteListingCommand command, CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(command.Id, cancellationToken);
        if (listing is null)
            return ListingErrors.NotFound(command.Id);

        if (command.CallerId != listing.SellerId)
            return ListingErrors.NotSellerToDelete;

        var delete = listing.CheckCanBeDeleted();
        if (delete.IsFailure)
            return delete.Error;

        var photoIds = listing.Photos.Select(p => p.Id).ToList();

        listings.Remove(listing);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        foreach (var photoId in photoIds)
            await photoStorage.DeleteAsync(photoId, CancellationToken.None);

        return Result.Success();
    }
}
