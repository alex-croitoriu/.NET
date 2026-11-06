using CampusMarket.Domain.Members;

namespace CampusMarket.UnitTests.TestDoubles;

public sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(Password password) => $"hashed:{password.Value}";

    public bool Verify(string passwordHash, string password) => passwordHash == $"hashed:{password}";
}
