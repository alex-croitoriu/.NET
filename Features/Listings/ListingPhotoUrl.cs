namespace CampusMarket.Features.Listings;

// Public URL of a photo (GetListingPhoto). Relative, so it works behind the web client's /api proxy.
public static class ListingPhotoUrl
{
    public static string For(Guid listingId, Guid photoId) => $"/api/v1/listings/{listingId}/photos/{photoId}";
}
