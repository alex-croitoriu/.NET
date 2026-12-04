using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.GetListingById;

public sealed class GetListingByIdHandler(IListingRepository listings)
    : IQueryHandler<GetListingByIdQuery, GetListingByIdResponse>
{
    public async Task<Result<GetListingByIdResponse>> HandleAsync(
        GetListingByIdQuery query,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdReadOnlyAsync(query.Id, cancellationToken);

        // Someone else's draft answers exactly like a missing listing, so its existence does not leak.
        if (listing is null || !listing.IsVisibleTo(query.ViewerId))
            return ListingErrors.NotFound(query.Id);

        return GetListingByIdResponse.From(listing);
    }
}
