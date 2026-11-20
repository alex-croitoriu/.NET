using CampusMarket.Domain.Common;

namespace CampusMarket.Domain.Members;

public static class MemberErrors
{
    public static readonly Error EmailRequired = Error.Validation("Email is required.");

    public static Error EmailAlreadyUsed(Email email) => Error.Conflict($"A member with email {email} already exists.");

    public static readonly Error HasListings = Error.Conflict(
        "A member who still has listings cannot be deleted. Delete their listings first.");
}
