namespace CampusMarket.Features.Listings.DeleteListing;

public sealed record DeleteListingCommand(Guid Id, Guid CallerId);
