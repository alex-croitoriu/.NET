using CampusMarket.Features.Auth;

namespace CampusMarket.IntegrationTests;

// Integration tests never call Google: a test says which made-up tokens are valid and for which account.
public sealed class FakeGoogleIdTokenValidator : IGoogleIdTokenValidator
{
    private readonly Dictionary<string, GoogleIdentity> _tokens = [];

    public bool IsConfigured { get; set; } = true;

    // Makes idToken a valid Google ID token for identity; every other token is invalid.
    public void Accept(string idToken, GoogleIdentity identity) => _tokens[idToken] = identity;

    public Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken) =>
        Task.FromResult(_tokens.GetValueOrDefault(idToken));
}
