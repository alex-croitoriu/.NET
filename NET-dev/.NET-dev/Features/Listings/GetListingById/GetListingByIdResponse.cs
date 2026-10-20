using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.GetListingById;

public sealed record GetListingByIdResponse(
    Guid Id,
    Guid SellerId,
    string Title,
    string Description,
    ListingCategory Category,
    ItemCondition Condition,
    decimal Price,
    string Currency,
    ListingStatus Status,
    int Version,
    DateTimeOffset CreatedAt,
    IReadOnlyList<ReservationResponse> Reservations)
{
    public static GetListingByIdResponse From(Listing l) => new(
        l.Id, l.SellerId, l.Title, l.Description, l.Category, l.Condition,
        l.AskingPrice.Amount, l.AskingPrice.Currency, l.Status, l.Version, l.CreatedAt,
        l.Reservations
            .Select(r => new ReservationResponse(r.Id, r.BuyerId, r.Status, r.CreatedAt, r.ExpiresAt))
            .ToList());
}