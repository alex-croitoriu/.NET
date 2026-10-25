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

        try
        {
            listing.Update(
                command.Title,
                command.Description,
                command.Category,
                command.Condition,
                Money.Create(command.Price, command.Currency ?? Money.DefaultCurrency));
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Message);
        }

        if (!await listings.UpdateAsync(listing, cancellationToken))
            return Error.NotFound($"Listing {command.Id} was not found.");

        return UpdateListingResponse.From(listing);
    }
}
