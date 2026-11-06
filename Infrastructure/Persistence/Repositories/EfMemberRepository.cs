using CampusMarket.Domain.Members;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Infrastructure.Persistence.Repositories;

public sealed class EfMemberRepository(CampusMarketDbContext db) : IMemberRepository
{
    private const int SqliteConstraintError = 19;

    public async Task<bool> AddAsync(Member member, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(member);

        if (await db.Members.AnyAsync(m => m.Id == member.Id, cancellationToken))
            return false;

        db.Members.Add(member);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: SqliteConstraintError })
        {
            return false;
        }
    }

    public Task<Member?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Members.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<Member?> GetByEmailAsync(Email email, CancellationToken cancellationToken = default) =>
        db.Members.FirstOrDefaultAsync(m => m.Email == email, cancellationToken);

    public async Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Members.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<bool> UpdateAsync(Member member, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(member);

        if (db.Entry(member).State == EntityState.Detached)
            throw new InvalidOperationException("Member must be loaded through the repository before updating.");

        if (!await db.Members.AnyAsync(m => m.Id == member.Id, cancellationToken))
            return false;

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

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (member is null)
            return false;

        db.Members.Remove(member);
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
