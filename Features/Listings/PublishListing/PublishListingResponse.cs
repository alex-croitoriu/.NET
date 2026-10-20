using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.PublishListing;

public sealed record PublishListingResponse(Guid Id, ListingStatus Status, int Version)
{
    public static PublishListingResponse From(Listing l) => new(l.Id, l.Status, l.Version);
}