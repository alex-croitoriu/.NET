using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.UpdateListing;

public sealed record UpdateListingCommand(
    Guid Id,
    Guid CallerId,
    string? Title,
    string? Description,
    ListingCategory Category,
    ItemCondition Condition,
    decimal Price,
    string? Currency,
    decimal? OriginalPrice = null,
    DateOnly? PurchasedOn = null);