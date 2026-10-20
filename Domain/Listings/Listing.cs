using CampusMarket.Domain.Common;
using CampusMarket.Domain.Reservations;

namespace CampusMarket.Domain.Listings;

public sealed class Listing
{
    public const int MaxTitleLength = 120;
    public const int MaxDescriptionLength = 2000;
    public const int MaxActiveReservationsPerBuyer = 3;

    private readonly List<Reservation> _reservations = [];

    public Guid Id { get; }
    public Guid SellerId { get; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public ListingCategory Category { get; private set; }
    public ItemCondition Condition { get; private set; }
    public Money AskingPrice { get; private set; }
    public ListingStatus Status { get; private set; }

    public int Version { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public IReadOnlyList<Reservation> Reservations => _reservations.AsReadOnly();

    private Listing(
        Guid id,
        Guid sellerId,
        string title,
        string description,
        ListingCategory category,
        ItemCondition condition,
        Money askingPrice,
        DateTimeOffset createdAt)
    {
        Id = id;
        SellerId = sellerId;
        Title = title;
        Description = description;
        Category = category;
        Condition = condition;
        AskingPrice = askingPrice;
        CreatedAt = createdAt;
        Status = ListingStatus.Draft;
        Version = 1;
    }

    public static Listing Create(
        Guid sellerId,
        string? title,
        string? description,
        ListingCategory category,
        ItemCondition condition,
        Money? askingPrice,
        DateTimeOffset createdAt,
        Guid? id = null) =>
        new(
            id is null ? Guid.NewGuid() : Guard.NotEmpty(id.Value, nameof(id)),
            Guard.NotEmpty(sellerId, nameof(sellerId)),
            Guard.NotBlank(title, nameof(Title), MaxTitleLength),
            Guard.OptionalText(description, nameof(Description), MaxDescriptionLength),
            Guard.DefinedEnum(category, nameof(Category)),
            Guard.DefinedEnum(condition, nameof(Condition)),
            ValidatePrice(askingPrice),
            createdAt);

    public void Update(
        string? title,
        string? description,
        ListingCategory category,
        ItemCondition condition,
        Money? askingPrice)
    {
        if (Status is ListingStatus.Reserved or ListingStatus.Sold)
            throw new DomainException($"A {Status} listing cannot be edited.");

        var newTitle = Guard.NotBlank(title, nameof(Title), MaxTitleLength);
        var newDescription = Guard.OptionalText(description, nameof(Description), MaxDescriptionLength);
        var newCategory = Guard.DefinedEnum(category, nameof(Category));
        var newCondition = Guard.DefinedEnum(condition, nameof(Condition));
        var newPrice = ValidatePrice(askingPrice);

        Title = newTitle;
        Description = newDescription;
        Category = newCategory;
        Condition = newCondition;
        AskingPrice = newPrice;
        Touch();
    }

    public void Publish()
    {
        if (Status != ListingStatus.Draft)
            throw new DomainException($"Only a draft listing can be published (current status: {Status}).");

        Status = ListingStatus.Active;
        Touch();
    }

    public Reservation Reserve(Guid buyerId, int buyerActiveReservations, DateTimeOffset now)
    {
        ReleaseExpiredReservation(now);

        Guard.NotEmpty(buyerId, nameof(buyerId));
        if (buyerId == SellerId)
            throw new DomainException("Sellers cannot reserve their own listing.");

        if (Status != ListingStatus.Active)
            throw new DomainException(Status switch
            {
                ListingStatus.Sold => "A sold listing cannot be reserved.",
                ListingStatus.Reserved => "This listing is already reserved.",
                _ => "Only published listings can be reserved."
            });

        if (buyerActiveReservations >= MaxActiveReservationsPerBuyer)
            throw new DomainException($"A buyer can hold at most {MaxActiveReservationsPerBuyer} active reservations.");

        var reservation = Reservation.Create(Id, buyerId, now);
        _reservations.Add(reservation);
        Status = ListingStatus.Reserved;
        Touch();
        return reservation;
    }

    public void CancelReservation(Guid reservationId, DateTimeOffset now)
    {
        ReleaseExpiredReservation(now);

        var reservation = _reservations.FirstOrDefault(r => r.Id == reservationId)
            ?? throw new DomainException("Reservation not found on this listing.");

        reservation.Cancel();
        Status = ListingStatus.Active;
        Touch();
    }

    public void ConfirmSale(Guid sellerId, DateTimeOffset now)
    {
        ReleaseExpiredReservation(now);

        if (sellerId != SellerId)
            throw new DomainException("Only the seller can confirm the sale.");

        if (Status != ListingStatus.Reserved)
            throw new DomainException($"Only a reserved listing can be sold (current status: {Status}).");

        _reservations.First(r => r.Status == ReservationStatus.Active).Confirm();
        Status = ListingStatus.Sold;
        Touch();
    }

    public void EnsureCanBeDeleted()
    {
        if (Status is ListingStatus.Reserved or ListingStatus.Sold)
            throw new DomainException($"A {Status} listing cannot be deleted.");
    }

    private void ReleaseExpiredReservation(DateTimeOffset now)
    {
        if (Status != ListingStatus.Reserved)
            return;

        var active = _reservations.FirstOrDefault(r => r.Status == ReservationStatus.Active);
        if (active is not null && !active.IsActiveAt(now))
        {
            active.Expire();
            Status = ListingStatus.Active;
            Touch();
        }
    }

    private static Money ValidatePrice(Money? price)
    {
        if (price is null)
            throw new DomainException("Price is required.");
        if (price.Amount <= 0)
            throw new DomainException("Price must be greater than zero.");

        return price;
    }

    private void Touch() => Version++;
}
