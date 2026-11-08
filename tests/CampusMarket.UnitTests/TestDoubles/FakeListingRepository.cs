using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;

namespace CampusMarket.UnitTests.TestDoubles;

public sealed class FakeListingRepository : IListingRepository
{
    private readonly Dictionary<Guid, Listing> _items = [];
    
    public bool AddSucceeds { get; set; } = true;
    public bool UpdateSucceeds { get; set; } = true;
    public bool DeleteSucceeds { get; set; } = true;
    
    public bool UpdateThrowsConcurrencyConflict { get; set; }

    public int WriteCount { get; private set; }

    public IReadOnlyCollection<Listing> Stored => _items.Values;

    public void Seed(params Listing[] listings)
    {
        foreach (var listing in listings)
            _items[listing.Id] = listing;
    }

    public Task<bool> AddAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        WriteCount++;
        return Task.FromResult(AddSucceeds && _items.TryAdd(listing.Id, listing));
    }

    public Task<Listing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.GetValueOrDefault(id));

    public Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Listing>>(_items.Values.ToList());

    public Task<IReadOnlyList<Listing>> GetByBuyerIdAsync(Guid buyerId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Listing>>(
            _items.Values.Where(l => l.Reservations.Any(r => r.BuyerId == buyerId)).ToList());

    public Task<bool> UpdateAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        WriteCount++;
        if (UpdateThrowsConcurrencyConflict)
            throw new ConcurrencyConflictException(
                $"Listing {listing.Id} was changed by another request. Reload it and try again.");

        return Task.FromResult(UpdateSucceeds && _items.ContainsKey(listing.Id));
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        WriteCount++;
        return Task.FromResult(DeleteSucceeds && _items.Remove(id));
    }

    public Task<Listing?> GetByReservationIdAsync(Guid reservationId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Values.FirstOrDefault(l => l.Reservations.Any(r => r.Id == reservationId)));
}
