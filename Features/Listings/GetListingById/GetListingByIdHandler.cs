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
        if (listing is null)
            return Error.NotFound($"Listing {query.Id} was not found.");

        return GetListingByIdResponse.From(listing);
    }
}
