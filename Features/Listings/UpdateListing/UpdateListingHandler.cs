using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.UpdateListing;

public sealed class UpdateListingHandler(IListingRepository listings)
    : ICommandHandler<UpdateListingCommand, UpdateListingResponse>
{
    public async Task<Result<UpdateListingResponse>> HandleAsync(
        UpdateListingCommand command,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(command.Id, cancellationToken);
        if (listing is null)
            return Error.NotFound($"Listing {command.Id} was not found.");

        if (command.CallerId != listing.SellerId)
            return Error.Forbidden("Only the seller can update this listing.");

        var price = Money.Create(command.Price, command.Currency ?? Money.DefaultCurrency);
        if (price.IsFailure)
            return price.Error;

        var update = listing.Update(
            command.Title,
            command.Description,
            command.Category,
            command.Condition,
            price.Value);
        if (update.IsFailure)
            return update.Error;

        try
        {
            if (!await listings.UpdateAsync(listing, cancellationToken))
                return Error.NotFound($"Listing {command.Id} was not found.");
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return UpdateListingResponse.From(listing);
    }
}
