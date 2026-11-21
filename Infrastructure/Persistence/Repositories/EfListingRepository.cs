using CampusMarket.Domain.Listings;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Infrastructure.Persistence.Repositories;

public sealed class EfListingRepository(CampusMarketDbContext db) : IListingRepository
{
    public void Add(Listing listing) => db.Listings.Add(listing);

    public void Remove(Listing listing) => db.Listings.Remove(listing);

    public Task<Listing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Listings.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public Task<Listing?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Listings.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Listing>> GetBySellerIdAsync(Guid sellerId, CancellationToken cancellationToken = default) =>
        await db.Listings
            .AsNoTracking()
            .Where(l => l.SellerId == sellerId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Listing>> GetByBuyerIdAsync(Guid buyerId, CancellationToken cancellationToken = default) =>
        await db.Listings
            .AsNoTracking()
            .Where(l => l.Reservations.Any(r => r.BuyerId == buyerId))
            .ToListAsync(cancellationToken);

    public Task<Listing?> GetByReservationIdAsync(Guid reservationId, CancellationToken cancellationToken = default) =>
        db.Listings.FirstOrDefaultAsync(
            l => l.Reservations.Any(r => r.Id == reservationId), cancellationToken);
}
