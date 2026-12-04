namespace CampusMarket.Features.Listings.RemoveListingPhoto;

public sealed record RemoveListingPhotoCommand(Guid ListingId, Guid PhotoId, Guid CallerId);
