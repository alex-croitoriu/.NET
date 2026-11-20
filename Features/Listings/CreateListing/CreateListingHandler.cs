using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.CreateListing;

public sealed class CreateListingHandler(
    IListingRepository listings,
    IMemberRepository members,
    TimeProvider clock) : ICommandHandler<CreateListingCommand, CreateListingResponse>
{
    public async Task<Result<CreateListingResponse>> HandleAsync(
        CreateListingCommand command,
        CancellationToken cancellationToken)
    {
        if (await members.GetByIdAsync(command.SellerId, cancellationToken) is null)
            return Error.Validation($"Seller {command.SellerId} does not exist.");

        var price = Money.Create(command.Price, command.Currency ?? Money.DefaultCurrency);
        if (price.IsFailure)
            return price.Error;

        var listing = Listing.Create(
            command.SellerId,
            command.Title,
            command.Description,
            command.Category,
            command.Condition,
            price.Value,
            clock.GetUtcNow());
        if (listing.IsFailure)
            return listing.Error;

        if (!await listings.AddAsync(listing.Value, cancellationToken))
            return Error.Conflict($"A listing with Id {listing.Value.Id} already exists.");

        return CreateListingResponse.From(listing.Value);
    }
}
