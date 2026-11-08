using CampusMarket.Domain.Members;
using CampusMarket.Features.Auth;

namespace CampusMarket.UnitTests.TestDoubles;

public sealed class FakeAccessTokenIssuer(DateTimeOffset expiresAt) : IAccessTokenIssuer
{
    public AccessToken Issue(Member member) => new($"token-for:{member.Id}", expiresAt);
}
