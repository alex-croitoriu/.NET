using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Infrastructure.Persistence;

public sealed class CampusMarketDbContext(DbContextOptions<CampusMarketDbContext> options)
    : DbContext(options), IUnitOfWork
{
    // SQLITE_CONSTRAINT_UNIQUE: a UNIQUE index rejected the row (a duplicate primary key has its own code).
    private const int SqliteUniqueConstraintFailed = 2067;

    public DbSet<Listing> Listings => Set<Listing>();

    public DbSet<Member> Members => Set<Member>();

    // Every save goes through here, so EF and SQLite exceptions never reach Features/:
    // they are translated into the domain's ConcurrencyConflictException and UniqueConstraintException.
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
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueConstraintFailed })
        {
            throw new UniqueConstraintException("A row with the same unique value already exists.", ex);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusMarketDbContext).Assembly);
}
