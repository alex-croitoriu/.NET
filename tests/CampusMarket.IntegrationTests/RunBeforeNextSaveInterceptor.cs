using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CampusMarket.IntegrationTests;

// Runs the factory's BeforeNextSave hook once, just before the next SaveChanges of any DbContext, then clears it.
// Concurrency tests use it to commit a competing change after the request has loaded its data but before it
// saves: the race then happens on every run, not by chance.
internal sealed class RunBeforeNextSaveInterceptor(CampusMarketApiFactory factory) : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        // Cleared before it runs, so the hook's own SaveChanges doesn't run it again.
        var hook = Interlocked.Exchange(ref factory.BeforeNextSave, null);
        if (hook is not null)
            await hook();

        return result;
    }
}
