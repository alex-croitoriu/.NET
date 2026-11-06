namespace CampusMarket.Features.Auth.Login;

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt)
{
    public static LoginResponse From(AccessToken token) => new(token.Value, token.ExpiresAt);
}
