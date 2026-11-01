namespace CampusMarket.Features.Listings.ConfirmSale;

public sealed record ConfirmSaleCommand(Guid ListingId, Guid SellerId);
