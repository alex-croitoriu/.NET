using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.GetListings;

public sealed record ListingSummary(
    Guid Id,
    Guid SellerId,
    string Title,
    ListingCategory Category,
    ItemCondition Condition,
    decimal Price,
    string Currency,
    ListingStatus Status,
    string? CoverPhotoUrl)
{
    public static ListingSummary From(Listing l) => new(
        l.Id, l.SellerId, l.Title, l.Category, l.Condition, l.AskingPrice.Amount, l.AskingPrice.Currency, l.Status,
        l.Photos.Select(p => ListingPhotoUrl.For(l.Id, p.Id)).FirstOrDefault());
}