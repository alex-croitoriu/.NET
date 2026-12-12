using CampusMarket.Domain.Members;

namespace CampusMarket.UnitTests.TestDoubles;

public sealed class FakeMemberRepository : IMemberRepository
{
    private readonly Dictionary<Guid, Member> _items = [];

    public int WriteCount { get; private set; }

    public IReadOnlyCollection<Member> Stored => _items.Values;

    public void Seed(params Member[] members)
    {
        foreach (var member in members)
            _items[member.Id] = member;
    }

    public void Add(Member member)
    {
        WriteCount++;
        _items[member.Id] = member;
    }

    public void Remove(Member member)
    {
        WriteCount++;
        _items.Remove(member.Id);
    }

    public Task<Member?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.GetValueOrDefault(id));

    public Task<Member?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.GetValueOrDefault(id));

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.ContainsKey(id));

    public Task<Member?> GetByEmailAsync(Email email, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Values.FirstOrDefault(m => m.Email == email));

    public Task<Member?> GetByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Values.FirstOrDefault(m => m.GoogleSubject == googleSubject));

    public Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Member>>(_items.Values.ToList());
}
