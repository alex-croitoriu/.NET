using CampusMarket.Domain.Common;

namespace CampusMarket.Domain.Reservations;

public sealed class Reservation
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(48);

    public Guid Id { get; private init; }
    public Guid ListingId { get; private init; }
    public Guid BuyerId { get; private init; }
    public DateTimeOffset CreatedAt { get; private init; }
    public DateTimeOffset ExpiresAt { get; private init; }
    public ReservationStatus Status { get; private set; }

    private Reservation() { }

    internal static Reservation Create(Guid listingId, Guid buyerId, DateTimeOffset createdAt) =>
        new()
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            BuyerId = buyerId,
            CreatedAt = createdAt,
            ExpiresAt = createdAt + Lifetime,
            Status = ReservationStatus.Active
        };

    public bool IsActiveAt(DateTimeOffset now) => Status == ReservationStatus.Active && now < ExpiresAt;

    internal Result Cancel() => Transition(ReservationStatus.Cancelled);
    internal Result Confirm() => Transition(ReservationStatus.Confirmed);
    internal Result Expire() => Transition(ReservationStatus.Expired);

    private Result Transition(ReservationStatus next)
    {
        if (Status != ReservationStatus.Active)
            return ReservationErrors.InvalidTransition(Status, next);

        Status = next;
        return Result.Success();
    }
}
