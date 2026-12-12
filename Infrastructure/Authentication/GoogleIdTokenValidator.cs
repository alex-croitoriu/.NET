using CampusMarket.Features.Auth;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CampusMarket.Infrastructure.Authentication;

// Checks a Google ID token's signature against Google's published keys, its issuer, its audience (our client ID)
// and its lifetime (on the injected clock, so tests control it).
public sealed class GoogleIdTokenValidator(BaseConfigurationManager googleConfiguration, string clientId, TimeProvider clock)
    : IGoogleIdTokenValidator
{
    // Google issues ID tokens with either spelling.
    private static readonly string[] Issuers = ["https://accounts.google.com", "accounts.google.com"];
    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(5);

    private readonly JsonWebTokenHandler _handler = new();

    public bool IsConfigured => true;

    public async Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken)
    {
        // Throws when Google's keys can't be downloaded and none are cached: a 500 through GlobalExceptionHandler,
        // not a misleading "invalid token".
        await googleConfiguration.GetBaseConfigurationAsync(cancellationToken);

        var result = await _handler.ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            // Signing keys come from Google's OpenID configuration: cached, and fetched again when a token is
            // signed with a key Google added since.
            ConfigurationManager = googleConfiguration,
            ValidIssuers = Issuers,
            ValidAudience = clientId,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            LifetimeValidator = (notBefore, expires, _, _) =>
            {
                var now = clock.GetUtcNow().UtcDateTime;
                return (notBefore is null || notBefore <= now + ClockSkew) && expires is not null && now - ClockSkew < expires;
            }
        });

        if (!result.IsValid || result.SecurityToken is not JsonWebToken token)
            return null;

        if (string.IsNullOrEmpty(token.Subject)
            || !token.TryGetPayloadValue<string>("email", out var email)
            || string.IsNullOrEmpty(email))
            return null;

        token.TryGetPayloadValue<string>("name", out var name);
        return new GoogleIdentity(token.Subject, email, IsEmailVerified(token), name);
    }

    // Google sends email_verified as a JSON boolean; accept the string "true" as well.
    private static bool IsEmailVerified(JsonWebToken token) =>
        (token.TryGetPayloadValue<bool>("email_verified", out var verified) && verified)
        || (token.TryGetPayloadValue<string>("email_verified", out var text) && bool.TryParse(text, out var parsed) && parsed);
}
