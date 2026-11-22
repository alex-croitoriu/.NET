using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.DeleteListing;

public sealed class DeleteListingHandler(IListingRepository listings, IUnitOfWork unitOfWork) : ICommandHandler<DeleteListingCommand>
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

        listings.Remove(listing);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return Result.Success();
    }
}
