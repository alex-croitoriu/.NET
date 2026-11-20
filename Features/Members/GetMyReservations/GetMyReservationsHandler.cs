using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Members.GetMyReservations;

public sealed class GetMyReservationsHandler(
    IMemberRepository members,
    IListingRepository listings,
    TimeProvider clock) : IQueryHandler<GetMyReservationsQuery, GetMyReservationsResponse>
{
    public async Task<Result<GetMyReservationsResponse>> HandleAsync(
        GetMyReservationsQuery query,
        CancellationToken cancellationToken)
    {
        if (query.CallerId != query.MemberId)
            return Error.Forbidden("You can only view your own reservations.");

        if (await members.GetByIdAsync(query.MemberId, cancellationToken) is null)
            return Error.NotFound($"Member {query.MemberId} was not found.");

        var now = clock.GetUtcNow();
        var buyerListings = await listings.GetByBuyerIdAsync(query.MemberId, cancellationToken);

        var items = buyerListings
            .SelectMany(l => l.Reservations
                .Where(r => r.BuyerId == query.MemberId)
                .Select(r => new MyReservationItem(
                    r.Id,
                    l.Id,
                    l.Title,
                    r.Status == ReservationStatus.Active && !r.IsActiveAt(now)
                        ? ReservationStatus.Expired
                        : r.Status,
                    r.ExpiresAt)))
            .OrderByDescending(i => i.ExpiresAt)
            .ToList();

        return new GetMyReservationsResponse(items);
    }
}