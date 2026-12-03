namespace CampusMarket.Features.Listings.GetListingById;

public sealed record GetListingByIdQuery(Guid Id, Guid? ViewerId = null);
