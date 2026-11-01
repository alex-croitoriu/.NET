namespace CampusMarket.Domain.Listings;

public interface IListingRepository
{
    Task<bool> AddAsync(Listing listing, CancellationToken cancellationToken = default);

    Task<Listing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Listing>> GetByBuyerIdAsync(Guid buyerId, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(Listing listing, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    
    Task<Listing?> GetByReservationIdAsync(Guid reservationId, CancellationToken cancellationToken = default);
}