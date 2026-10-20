namespace CampusMarket.Features.Listings.GetListings;

public sealed record GetListingsResponse(IReadOnlyList<ListingSummary> Items, int Page, int PageSize, int TotalCount);