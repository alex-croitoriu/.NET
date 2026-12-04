using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.GetListingById;

public sealed record ListingPhotoResponse(Guid Id, string Url, string ContentType, int Position)
{
    public static ListingPhotoResponse From(ListingPhoto p) =>
        new(p.Id, ListingPhotoUrl.For(p.ListingId, p.Id), p.ContentType, p.Position);
}
