namespace CampusMarket.Domain.Members;

// Add and Remove only stage changes; IUnitOfWork.SaveChangesAsync commits them.
public interface IMemberRepository
{
    void Add(Member member);

    void Remove(Member member);

    Task<Member?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Member?> GetByEmailAsync(Email email, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken cancellationToken = default);
}
