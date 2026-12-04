using CampusMarket.Features.Listings;

namespace CampusMarket.Infrastructure.Storage;

// One file per photo, named by its Guid (no user input ever reaches the path).
public sealed class FileSystemListingPhotoStorage(string rootPath) : IListingPhotoStorage
{
    public async Task SaveAsync(Guid photoId, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(rootPath);
        var path = PathFor(photoId);
        var temporary = path + ".tmp";

        // Write then rename, so a reader never sees a half-written file.
        await using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true))
            await file.WriteAsync(content, cancellationToken);

        File.Move(temporary, path, overwrite: true);
    }

    public Task<Stream?> OpenReadAsync(Guid photoId, CancellationToken cancellationToken)
    {
        var path = PathFor(photoId);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(Guid photoId, CancellationToken cancellationToken)
    {
        File.Delete(PathFor(photoId)); // no-op when the file does not exist
        return Task.CompletedTask;
    }

    private string PathFor(Guid photoId) => Path.Combine(rootPath, photoId.ToString("N"));
}
