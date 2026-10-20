using System.Collections.Concurrent;
using CampusMarket.Domain.Listings;

namespace CampusMarket.Infrastructure;

public sealed class InMemoryListingRepository : IListingRepository
{
    private readonly ConcurrentDictionary<Guid, Listing> _store = new();

    public Task<bool> AddAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(listing);
        return Task.FromResult(_store.TryAdd(listing.Id, listing));
    }

    public Task<Listing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<Listing?>(_store.TryGetValue(id, out var listing) ? listing : null);

    public Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Listing>>([.. _store.Values]);

    public Task<bool> UpdateAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(listing);
        var updated = _store.TryGetValue(listing.Id, out var existing)
                      && _store.TryUpdate(listing.Id, listing, existing);
        return Task.FromResult(updated);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.TryRemove(id, out _));
}