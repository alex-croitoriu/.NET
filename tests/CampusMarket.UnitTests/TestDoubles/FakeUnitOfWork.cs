using CampusMarket.Domain.Common;

namespace CampusMarket.UnitTests.TestDoubles;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    // When set, SaveChangesAsync throws it instead of saving, like a concurrent update would.
    public ConcurrencyConflictException? Conflict { get; set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (Conflict is not null)
            throw Conflict;

        SaveCount++;
        return Task.FromResult(0);
    }
}
