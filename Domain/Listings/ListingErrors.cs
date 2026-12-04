using CampusMarket.Domain.Common;

namespace CampusMarket.Domain.Listings;

public static class ListingErrors
{
    public static readonly Error PriceRequired = Error.Validation("Price is required.");

    public static readonly Error PriceNotPositive = Error.Validation("Price must be greater than zero.");

    public static readonly Error OriginalPriceNotPositive =
        Error.Validation("Original price must be greater than zero.");

    public static readonly Error CurrencyMismatch =
        Error.Validation("Original price must use the same currency as the asking price.");

    public static readonly Error PurchaseDateInFuture =
        Error.Validation("Purchase date cannot be in the future.");

    public static readonly Error SellerReservesOwn = Error.Conflict("Sellers cannot reserve their own listing.");

    public static readonly Error TooManyReservations = Error.Conflict(
        $"A buyer can hold at most {Listing.MaxActiveReservationsPerBuyer} active reservations.");

    public static readonly Error ReservationNotFound = Error.NotFound("Reservation not found on this listing.");

    public static readonly Error NotSeller = Error.Forbidden("Only the seller can confirm the sale.");

    public static readonly Error NotSellerToUpdate = Error.Forbidden("Only the seller can update this listing.");

    public static readonly Error NotSellerToPublish = Error.Forbidden("Only the seller can publish this listing.");

    public static readonly Error NotSellerToDelete = Error.Forbidden("Only the seller can delete this listing.");

    public static readonly Error NotSellerToChangePhotos =
        Error.Forbidden("Only the seller can change this listing's photos.");

    public static readonly Error PhotoEmpty = Error.Validation("A photo file is required.");

    public static readonly Error PhotoTooLarge =
        Error.Validation($"A photo can be at most {ListingPhoto.MaxSizeBytes / (1024 * 1024)} MB.");

    public static readonly Error UnsupportedPhotoType =
        Error.Validation("A photo must be a JPEG, PNG or WebP image.");

    public static readonly Error TooManyPhotos =
        Error.Conflict($"A listing can have at most {Listing.MaxPhotos} photos.");

    public static Error PhotoNotFound(Guid photoId) => Error.NotFound($"Photo {photoId} was not found on this listing.");

    public static Error CannotChangePhotos(ListingStatus status) =>
        Error.Conflict($"The photos of a {status} listing cannot be changed.");

    public static readonly Error DraftsNotListed = Error.Validation(
        "Drafts are not listed publicly. A seller sees their own drafts at GET /api/v1/members/{id}/listings.");

    public static Error NotFound(Guid id) => Error.NotFound($"Listing {id} was not found.");

    // Validation (400), not Conflict: editing a Reserved/Sold listing is reported as bad input by the API contract.
    public static Error CannotEdit(ListingStatus status) => Error.Validation($"A {status} listing cannot be edited.");

    public static Error NotDraft(ListingStatus status) =>
        Error.Conflict($"Only a draft listing can be published (current status: {status}).");

    public static Error NotReservable(ListingStatus status) => Error.Conflict(status switch
    {
        ListingStatus.Sold => "A sold listing cannot be reserved.",
        ListingStatus.Reserved => "This listing is already reserved.",
        _ => "Only published listings can be reserved."
    });

    public static Error NotSellable(ListingStatus status) =>
        Error.Conflict($"Only a reserved listing can be sold (current status: {status}).");

    public static Error CannotDelete(ListingStatus status) => Error.Conflict($"A {status} listing cannot be deleted.");
}
