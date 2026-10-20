using CampusMarket.Domain.Common;

namespace CampusMarket.Domain.Reservations;

public sealed class Reservation
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(48);

    public Guid Id { get; }
    public Guid ListingId { get; }
    public Guid BuyerId { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset ExpiresAt { get; }
    public ReservationStatus Status { get; private set; }

    private Reservation(Guid listingId, Guid buyerId, DateTimeOffset createdAt)
    {
        Id = Guid.NewGuid();
        ListingId = listingId;
        BuyerId = buyerId;
        CreatedAt = createdAt;
        ExpiresAt = createdAt+ Lifetime;
        Status = ReservationStatus.Active;
    }
    
    internal static Reservation Create(Guid listingId, Guid buyerId, DateTimeOffset createdAt) =>
        new(
            Guard.NotEmpty(listingId, nameof(listingId)),
            Guard.NotEmpty(buyerId, nameof(buyerId)),
            createdAt);

    public bool IsActiveAt(DateTimeOffset now) => Status == ReservationStatus.Active && now < ExpiresAt;

    internal void Cancel() => Transition(ReservationStatus.Cancelled);
    internal void Confirm() => Transition(ReservationStatus.Confirmed);
    internal void Expire() => Transition(ReservationStatus.Expired);

    private void Transition(ReservationStatus next)
    {
        if (Status != ReservationStatus.Active)
            throw new DomainException($"A {Status} reservation cannot become {next}.");

        Status = next;
    }
}
