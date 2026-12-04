using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.GetListings;

public sealed record GetListingsQuery(
    ListingCategory? Category,
    decimal? MinPrice,
    decimal? MaxPrice,
    int Page,
    int PageSize,
    ListingStatus? Status = null,
    ListingSort Sort = ListingSort.Oldest,
    string? Search = null);
