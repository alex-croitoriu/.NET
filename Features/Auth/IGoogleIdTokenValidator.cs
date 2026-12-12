namespace CampusMarket.Features.Auth;

// What a valid Google ID token says about its Google account.
public sealed record GoogleIdentity(string Subject, string Email, bool EmailVerified, string? Name);

// Checks Google ID tokens: the `credential` that Google Identity Services gives the browser once the user picks
// a Google account. Implemented in Infrastructure/Authentication.
public interface IGoogleIdTokenValidator
{
    // False when Google:ClientId is not set: POST /auth/google answers 503 and the rest of the API works.
    bool IsConfigured { get; }

    // Null when the token is not a valid Google ID token for this app: bad signature, wrong issuer or audience,
    // expired, or no subject or email. Check IsConfigured first.
    Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken);
}
