using CampusMarket.Features.Listings;

namespace CampusMarket.UnitTests.TestDoubles;

public sealed class FakeListingPhotoStorage : IListingPhotoStorage
{
    private readonly Dictionary<Guid, byte[]> _files = [];

    public IReadOnlyDictionary<Guid, byte[]> Stored => _files;

    public void Seed(Guid photoId, byte[] content) => _files[photoId] = content;

    public Task SaveAsync(Guid photoId, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        _files[photoId] = content.ToArray();
        return Task.CompletedTask;
    }

    public Task<Stream?> OpenReadAsync(Guid photoId, CancellationToken cancellationToken) =>
        Task.FromResult<Stream?>(_files.TryGetValue(photoId, out var content) ? new MemoryStream(content) : null);

    public Task DeleteAsync(Guid photoId, CancellationToken cancellationToken)
    {
        _files.Remove(photoId);
        return Task.CompletedTask;
    }
}
