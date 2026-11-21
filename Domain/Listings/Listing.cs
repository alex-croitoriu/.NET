using CampusMarket.Domain.Common;
using CampusMarket.Domain.Reservations;

namespace CampusMarket.Domain.Listings;

public sealed class Listing
{
    public const int MaxTitleLength = 120;
    public const int MaxDescriptionLength = 2000;
    public const int MaxActiveReservationsPerBuyer = 3;

    private readonly List<Reservation> _reservations = [];

    public Guid Id { get; private init; }
    public Guid SellerId { get; private init; }
    public string Title { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public ListingCategory Category { get; private set; }
    public ItemCondition Condition { get; private set; }
    public Money AskingPrice { get; private set; } = null!;
    public ListingStatus Status { get; private set; }

    // Optional data used by the price suggestion module (original retail price and purchase date).
    public Money? OriginalPrice { get; private set; }
    public DateOnly? PurchasedOn { get; private set; }

    // Set only by ConfirmSale: the price and the moment of the sale.
    public Money? SoldPrice { get; private set; }
    public DateTimeOffset? SoldAt { get; private set; }

    public int Version { get; private set; }

    public DateTimeOffset CreatedAt { get; private init; }

    public IReadOnlyList<Reservation> Reservations => _reservations.AsReadOnly();

    // Used by EF Core when loading a listing. Code creates listings only through Create.
    private Listing() { }

    public static Result<Listing> Create(
        Guid sellerId,
        string? title,
        string? description,
        ListingCategory category,
        ItemCondition condition,
        Money? askingPrice,
        DateTimeOffset createdAt,
        Guid? id = null,
        Money? originalPrice = null,
        DateOnly? purchasedOn = null)
    {
        var validId = Guard.NotEmpty(id ?? Guid.NewGuid(), nameof(id));
        if (validId.IsFailure)
            return validId.Error;

        var validSellerId = Guard.NotEmpty(sellerId, nameof(sellerId));
        if (validSellerId.IsFailure)
            return validSellerId.Error;

        var listing = new Listing
        {
            Id = validId.Value,
            SellerId = validSellerId.Value,
            CreatedAt = createdAt,
            Status = ListingStatus.Draft,
            Version = 1
        };

        var setDetails = listing.SetDetails(
            title, description, category, condition, askingPrice, originalPrice, purchasedOn, createdAt);
        if (setDetails.IsFailure)
            return setDetails.Error;

        return listing;
    }

    public Result Update(
        string? title,
        string? description,
        ListingCategory category,
        ItemCondition condition,
        Money? askingPrice,
        Money? originalPrice,
        DateOnly? purchasedOn,
        DateTimeOffset now)
    {
        if (Status is ListingStatus.Reserved or ListingStatus.Sold)
            return ListingErrors.CannotEdit(Status);

        var setDetails = SetDetails(title, description, category, condition, askingPrice, originalPrice, purchasedOn, now);
        if (setDetails.IsFailure)
            return setDetails.Error;

        Touch();
        return Result.Success();
    }

    public Result Publish()
    {
        if (Status != ListingStatus.Draft)
            return ListingErrors.NotDraft(Status);

        Status = ListingStatus.Active;
        Touch();
        return Result.Success();
    }

    public Result<Reservation> Reserve(Guid buyerId, int buyerActiveReservations, DateTimeOffset now)
    {
        ReleaseExpiredReservation(now);

        var validBuyerId = Guard.NotEmpty(buyerId, nameof(buyerId));
        if (validBuyerId.IsFailure)
            return validBuyerId.Error;

        if (validBuyerId.Value == SellerId)
            return ListingErrors.SellerReservesOwn;

        if (Status != ListingStatus.Active)
            return ListingErrors.NotReservable(Status);

        if (buyerActiveReservations >= MaxActiveReservationsPerBuyer)
            return ListingErrors.TooManyReservations;

        var reservation = Reservation.Create(Id, validBuyerId.Value, now);
        _reservations.Add(reservation);
        Status = ListingStatus.Reserved;
        Touch();
        return reservation;
    }

    public Result CancelReservation(Guid reservationId, DateTimeOffset now)
    {
        ReleaseExpiredReservation(now);

        var reservation = _reservations.FirstOrDefault(r => r.Id == reservationId);
        if (reservation is null)
            return ListingErrors.ReservationNotFound;

        var cancel = reservation.Cancel();
        if (cancel.IsFailure)
            return cancel.Error;

        Status = ListingStatus.Active;
        Touch();
        return Result.Success();
    }

    public Result ConfirmSale(Guid sellerId, DateTimeOffset now)
    {
        ReleaseExpiredReservation(now);

        if (sellerId != SellerId)
            return ListingErrors.NotSeller;

        if (Status != ListingStatus.Reserved)
            return ListingErrors.NotSellable(Status);

        // Cannot fail: a Reserved listing always holds exactly one Active reservation.
        _ = _reservations.First(r => r.Status == ReservationStatus.Active).Confirm();
        Status = ListingStatus.Sold;
        SoldPrice = AskingPrice;
        SoldAt = now;
        Touch();
        return Result.Success();
    }

    // Complete months between the purchase and the given moment; null when the purchase date is unknown.
    public int? AgeInMonthsAt(DateTimeOffset at)
    {
        if (PurchasedOn is null)
            return null;

        var purchased = PurchasedOn.Value;
        var on = DateOnly.FromDateTime(at.UtcDateTime);
        var months = (on.Year - purchased.Year) * 12 + on.Month - purchased.Month;
        if (on.Day < purchased.Day)
            months--;

        return Math.Max(0, months);
    }

    public Result CheckCanBeDeleted() =>
        Status is ListingStatus.Reserved or ListingStatus.Sold
            ? ListingErrors.CannotDelete(Status)
            : Result.Success();

    private void ReleaseExpiredReservation(DateTimeOffset now)
    {
        if (Status != ListingStatus.Reserved)
            return;

        var active = _reservations.FirstOrDefault(r => r.Status == ReservationStatus.Active);
        if (active is not null && !active.IsActiveAt(now))
        {
            // Cannot fail: the reservation was just found in the Active state.
            _ = active.Expire();
            Status = ListingStatus.Active;
            Touch();
        }
    }

    // Shared by Create and Update. Validates every field before assigning any of them,
    // so a failed Update leaves the listing exactly as it was.
    private Result SetDetails(
        string? title,
        string? description,
        ListingCategory category,
        ItemCondition condition,
        Money? price,
        Money? originalPrice,
        DateOnly? purchasedOn,
        DateTimeOffset now)
    {
        var validTitle = Guard.NotBlank(title, nameof(Title), MaxTitleLength);
        if (validTitle.IsFailure)
            return validTitle.Error;

        var validDescription = Guard.OptionalText(description, nameof(Description), MaxDescriptionLength);
        if (validDescription.IsFailure)
            return validDescription.Error;

        var validCategory = Guard.DefinedEnum(category, nameof(Category));
        if (validCategory.IsFailure)
            return validCategory.Error;

        var validCondition = Guard.DefinedEnum(condition, nameof(Condition));
        if (validCondition.IsFailure)
            return validCondition.Error;

        if (price is null)
            return ListingErrors.PriceRequired;
        if (price.Amount <= 0)
            return ListingErrors.PriceNotPositive;

        if (originalPrice is not null)
        {
            if (originalPrice.Amount <= 0)
                return ListingErrors.OriginalPriceNotPositive;
            if (originalPrice.Currency != price.Currency)
                return ListingErrors.CurrencyMismatch;
        }

        if (purchasedOn is not null && purchasedOn.Value > DateOnly.FromDateTime(now.UtcDateTime))
            return ListingErrors.PurchaseDateInFuture;

        Title = validTitle.Value;
        Description = validDescription.Value;
        Category = validCategory.Value;
        Condition = validCondition.Value;
        AskingPrice = price;
        OriginalPrice = originalPrice;
        PurchasedOn = purchasedOn;
        return Result.Success();
    }

    private void Touch() => Version++;
}
