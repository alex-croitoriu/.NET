using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;

namespace CampusMarket.Domain.Members;

public sealed class Member
{
    public const int MaxDisplayNameLength = 80;
    public const int MaxPasswordHashLength = 256;
    // Google's `sub` claim: at most 255 ASCII characters (OpenID Connect Core 1.0, section 2).
    public const int MaxGoogleSubjectLength = 255;

    public Guid Id { get; private init; }
    public string DisplayName { get; private set; } = null!;
    public Email Email { get; private set; } = null!;
    // Null for a member who only signs in with Google.
    public string? PasswordHash { get; private set; }
    // The Google account this member signs in with (its stable `sub`, not its email), or null.
    public string? GoogleSubject { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; }

    // Used by EF Core when loading a member. Code creates members only through Create and CreateWithGoogle.
    private Member() { }

    // A member who signs in with email and password.
    public static Result<Member> Create(string? displayName, Email? email, string? passwordHash, DateTimeOffset createdAt, Guid? id = null)
    {
        var member = New(displayName, email, createdAt, id);
        if (member.IsFailure)
            return member;

        var validPasswordHash = Guard.NotBlank(passwordHash, nameof(PasswordHash), MaxPasswordHashLength);
        if (validPasswordHash.IsFailure)
            return validPasswordHash.Error;

        member.Value.PasswordHash = validPasswordHash.Value;
        return member;
    }

    // A member who signs in with Google only, so has no password.
    public static Result<Member> CreateWithGoogle(string? displayName, Email? email, string? googleSubject, DateTimeOffset createdAt, Guid? id = null)
    {
        var member = New(displayName, email, createdAt, id);
        if (member.IsFailure)
            return member;

        var validGoogleSubject = Guard.NotBlank(googleSubject, nameof(GoogleSubject), MaxGoogleSubjectLength);
        if (validGoogleSubject.IsFailure)
            return validGoogleSubject.Error;

        member.Value.GoogleSubject = validGoogleSubject.Value;
        return member;
    }

    // What every member has, whichever way they sign in.
    private static Result<Member> New(string? displayName, Email? email, DateTimeOffset createdAt, Guid? id)
    {
        var validId = Guard.NotEmpty(id ?? Guid.NewGuid(), nameof(id));
        if (validId.IsFailure)
            return validId.Error;

        var validDisplayName = Guard.NotBlank(displayName, nameof(DisplayName), MaxDisplayNameLength);
        if (validDisplayName.IsFailure)
            return validDisplayName.Error;

        if (email is null)
            return MemberErrors.EmailRequired;

        return new Member
        {
            Id = validId.Value,
            DisplayName = validDisplayName.Value,
            Email = email,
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

    public Result CheckCanBeDeleted(IEnumerable<Listing> listings) =>
        listings.Any(l => l.SellerId == Id) ? MemberErrors.HasListings : Result.Success();
}