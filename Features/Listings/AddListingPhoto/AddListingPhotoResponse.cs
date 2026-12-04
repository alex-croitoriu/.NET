using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.AddListingPhoto;

public sealed record AddListingPhotoResponse(Guid Id, string Url, string ContentType, long SizeBytes, int Position)
{
    public static AddListingPhotoResponse From(ListingPhoto p) =>
        new(p.Id, ListingPhotoUrl.For(p.ListingId, p.Id), p.ContentType, p.SizeBytes, p.Position);
}
