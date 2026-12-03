namespace CampusMarket.Features.Listings.GetListingPhoto;

// The caller owns Content and must dispose it (the endpoint's stream result does).
public sealed record ListingPhotoContent(Stream Content, string ContentType);
