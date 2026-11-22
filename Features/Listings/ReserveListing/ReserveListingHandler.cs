using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.ReserveListing;

public sealed class ReserveListingHandler(
    IListingRepository listings,
    IMemberRepository members,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<ReserveListingCommand, ReserveListingResponse>
{
    public async Task<Result<ReserveListingResponse>> HandleAsync(
        ReserveListingCommand command,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (listing is null)
            return ListingErrors.NotFound(command.ListingId);

        if (await members.GetByIdAsync(command.BuyerId, cancellationToken) is null)
            return MemberErrors.BuyerNotFound(command.BuyerId);

        var now = clock.GetUtcNow();
        var buyerListings = await listings.GetByBuyerIdAsync(command.BuyerId, cancellationToken);
        var activeReservations = buyerListings
            .SelectMany(l => l.Reservations)
            .Count(r => r.BuyerId == command.BuyerId && r.IsActiveAt(now));

        var reservation = listing.Reserve(command.BuyerId, activeReservations, now);
        if (reservation.IsFailure)
            return reservation.Error;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return ReserveListingResponse.From(reservation.Value);
    }
}
