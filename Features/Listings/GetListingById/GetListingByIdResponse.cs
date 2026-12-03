using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.GetListingById;

// OriginalPrice and SoldPrice are in Currency: the domain only accepts an original price in the
// asking price's currency, and a sale is recorded at the asking price.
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
    IReadOnlyList<ReservationResponse> Reservations,
    decimal? OriginalPrice,
    DateOnly? PurchasedOn,
    decimal? SoldPrice,
    DateTimeOffset? SoldAt,
    IReadOnlyList<ListingPhotoResponse> Photos)
{
    public static GetListingByIdResponse From(Listing l) => new(
        l.Id, l.SellerId, l.Title, l.Description, l.Category, l.Condition,
        l.AskingPrice.Amount, l.AskingPrice.Currency, l.Status, l.Version, l.CreatedAt,
        l.Reservations
            .Select(r => new ReservationResponse(r.Id, r.BuyerId, r.Status, r.CreatedAt, r.ExpiresAt))
            .ToList(),
        l.OriginalPrice?.Amount, l.PurchasedOn, l.SoldPrice?.Amount, l.SoldAt,
        l.Photos.Select(ListingPhotoResponse.From).ToList());
}
