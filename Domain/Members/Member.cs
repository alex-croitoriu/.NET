using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;

namespace CampusMarket.Domain.Members;

public sealed class Member
{
    public const int MaxDisplayNameLength = 80;
    public const int MaxPasswordHashLength = 256;

    public Guid Id { get; private init; }
    public string DisplayName { get; private set; } = null!;
    public Email Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private init; }

    // Used by EF Core when loading a member. Code creates members only through Create.
    private Member() { }

    public static Result<Member> Create(string? displayName, Email? email, string? passwordHash, DateTimeOffset createdAt, Guid? id = null)
    {
        var validId = Guard.NotEmpty(id ?? Guid.NewGuid(), nameof(id));
        if (validId.IsFailure)
            return validId.Error;

        var validDisplayName = Guard.NotBlank(displayName, nameof(DisplayName), MaxDisplayNameLength);
        if (validDisplayName.IsFailure)
            return validDisplayName.Error;

        if (email is null)
            return MemberErrors.EmailRequired;

        var validPasswordHash = Guard.NotBlank(passwordHash, nameof(PasswordHash), MaxPasswordHashLength);
        if (validPasswordHash.IsFailure)
            return validPasswordHash.Error;

        return new Member
        {
            Id = validId.Value,
            DisplayName = validDisplayName.Value,
            Email = email,
            PasswordHash = validPasswordHash.Value,
            CreatedAt = createdAt
        };
    }

    public Result Update(string? displayName, Email? email)
    {
        var validDisplayName = Guard.NotBlank(displayName, nameof(DisplayName), MaxDisplayNameLength);
        if (validDisplayName.IsFailure)
            return validDisplayName.Error;

        if (email is null)
            return MemberErrors.EmailRequired;

        DisplayName = validDisplayName.Value;
        Email = email;
        return Result.Success();
    }

    public Result CheckCanBeDeleted(IEnumerable<Listing> allListings) =>
        allListings.Any(l => l.SellerId == Id) ? MemberErrors.HasListings : Result.Success();
}