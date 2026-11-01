using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.ConfirmSale;

public sealed class ConfirmSaleHandler(
    IListingRepository listings,
    TimeProvider clock) : ICommandHandler<ConfirmSaleCommand, ConfirmSaleResponse>
{
    public async Task<Result<ConfirmSaleResponse>> HandleAsync(
        ConfirmSaleCommand command,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (listing is null)
            return Error.NotFound($"Listing {command.ListingId} was not found.");

        if (command.SellerId != listing.SellerId)
            return Error.Forbidden("Only the seller can confirm the sale.");

        try
        {
            listing.ConfirmSale(command.SellerId, clock.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return Error.Conflict(ex.Message);
        }

        try
        {
            if (!await listings.UpdateAsync(listing, cancellationToken))
                return Error.NotFound($"Listing {command.ListingId} was not found.");
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return ConfirmSaleResponse.From(listing);
    }
}
