using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.DeleteListing;

public sealed class DeleteListingHandler(IListingRepository listings) : ICommandHandler<DeleteListingCommand>
{
    public async Task<Result> HandleAsync(DeleteListingCommand command, CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(command.Id, cancellationToken);
        if (listing is null)
            return Error.NotFound($"Listing {command.Id} was not found.");

        if (command.CallerId != listing.SellerId)
            return Error.Forbidden("Only the seller can delete this listing.");

        try
        {
            listing.EnsureCanBeDeleted();
        }
        catch (DomainException ex)
        {
            return Error.Conflict(ex.Message);
        }

        if (!await listings.DeleteAsync(command.Id, cancellationToken))
            return Error.NotFound($"Listing {command.Id} was not found.");

        return Result.Success();
    }
}
