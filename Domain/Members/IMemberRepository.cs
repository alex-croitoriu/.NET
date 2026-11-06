namespace CampusMarket.Domain.Members;

public interface IMemberRepository
{
    Task<bool> AddAsync(Member member, CancellationToken cancellationToken = default);

    Task<Member?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Member?> GetByEmailAsync(Email email, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(Member member, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}