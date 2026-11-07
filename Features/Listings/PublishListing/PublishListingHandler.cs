using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.PublishListing;

public sealed class PublishListingHandler(IListingRepository listings)
    : ICommandHandler<PublishListingCommand, PublishListingResponse>
{
    public async Task<Result<PublishListingResponse>> HandleAsync(
        PublishListingCommand command,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(command.Id, cancellationToken);
        if (listing is null)
            return Error.NotFound($"Listing {command.Id} was not found.");

        if (command.CallerId != listing.SellerId)
            return Error.Forbidden("Only the seller can publish this listing.");

        try
        {
            listing.Publish();
        }
        catch (DomainException ex)
        {
            return Error.Conflict(ex.Message);
        }

        try
        {
            if (!await listings.UpdateAsync(listing, cancellationToken))
                return Error.NotFound($"Listing {command.Id} was not found.");
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return PublishListingResponse.From(listing);
    }
}
