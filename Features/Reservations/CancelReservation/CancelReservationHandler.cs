using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Reservations.CancelReservation;

public sealed class CancelReservationHandler(IListingRepository listings, TimeProvider clock)
    : ICommandHandler<CancelReservationCommand>
{
    public async Task<Result> HandleAsync(CancelReservationCommand command, CancellationToken cancellationToken)
    {
        if (command.BuyerId == Guid.Empty)
            return Error.Validation("BuyerId is required.");

        var listing = await listings.GetByReservationIdAsync(command.ReservationId, cancellationToken);
        if (listing is null)
            return Error.NotFound($"Reservation {command.ReservationId} was not found.");

        var reservation = listing.Reservations.First(r => r.Id == command.ReservationId);
        if (reservation.BuyerId != command.BuyerId)
            return Error.Forbidden("Only the buyer who made the reservation can cancel it.");

        try
        {
            listing.CancelReservation(command.ReservationId, clock.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return Error.Conflict(ex.Message);
        }

        try
        {
            if (!await listings.UpdateAsync(listing, cancellationToken))
                return Error.NotFound($"Reservation {command.ReservationId} was not found.");
        }
        catch (ConcurrencyConflictException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return Result.Success();
    }
}