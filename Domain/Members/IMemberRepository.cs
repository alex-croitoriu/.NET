namespace CampusMarket.Domain.Members;

// Add and Remove only stage changes; IUnitOfWork.SaveChangesAsync commits them.
public interface IMemberRepository
{
    void Add(Member member);

    void Remove(Member member);

    // Tracked: for command handlers that change the member and save it.
    Task<Member?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // Not tracked: for query handlers that only read.
    Task<Member?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Member?> GetByEmailAsync(Email email, CancellationToken cancellationToken = default);

    Task<Member?> GetByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken cancellationToken = default);
}
