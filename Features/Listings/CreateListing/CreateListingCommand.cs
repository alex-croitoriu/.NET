using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.CreateListing;

public sealed record CreateListingCommand(
    Guid SellerId,
    string? Title,
    string? Description,
    ListingCategory Category,
    ItemCondition Condition,
    decimal Price,
    string? Currency,
    decimal? OriginalPrice = null,
    DateOnly? PurchasedOn = null);