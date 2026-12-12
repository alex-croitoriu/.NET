using CampusMarket.Domain.Common;

namespace CampusMarket.Domain.Members;

public static class MemberErrors
{
    public static readonly Error EmailRequired = Error.Validation("Email is required.");

    public static Error EmailAlreadyUsed(Email email) => Error.Conflict($"A member with email {email} already exists.");

    // Google sign-in never links to an existing account: the email may have been registered by someone else.
    public static Error EmailUsedByAnotherSignIn(Email email) =>
        Error.Conflict($"A member with email {email} already exists. Log in with your email and password.");

    public static readonly Error HasListings = Error.Conflict(
        "A member who still has listings cannot be deleted. Delete their listings first.");

    public static Error NotFound(Guid id) => Error.NotFound($"Member {id} was not found.");

    public static Error SellerNotFound(Guid id) => Error.Validation($"Seller {id} does not exist.");

    public static Error BuyerNotFound(Guid id) => Error.Validation($"Buyer {id} does not exist.");

    public static readonly Error NotOwnAccountToUpdate = Error.Forbidden("You can only update your own account.");

    public static readonly Error NotOwnAccountToDelete = Error.Forbidden("You can only delete your own account.");

    public static readonly Error NotOwnListings = Error.Forbidden("You can only view your own listings.");

    public static readonly Error NotOwnReservations = Error.Forbidden("You can only view your own reservations.");
}
