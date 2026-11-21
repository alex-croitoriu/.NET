namespace CampusMarket.Features.Listings.GetListings;

/// <summary>Order of GET /listings by creation time. Ties are broken by id in the same direction.</summary>
public enum ListingSort
{
    Oldest,
    Newest
}
