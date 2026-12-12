using CampusMarket.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Infrastructure.Persistence.Repositories;

public sealed class EfMemberRepository(CampusMarketDbContext db) : IMemberRepository
{
    public void Add(Member member) => db.Members.Add(member);

    public void Remove(Member member) => db.Members.Remove(member);

    public Task<Member?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Members.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<Member?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Members.AnyAsync(m => m.Id == id, cancellationToken);

    public Task<Member?> GetByEmailAsync(Email email, CancellationToken cancellationToken = default) =>
        db.Members.FirstOrDefaultAsync(m => m.Email == email, cancellationToken);

    public Task<Member?> GetByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken = default) =>
        db.Members.FirstOrDefaultAsync(m => m.GoogleSubject == googleSubject, cancellationToken);

    public async Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Members.AsNoTracking().ToListAsync(cancellationToken);
}
