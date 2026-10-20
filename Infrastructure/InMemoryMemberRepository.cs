using System.Collections.Concurrent;
using CampusMarket.Domain.Members;

namespace CampusMarket.Infrastructure;

public sealed class InMemoryMemberRepository : IMemberRepository
{
    private readonly ConcurrentDictionary<Guid, Member> _store = new();

    public Task<bool> AddAsync(Member member, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(member);
        return Task.FromResult(_store.TryAdd(member.Id, member));
    }

    public Task<Member?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<Member?>(_store.TryGetValue(id, out var member) ? member : null);

    public Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Member>>([.. _store.Values]);

    public Task<bool> UpdateAsync(Member member, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(member);
        var updated = _store.TryGetValue(member.Id, out var existing)
                      && _store.TryUpdate(member.Id, member, existing);
        return Task.FromResult(updated);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.TryRemove(id, out _));
}