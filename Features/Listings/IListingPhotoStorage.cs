namespace CampusMarket.Features.Listings;

// Where the bytes of listing photos live (the database only keeps their metadata, as ListingPhoto).
// Photos are addressed by ListingPhoto.Id, which is never reused.
public interface IListingPhotoStorage
{
    Task SaveAsync(Guid photoId, ReadOnlyMemory<byte> content, CancellationToken cancellationToken);

    // Null when nothing is stored under this id.
    Task<Stream?> OpenReadAsync(Guid photoId, CancellationToken cancellationToken);

    // Does nothing when nothing is stored under this id.
    Task DeleteAsync(Guid photoId, CancellationToken cancellationToken);
}
