namespace CampusMarket.Features.Listings.AddListingPhoto;

// Content is the uploaded file as sent; the handler reads at most ListingPhoto.MaxSizeBytes + 1 bytes of it.
public sealed record AddListingPhotoCommand(Guid ListingId, Guid CallerId, Stream Content);
