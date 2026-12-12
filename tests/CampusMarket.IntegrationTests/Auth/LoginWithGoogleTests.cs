using System.Net;
using System.Net.Http.Json;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Auth;
using CampusMarket.Features.Auth.GetCurrentMember;
using CampusMarket.Features.Auth.Login;
using CampusMarket.Features.Auth.LoginWithGoogle;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CampusMarket.IntegrationTests.Auth;

public sealed class LoginWithGoogleTests : IntegrationTestBase
{
    private const string Route = "/api/v1/auth/google";
    private const string IdToken = "google-id-token";
    private const string GoogleSubject = "109876543210987654321";
    private static readonly GoogleIdentity Ana = new(GoogleSubject, "Ana.Pop@UAIC.ro", EmailVerified: true, "Ana Pop");

    [Fact]
    public async Task Given_NewGoogleAccount_When_LoggingIn_Then_Returns200AndCreatesMemberWithoutPassword()
    {
        Factory.Google.Accept(IdToken, Ana);

        var response = await Client.PostAsJsonAsync(Route, new LoginWithGoogleRequest(IdToken), Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<LoginWithGoogleResponse>(response);
        Assert.True(body.IsNewMember);
        Assert.Equal(Factory.Clock.GetUtcNow().AddMinutes(60), body.ExpiresAt);

        var saved = await QueryDbAsync(db => db.Members.SingleAsync());
        var token = new JsonWebTokenHandler().ReadJsonWebToken(body.AccessToken);
        Assert.Equal(saved.Id.ToString(), token.Subject);
        Assert.Equal("Ana Pop", saved.DisplayName);
        Assert.Equal("ana.pop@uaic.ro", saved.Email.Value);
        Assert.Equal(GoogleSubject, saved.GoogleSubject);
        Assert.Null(saved.PasswordHash);
    }

    [Fact]
    public async Task Given_MemberLinkedToGoogleAccount_When_LoggingInAgain_Then_Returns200ForSameMember()
    {
        await SeedAsync(NewGoogleMember());
        Factory.Google.Accept(IdToken, Ana);

        var response = await Client.PostAsJsonAsync(Route, new LoginWithGoogleRequest(IdToken), Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<LoginWithGoogleResponse>(response);
        Assert.False(body.IsNewMember);
        Assert.Equal(TestIds.MemberId.ToString(), new JsonWebTokenHandler().ReadJsonWebToken(body.AccessToken).Subject);

        Assert.Equal(1, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    [Fact]
    public async Task Given_AccessTokenFromGoogleLogin_When_GettingCurrentMember_Then_ReturnsThatMember()
    {
        Factory.Google.Accept(IdToken, Ana);
        var login = await Client.PostAsJsonAsync(Route, new LoginWithGoogleRequest(IdToken), Json);
        AuthenticateWithToken((await ReadBodyAsync<LoginWithGoogleResponse>(login)).AccessToken);

        var response = await Client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<GetCurrentMemberResponse>(response);
        Assert.Equal("ana.pop@uaic.ro", body.Email);
    }

    [Fact]
    public async Task Given_EmailRegisteredWithPassword_When_LoggingInWithGoogle_Then_Returns409AndLinksNothing()
    {
        await SeedAsync(NewMember());
        Factory.Google.Accept(IdToken, Ana);

        var response = await Client.PostAsJsonAsync(Route, new LoginWithGoogleRequest(IdToken), Json);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict",
            "A member with email ana.pop@uaic.ro already exists. Log in with your email and password.");

        var saved = await QueryDbAsync(db => db.Members.SingleAsync());
        Assert.Null(saved.GoogleSubject);
    }

    [Fact]
    public async Task Given_InvalidIdToken_When_LoggingIn_Then_Returns401AndCreatesNoMember()
    {
        var response = await Client.PostAsJsonAsync(Route, new LoginWithGoogleRequest("made-up-token"), Json);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "Unauthorized", "Invalid Google ID token.");

        Assert.Equal(0, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    [Fact]
    public async Task Given_UnverifiedGoogleEmail_When_LoggingIn_Then_Returns401()
    {
        Factory.Google.Accept(IdToken, Ana with { EmailVerified = false });

        var response = await Client.PostAsJsonAsync(Route, new LoginWithGoogleRequest(IdToken), Json);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "Unauthorized",
            "The email address of this Google account is not verified.");

        Assert.Equal(0, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    [Fact]
    public async Task Given_MissingIdToken_When_LoggingIn_Then_Returns400()
    {
        var response = await Client.PostAsJsonAsync(Route, new LoginWithGoogleRequest(null), Json);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "IdToken is required.");
    }

    [Fact]
    public async Task Given_GoogleSignInNotConfigured_When_LoggingIn_Then_Returns503()
    {
        Factory.Google.IsConfigured = false;

        var response = await Client.PostAsJsonAsync(Route, new LoginWithGoogleRequest(IdToken), Json);

        await AssertProblemAsync(response, HttpStatusCode.ServiceUnavailable, "Service unavailable",
            "Google sign-in is not configured.");
    }

    [Fact]
    public async Task Given_MemberWhoOnlySignsInWithGoogle_When_LoggingInWithPassword_Then_Returns401()
    {
        await SeedAsync(NewGoogleMember());

        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("ana.pop@uaic.ro", "campus-pass-123"), Json);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "Unauthorized", "Invalid email or password.");
    }

    [Fact]
    public async Task Given_FivePasswordLoginAttempts_When_LoggingInWithGoogle_Then_Returns429()
    {
        Factory.Google.Accept(IdToken, Ana);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var failed = await Client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("ana.pop@uaic.ro", "wrong-password"), Json);
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var response = await Client.PostAsJsonAsync(Route, new LoginWithGoogleRequest(IdToken), Json);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    private Member NewGoogleMember() =>
        Member.CreateWithGoogle("Ana Pop", Email.Create("ana.pop@uaic.ro").Value, GoogleSubject, Factory.Clock.GetUtcNow(), TestIds.MemberId).Value;
}
