using CampusMarket.Domain.Reservations;

namespace CampusMarket.Features.Listings.ReserveListing;

public sealed record ReserveListingResponse(
    Guid Id,
    Guid ListingId,
    Guid BuyerId,
    ReservationStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt)
{
    public static ReserveListingResponse From(Reservation r) =>
        new(r.Id, r.ListingId, r.BuyerId, r.Status, r.CreatedAt, r.ExpiresAt);
}
