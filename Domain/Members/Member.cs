using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;

namespace CampusMarket.Domain.Members;

public sealed class Member
{
    public const int MaxDisplayNameLength = 80;
    public const int MaxPasswordHashLength = 256;

    public Guid Id { get; }
    public string DisplayName { get; private set; }
    public Email Email { get; private set; }
    public string PasswordHash { get; private set; }
    public DateTimeOffset CreatedAt { get; }

    private Member(Guid id, string displayName, Email email, string passwordHash, DateTimeOffset createdAt)
    {
        Id = id;
        DisplayName = displayName;
        Email = email;
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    public static Member Create(string? displayName, Email? email, string? passwordHash, DateTimeOffset createdAt, Guid? id = null) =>
        new(
            id is null ? Guid.NewGuid() : Guard.NotEmpty(id.Value, nameof(id)),
            Guard.NotBlank(displayName, nameof(DisplayName), MaxDisplayNameLength),
            email ?? throw new DomainException("Email is required."),
            Guard.NotBlank(passwordHash, nameof(PasswordHash), MaxPasswordHashLength),
            createdAt);

    public void Update(string? displayName, Email? email)
    {
        var newName = Guard.NotBlank(displayName, nameof(DisplayName), MaxDisplayNameLength);
        var newEmail = email ?? throw new DomainException("Email is required.");

        DisplayName = newName;
        Email = newEmail;
    }

    public void EnsureCanBeRemoved(IEnumerable<Listing> allListings)
    {
        if (allListings.Any(l => l.SellerId == Id))
            throw new DomainException(
                "A member who still has listings cannot be deleted. Delete their listings first.");
    }
}