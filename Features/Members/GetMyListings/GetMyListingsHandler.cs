using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Members.GetMyListings;

// The seller's own listings in any status, drafts included (GET /listings is public and shows other
// people's listings, so drafts are only reachable here, by their seller).
public sealed class GetMyListingsHandler(IMemberRepository members, IListingRepository listings)
    : IQueryHandler<GetMyListingsQuery, GetMyListingsResponse>
{
    public async Task<Result<GetMyListingsResponse>> HandleAsync(
        GetMyListingsQuery query,
        CancellationToken cancellationToken)
    {
        if (query.CallerId != query.MemberId)
            return Error.Forbidden("You can only view your own listings.");

        if (!await members.ExistsAsync(query.MemberId, cancellationToken))
            return Error.NotFound($"Member {query.MemberId} was not found.");

        var sellerListings = await listings.GetBySellerIdAsync(query.MemberId, cancellationToken);

        var items = sellerListings
            .Where(l => query.Status is null || l.Status == query.Status)
            .OrderByDescending(l => l.CreatedAt)
            .ThenByDescending(l => l.Id)
            .Select(MyListingItem.From)
            .ToList();

        return new GetMyListingsResponse(items);
    }
}
