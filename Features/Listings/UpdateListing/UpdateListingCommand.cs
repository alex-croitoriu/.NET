using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.UpdateListing;

public sealed record UpdateListingCommand(
    Guid Id,
    string? Title,
    string? Description,
    ListingCategory Category,
    ItemCondition Condition,
    decimal Price,
    string? Currency);
