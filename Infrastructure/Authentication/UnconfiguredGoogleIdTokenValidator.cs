using CampusMarket.Features.Auth;

namespace CampusMarket.Infrastructure.Authentication;

// Used when Google:ClientId is empty: the API still starts and POST /auth/google answers 503.
public sealed class UnconfiguredGoogleIdTokenValidator : IGoogleIdTokenValidator
{
    public bool IsConfigured => false;

    public Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("Google sign-in is not configured; check IsConfigured first.");
}
