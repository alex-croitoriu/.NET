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

        Listing listing;
        try
        {
            listing = Listing.Create(
                command.SellerId,
                command.Title,
                command.Description,
                command.Category,
                command.Condition,
                Money.Create(command.Price, command.Currency ?? Money.DefaultCurrency),
                clock.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Message);
        }

        if (!await listings.AddAsync(listing, cancellationToken))
            return Error.Conflict($"A listing with Id {listing.Id} already exists.");

        return CreateListingResponse.From(listing);
    }
}
