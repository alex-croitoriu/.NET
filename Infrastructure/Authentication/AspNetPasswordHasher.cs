using CampusMarket.Domain.Members;
using Microsoft.AspNetCore.Identity;

namespace CampusMarket.Infrastructure.Authentication;

public sealed class AspNetPasswordHasher : Domain.Members.IPasswordHasher
{
    private static readonly object User = new();

    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(Password password) => _hasher.HashPassword(User, password.Value);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(User, passwordHash, password) != PasswordVerificationResult.Failed;
}
