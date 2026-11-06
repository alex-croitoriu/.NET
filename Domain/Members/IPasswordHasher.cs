namespace CampusMarket.Domain.Members;

public interface IPasswordHasher
{
    string Hash(Password password);

    bool Verify(string passwordHash, string password);
}
