using CampusMarket.Domain.Members;

namespace CampusMarket.UnitTests.TestDoubles;

public sealed class FakeMemberRepository : IMemberRepository
{
    private readonly Dictionary<Guid, Member> _items = [];
    
    public bool AddSucceeds { get; set; } = true;
    public bool UpdateSucceeds { get; set; } = true;
    public bool DeleteSucceeds { get; set; } = true;

    public int WriteCount { get; private set; }

    public IReadOnlyCollection<Member> Stored => _items.Values;

    public void Seed(params Member[] members)
    {
        foreach (var member in members)
            _items[member.Id] = member;
    }

    public Task<bool> AddAsync(Member member, CancellationToken cancellationToken = default)
    {
        WriteCount++;
        return Task.FromResult(AddSucceeds && _items.TryAdd(member.Id, member));
    }

    public Task<Member?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.GetValueOrDefault(id));

    public Task<Member?> GetByEmailAsync(Email email, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Values.FirstOrDefault(m => m.Email == email));

    public Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Member>>(_items.Values.ToList());

    public Task<bool> UpdateAsync(Member member, CancellationToken cancellationToken = default)
    {
        WriteCount++;
        return Task.FromResult(UpdateSucceeds && _items.ContainsKey(member.Id));
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        WriteCount++;
        return Task.FromResult(DeleteSucceeds && _items.Remove(id));
    }
}
