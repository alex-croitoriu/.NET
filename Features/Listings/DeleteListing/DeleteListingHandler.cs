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
            return Error.NotFound($"Listing {command.Id} was not found.");

        if (command.CallerId != listing.SellerId)
            return Error.Forbidden("Only the seller can delete this listing.");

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
