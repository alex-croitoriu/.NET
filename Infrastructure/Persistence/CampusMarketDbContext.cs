using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Infrastructure.Persistence;

public sealed class CampusMarketDbContext(DbContextOptions<CampusMarketDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Listing> Listings => Set<Listing>();

    public DbSet<Member> Members => Set<Member>();

    // Every save goes through here, so EF's concurrency exception never reaches Features/:
    // it is translated into the domain's ConcurrencyConflictException.
    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // EF always reports at least one entry: the row whose UPDATE or DELETE affected nothing.
            var entry = ex.Entries[0];
            var id = entry.Properties.Single(p => p.Metadata.IsPrimaryKey()).CurrentValue;
            throw new ConcurrencyConflictException(
                $"{entry.Metadata.ClrType.Name} {id} was changed by another request.", ex);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusMarketDbContext).Assembly);
}
