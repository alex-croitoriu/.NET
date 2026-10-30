namespace CampusMarket.Features.Listings.ReserveListing;

public sealed record ReserveListingCommand(Guid ListingId, Guid BuyerId);
