using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.ConfirmSale;

public sealed record ConfirmSaleResponse(Guid Id, ListingStatus Status, int Version)
{
    public static ConfirmSaleResponse From(Listing l) => new(l.Id, l.Status, l.Version);
}
