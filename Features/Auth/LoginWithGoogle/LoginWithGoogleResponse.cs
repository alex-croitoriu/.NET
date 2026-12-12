namespace CampusMarket.Features.Auth.LoginWithGoogle;

public sealed record LoginWithGoogleResponse(string AccessToken, DateTimeOffset ExpiresAt, bool IsNewMember)
{
    public static LoginWithGoogleResponse From(AccessToken token, bool isNewMember) =>
        new(token.Value, token.ExpiresAt, isNewMember);
}
