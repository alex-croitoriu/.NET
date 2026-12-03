using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.GetListingPhoto;

public sealed class GetListingPhotoHandler(IListingRepository listings, IListingPhotoStorage storage)
    : IQueryHandler<GetListingPhotoQuery, ListingPhotoContent>
{
    public async Task<Result<ListingPhotoContent>> HandleAsync(
        GetListingPhotoQuery query,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdReadOnlyAsync(query.ListingId, cancellationToken);
        if (listing is null)
            return ListingErrors.NotFound(query.ListingId);

        var photo = listing.Photos.FirstOrDefault(p => p.Id == query.PhotoId);
        if (photo is null)
            return ListingErrors.PhotoNotFound(query.PhotoId);

        var content = await storage.OpenReadAsync(photo.Id, cancellationToken);
        if (content is null)
            return ListingErrors.PhotoNotFound(query.PhotoId);

        return new ListingPhotoContent(content, photo.ContentType);
    }
}
