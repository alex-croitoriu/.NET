using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Members.GetMyListings;

public sealed record MyListingItem(
    Guid Id,
    string Title,
    ListingCategory Category,
    ItemCondition Condition,
    decimal Price,
    string Currency,
    ListingStatus Status,
    DateTimeOffset CreatedAt)
{
    public static MyListingItem From(Listing l) => new(
        l.Id, l.Title, l.Category, l.Condition, l.AskingPrice.Amount, l.AskingPrice.Currency, l.Status, l.CreatedAt);
}
