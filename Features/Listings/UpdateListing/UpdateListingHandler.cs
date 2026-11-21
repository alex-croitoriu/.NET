using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.UpdateListing;

public sealed class UpdateListingHandler(
    IListingRepository listings,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<UpdateListingCommand, UpdateListingResponse>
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

        Money? originalPrice = null;
        if (command.OriginalPrice is { } originalAmount)
        {
            var original = Money.Create(originalAmount, command.Currency ?? Money.DefaultCurrency);
            if (original.IsFailure)
                return original.Error;
            originalPrice = original.Value;
        }

        var update = listing.Update(
            command.Title,
            command.Description,
            command.Category,
            command.Condition,
            price.Value,
            originalPrice,
            command.PurchasedOn,
            clock.GetUtcNow());
        if (update.IsFailure)
            return update.Error;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return UpdateListingResponse.From(listing);
    }
}