using CampusMarket.Domain.Listings;

namespace CampusMarket.UnitTests.TestDoubles;

public sealed class FakeListingRepository : IListingRepository
{
    private readonly Dictionary<Guid, Listing> _items = [];

    public int WriteCount { get; private set; }

    public IReadOnlyCollection<Listing> Stored => _items.Values;

    public void Seed(params Listing[] listings)
    {
        foreach (var listing in listings)
            _items[listing.Id] = listing;
    }

    public void Add(Listing listing)
    {
        WriteCount++;
        _items[listing.Id] = listing;
    }

    public void Remove(Listing listing)
    {
        WriteCount++;
        _items.Remove(listing.Id);
    }

    public Task<Listing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.GetValueOrDefault(id));

    public Task<Listing?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.GetValueOrDefault(id));

    public Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Listing>>(_items.Values.ToList());

    public Task<IReadOnlyList<Listing>> GetBySellerIdAsync(Guid sellerId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Listing>>(_items.Values.Where(l => l.SellerId == sellerId).ToList());

    public Task<IReadOnlyList<Listing>> GetByBuyerIdAsync(Guid buyerId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Listing>>(
            _items.Values.Where(l => l.Reservations.Any(r => r.BuyerId == buyerId)).ToList());

    public Task<Listing?> GetByReservationIdAsync(Guid reservationId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Values.FirstOrDefault(l => l.Reservations.Any(r => r.Id == reservationId)));
}
