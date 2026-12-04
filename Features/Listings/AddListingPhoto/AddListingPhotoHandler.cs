using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.AddListingPhoto;

public sealed class AddListingPhotoHandler(
    IListingRepository listings,
    IListingPhotoStorage storage,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<AddListingPhotoCommand, AddListingPhotoResponse>
{
    private const int ChunkSize = 81920;

    public async Task<Result<AddListingPhotoResponse>> HandleAsync(
        AddListingPhotoCommand command,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (listing is null)
            return ListingErrors.NotFound(command.ListingId);

        var content = await ReadAtMostAsync(command.Content, ListingPhoto.MaxSizeBytes + 1, cancellationToken);

        var photo = listing.AddPhoto(
            command.CallerId, ImageFormat.DetectContentType(content), content.Length, clock.GetUtcNow());
        if (photo.IsFailure)
            return photo.Error;

        // Store the bytes first: if the commit then fails, the file is removed again, and a listing
        // never references a photo that has no file.
        await storage.SaveAsync(photo.Value.Id, content, cancellationToken);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException ex)
        {
            await storage.DeleteAsync(photo.Value.Id, CancellationToken.None);
            return Error.Conflict(ex.Message);
        }

        return AddListingPhotoResponse.From(photo.Value);
    }

    private static async Task<byte[]> ReadAtMostAsync(Stream stream, int limit, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[ChunkSize];
        int read;
        while (buffer.Length < limit && (read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            buffer.Write(chunk, 0, read);

        return buffer.ToArray();
    }
}
