namespace CampusMarket.Infrastructure.Authentication;

public sealed class GoogleOptions
{
    public const string SectionName = "Google";
    public const string OpenIdConfigurationUrl = "https://accounts.google.com/.well-known/openid-configuration";

    // OAuth 2.0 client ID of the web client (Google Cloud Console > APIs & Services > Credentials, type
    // "Web application"), ending in .apps.googleusercontent.com. ID tokens are accepted only if their `aud` is this.
    // Not a secret, but set per machine (user secrets or Google__ClientId); empty turns Google sign-in off.
    public string ClientId { get; init; } = string.Empty;
}
