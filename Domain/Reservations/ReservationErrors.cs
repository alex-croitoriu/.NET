using CampusMarket.Domain.Common;

namespace CampusMarket.Domain.Reservations;

public static class ReservationErrors
{
    public static Error InvalidTransition(ReservationStatus from, ReservationStatus to) =>
        Error.Conflict($"A {from} reservation cannot become {to}.");
}
