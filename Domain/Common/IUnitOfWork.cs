namespace CampusMarket.Domain.Common;

// Commits every change made through the repositories in the current request as one transaction.
// Repositories never save. Throws ConcurrencyConflictException when another request changed the same data first.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
