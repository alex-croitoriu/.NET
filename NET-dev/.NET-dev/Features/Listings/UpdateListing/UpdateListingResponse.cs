using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.UpdateListing;

public sealed record UpdateListingResponse(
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
    DateTimeOffset CreatedAt)
{
    public static UpdateListingResponse From(Listing l) => new(
        l.Id, l.SellerId, l.Title, l.Description, l.Category, l.Condition,
        l.AskingPrice.Amount, l.AskingPrice.Currency, l.Status, l.Version, l.CreatedAt);
}