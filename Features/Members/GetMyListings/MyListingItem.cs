using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings;

namespace CampusMarket.Features.Members.GetMyListings;

public sealed record MyListingItem(
    Guid Id,
    string Title,
    ListingCategory Category,
    ItemCondition Condition,
    decimal Price,
    string Currency,
    ListingStatus Status,
    DateTimeOffset CreatedAt,
    string? CoverPhotoUrl)
{
    public static MyListingItem From(Listing l) => new(
        l.Id, l.Title, l.Category, l.Condition, l.AskingPrice.Amount, l.AskingPrice.Currency, l.Status, l.CreatedAt,
        l.Photos.Select(p => ListingPhotoUrl.For(l.Id, p.Id)).FirstOrDefault());
}
