using System.Security.Cryptography;
using CampusMarket.Features.Auth;
using CampusMarket.Infrastructure.Authentication;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace CampusMarket.IntegrationTests.Auth;

// The real validator, against a local RSA key published as if it were Google's: no network.
public sealed class GoogleIdTokenValidatorTests : IDisposable
{
    private const string ClientId = "campusmarket-test.apps.googleusercontent.com";
    private const string GoogleIssuer = "https://accounts.google.com";
    private const string Subject = "109876543210987654321";
    private const string EmailAddress = "ana.pop@gmail.com";
    private const string Name = "Ana Pop";

    private readonly RSA _rsa = RSA.Create(2048);
    private readonly RSA _attackerRsa = RSA.Create(2048);
    private readonly RsaSecurityKey _key;
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));
    private readonly GoogleIdTokenValidator _validator;

    public GoogleIdTokenValidatorTests()
    {
        _key = new RsaSecurityKey(_rsa) { KeyId = "google-key-1" };
        var config = new OpenIdConnectConfiguration { Issuer = GoogleIssuer };
        config.SigningKeys.Add(_key);
        _validator = new GoogleIdTokenValidator(
            new StaticConfigurationManager<OpenIdConnectConfiguration>(config), ClientId, _clock);
    }

    [Fact]
    public async Task Given_ValidToken_When_Validating_Then_ReturnsGoogleIdentity()
    {
        var token = Sign();

        var identity = await _validator.ValidateAsync(token, CancellationToken.None);

        Assert.Equal(new GoogleIdentity(Subject, EmailAddress, true, Name), identity);
    }

    [Fact]
    public async Task Given_IssuerWithoutScheme_When_Validating_Then_IsAccepted()
    {
        var token = Sign(issuer: "accounts.google.com");

        var identity = await _validator.ValidateAsync(token, CancellationToken.None);

        Assert.NotNull(identity);
    }

    [Fact]
    public async Task Given_AudienceOfAnotherClient_When_Validating_Then_ReturnsNull()
    {
        var token = Sign(audience: "another-app.apps.googleusercontent.com");

        var identity = await _validator.ValidateAsync(token, CancellationToken.None);

        Assert.Null(identity);
    }

    [Fact]
    public async Task Given_OtherIssuer_When_Validating_Then_ReturnsNull()
    {
        var token = Sign(issuer: "https://evil.example");

        var identity = await _validator.ValidateAsync(token, CancellationToken.None);

        Assert.Null(identity);
    }

    [Fact]
    public async Task Given_TokenSignedWithAnotherKey_When_Validating_Then_ReturnsNull()
    {
        var token = Sign(key: new RsaSecurityKey(_attackerRsa) { KeyId = "attacker-key" });

        var identity = await _validator.ValidateAsync(token, CancellationToken.None);

        Assert.Null(identity);
    }

    [Fact]
    public async Task Given_ExpiredToken_When_Validating_Then_ReturnsNull()
    {
        var token = Sign();
        _clock.Advance(TimeSpan.FromMinutes(66));

        var identity = await _validator.ValidateAsync(token, CancellationToken.None);

        Assert.Null(identity);
    }

    [Fact]
    public async Task Given_TokenWithoutEmail_When_Validating_Then_ReturnsNull()
    {
        var token = Sign(claims: Claims(email: null));

        var identity = await _validator.ValidateAsync(token, CancellationToken.None);

        Assert.Null(identity);
    }

    [Fact]
    public async Task Given_UnverifiedEmail_When_Validating_Then_IdentityIsNotVerified()
    {
        var token = Sign(claims: Claims(emailVerified: false));

        var identity = await _validator.ValidateAsync(token, CancellationToken.None);

        Assert.NotNull(identity);
        Assert.False(identity.EmailVerified);
    }

    [Fact]
    public async Task Given_TokenWithoutName_When_Validating_Then_IdentityHasNoName()
    {
        var token = Sign(claims: Claims(name: null));

        var identity = await _validator.ValidateAsync(token, CancellationToken.None);

        Assert.NotNull(identity);
        Assert.Null(identity.Name);
    }

    [Fact]
    public async Task Given_TextThatIsNotAJwt_When_Validating_Then_ReturnsNull()
    {
        var identity = await _validator.ValidateAsync("not-a-jwt", CancellationToken.None);

        Assert.Null(identity);
    }

    private static Dictionary<string, object> Claims(
        string? email = EmailAddress, bool emailVerified = true, string? name = Name)
    {
        var claims = new Dictionary<string, object> { ["sub"] = Subject, ["email_verified"] = emailVerified };
        if (email is not null)
            claims["email"] = email;
        if (name is not null)
            claims["name"] = name;
        return claims;
    }

    private string Sign(
        string issuer = GoogleIssuer, string audience = ClientId, SecurityKey? key = null, Dictionary<string, object>? claims = null)
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddHours(1),
            Claims = claims ?? Claims(),
            SigningCredentials = new SigningCredentials(key ?? _key, SecurityAlgorithms.RsaSha256)
        });
    }

    public void Dispose()
    {
        _rsa.Dispose();
        _attackerRsa.Dispose();
    }
}
