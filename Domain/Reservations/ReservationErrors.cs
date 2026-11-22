using CampusMarket.Domain.Common;

namespace CampusMarket.Domain.Reservations;

public static class ReservationErrors
{
    public static Error InvalidTransition(ReservationStatus from, ReservationStatus to) =>
        Error.Conflict($"A {from} reservation cannot become {to}.");

    public static Error NotFound(Guid id) => Error.NotFound($"Reservation {id} was not found.");

    public static readonly Error NotBuyer = Error.Forbidden("Only the buyer who made the reservation can cancel it.");
}
