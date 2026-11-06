using CampusMarket.Domain.Members;

namespace CampusMarket.Features.Auth;

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

public interface IAccessTokenIssuer
{
    AccessToken Issue(Member member);
}
