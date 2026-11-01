using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Infrastructure.Persistence.Repositories;

public sealed class EfListingRepository(CampusMarketDbContext db) : IListingRepository
{
    public async Task<bool> AddAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(listing);

        if (await db.Listings.AnyAsync(l => l.Id == listing.Id, cancellationToken))
            return false;

        db.Listings.Add(listing);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<Listing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Listings.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Listings.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Listing>> GetByBuyerIdAsync(Guid buyerId, CancellationToken cancellationToken = default) =>
        await db.Listings
            .AsNoTracking()
            .Where(l => l.Reservations.Any(r => r.BuyerId == buyerId))
            .ToListAsync(cancellationToken);
    
    public Task<Listing?> GetByReservationIdAsync(Guid reservationId, CancellationToken cancellationToken = default) =>
        db.Listings.FirstOrDefaultAsync(
            l => l.Reservations.Any(r => r.Id == reservationId), cancellationToken);

    public async Task<bool> UpdateAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(listing);

        if (db.Entry(listing).State == EntityState.Detached)
            throw new InvalidOperationException("Listing must be loaded through the repository before updating.");

        if (!await db.Listings.AnyAsync(l => l.Id == listing.Id, cancellationToken))
            return false;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException(
                $"Listing {listing.Id} was changed by another request. Reload it and try again.");
        }
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var listing = await db.Listings.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (listing is null)
            return false;

        db.Listings.Remove(listing);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Known limitation: the endpoint maps false to 404 rather than 409.
            return false;
        }
    }
}
