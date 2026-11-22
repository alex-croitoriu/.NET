using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.PublishListing;

public sealed class PublishListingHandler(IListingRepository listings, IUnitOfWork unitOfWork)
    : ICommandHandler<PublishListingCommand, PublishListingResponse>
{
    public async Task<Result<PublishListingResponse>> HandleAsync(
        PublishListingCommand command,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(command.Id, cancellationToken);
        if (listing is null)
            return ListingErrors.NotFound(command.Id);

        if (command.CallerId != listing.SellerId)
            return ListingErrors.NotSellerToPublish;

        var publish = listing.Publish();
        if (publish.IsFailure)
            return publish.Error;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return PublishListingResponse.From(listing);
    }
}
