using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.CreateListing;

public sealed class CreateListingHandler(
    IListingRepository listings,
    IMemberRepository members,
    IUnitOfWork unitOfWork,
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

        Money? originalPrice = null;
        if (command.OriginalPrice is { } originalAmount)
        {
            var original = Money.Create(originalAmount, command.Currency ?? Money.DefaultCurrency);
            if (original.IsFailure)
                return original.Error;
            originalPrice = original.Value;
        }

        var listing = Listing.Create(
            command.SellerId,
            command.Title,
            command.Description,
            command.Category,
            command.Condition,
            price.Value,
            clock.GetUtcNow(),
            originalPrice: originalPrice,
            purchasedOn: command.PurchasedOn);
        if (listing.IsFailure)
            return listing.Error;

        listings.Add(listing.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return CreateListingResponse.From(listing.Value);
    }
}