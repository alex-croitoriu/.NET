using CampusMarket.Domain.Reservations;

namespace CampusMarket.Features.Listings.GetListingById;

public sealed record ReservationResponse(
    Guid Id,
    Guid BuyerId,
    ReservationStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt);