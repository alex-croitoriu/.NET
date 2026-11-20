namespace CampusMarket.Domain.Listings;

// Add and Remove only stage changes; IUnitOfWork.SaveChangesAsync commits them.
public interface IListingRepository
{
    void Add(Listing listing);

    void Remove(Listing listing);

    // Tracked: for command handlers that change the listing and save it.
    Task<Listing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // Not tracked: for query handlers that only read.
    Task<Listing?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Listing>> GetByBuyerIdAsync(Guid buyerId, CancellationToken cancellationToken = default);

    Task<Listing?> GetByReservationIdAsync(Guid reservationId, CancellationToken cancellationToken = default);
}
