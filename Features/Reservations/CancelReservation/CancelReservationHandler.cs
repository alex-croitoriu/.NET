using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Reservations.CancelReservation;

public sealed class CancelReservationHandler(IListingRepository listings, IUnitOfWork unitOfWork, TimeProvider clock)
    : ICommandHandler<CancelReservationCommand>
{
    public async Task<Result> HandleAsync(CancelReservationCommand command, CancellationToken cancellationToken)
    {
        var listing = await listings.GetByReservationIdAsync(command.ReservationId, cancellationToken);
        if (listing is null)
            return ReservationErrors.NotFound(command.ReservationId);

        var reservation = listing.Reservations.First(r => r.Id == command.ReservationId);
        if (reservation.BuyerId != command.BuyerId)
            return ReservationErrors.NotBuyer;

        var cancel = listing.CancelReservation(command.ReservationId, clock.GetUtcNow());
        if (cancel.IsFailure)
            return cancel.Error;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return Result.Success();
    }
}