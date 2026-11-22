using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Members.GetMyListings;

public sealed record GetMyListingsQuery(Guid MemberId, Guid CallerId, ListingStatus? Status = null);
