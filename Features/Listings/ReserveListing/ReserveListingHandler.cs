using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.ReserveListing;

public sealed class ReserveListingHandler(
    IListingRepository listings,
    IMemberRepository members,
    TimeProvider clock) : ICommandHandler<ReserveListingCommand, ReserveListingResponse>
{
    public async Task<Result<ReserveListingResponse>> HandleAsync(
        ReserveListingCommand command,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (listing is null)
            return Error.NotFound($"Listing {command.ListingId} was not found.");

        if (await members.GetByIdAsync(command.BuyerId, cancellationToken) is null)
            return Error.Validation($"Buyer {command.BuyerId} does not exist.");

        var now = clock.GetUtcNow();
        var buyerListings = await listings.GetByBuyerIdAsync(command.BuyerId, cancellationToken);
        var activeReservations = buyerListings
            .SelectMany(l => l.Reservations)
            .Count(r => r.BuyerId == command.BuyerId && r.IsActiveAt(now));

        Reservation reservation;
        try
        {
            reservation = listing.Reserve(command.BuyerId, activeReservations, now);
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

        return ReserveListingResponse.From(reservation);
    }
}
