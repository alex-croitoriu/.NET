namespace CampusMarket.Features.Members.GetMyListings;

public sealed record GetMyListingsResponse(IReadOnlyList<MyListingItem> Items);
