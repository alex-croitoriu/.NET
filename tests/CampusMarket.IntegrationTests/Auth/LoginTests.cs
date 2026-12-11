using System.Net;
using System.Net.Http.Json;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Auth.Login;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CampusMarket.IntegrationTests.Auth;

public sealed class LoginTests : IntegrationTestBase
{
    private const string CorrectPassword = "campus-pass-123";

    [Fact]
    public async Task Given_ExistingMember_When_LoggingInWithCorrectPassword_Then_Returns200WithTokenForThatMember()
    {
        var member = await SeedMemberAsync();
        var request = new LoginRequest("  Ana.Pop@UAIC.ro ", CorrectPassword);

        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", request, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<LoginResponse>(response);
        Assert.Equal(Factory.Clock.GetUtcNow().AddMinutes(60), body.ExpiresAt);
        var token = new JsonWebTokenHandler().ReadJsonWebToken(body.AccessToken);
        Assert.Equal(member.Id.ToString(), token.Subject);
        Assert.Equal(body.ExpiresAt.UtcDateTime, token.ValidTo);

        var saved = await QueryDbAsync(db => db.Members.SingleAsync());
        Assert.Equal(member.Id, saved.Id);
        Assert.Equal(member.PasswordHash, saved.PasswordHash);
    }

    [Fact]
    public async Task Given_ExistingMember_When_LoggingInWithWrongPassword_Then_Returns401()
    {
        await SeedMemberAsync();
        var request = new LoginRequest("ana.pop@uaic.ro", "wrong-password");

        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "Unauthorized", "Invalid email or password.");

        Assert.Equal(1, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    [Fact]
    public async Task Given_UnknownEmail_When_LoggingIn_Then_Returns401WithSameMessageAsWrongPassword()
    {
        await SeedMemberAsync();
        var request = new LoginRequest("nobody@uaic.ro", CorrectPassword);

        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "Unauthorized", "Invalid email or password.");

        Assert.Equal(1, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    [Fact]
    public async Task Given_MalformedEmail_When_LoggingIn_Then_Returns400()
    {
        await SeedMemberAsync();
        var request = new LoginRequest("not-an-email", CorrectPassword);

        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "Email is not a valid address.");

        Assert.Equal(1, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    // appsettings.json allows 5 login attempts per client IP per 60-second window; each test gets a fresh host,
    // so a fresh limiter.
    private const int LoginPermitLimit = 5;

    [Fact]
    public async Task Given_FiveFailedAttempts_When_LoggingInAgainWithCorrectPassword_Then_Returns429WithRetryAfter()
    {
        await SeedMemberAsync();
        for (var attempt = 0; attempt < LoginPermitLimit; attempt++)
        {
            var failed = await Client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("ana.pop@uaic.ro", "wrong-password"), Json);
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("ana.pop@uaic.ro", CorrectPassword), Json);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var retryAfter = response.Headers.RetryAfter?.Delta;
        Assert.NotNull(retryAfter);
        Assert.InRange(retryAfter.Value, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(60));
        await AssertProblemAsync(response, HttpStatusCode.TooManyRequests, "Too many requests",
            $"Too many attempts. Try again in {(int)retryAfter.Value.TotalSeconds} seconds.");
    }

    [Fact]
    public async Task Given_FiveSuccessfulLogins_When_LoggingInAgain_Then_Returns429()
    {
        await SeedMemberAsync();
        for (var attempt = 0; attempt < LoginPermitLimit; attempt++)
        {
            var ok = await Client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("ana.pop@uaic.ro", CorrectPassword), Json);
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }

        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("ana.pop@uaic.ro", CorrectPassword), Json);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task Given_LoginLimitReached_When_CallingAnotherEndpoint_Then_ItIsNotLimited()
    {
        await SeedMemberAsync();
        for (var attempt = 0; attempt <= LoginPermitLimit; attempt++)
            await Client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("ana.pop@uaic.ro", "wrong-password"), Json);

        var response = await Client.GetAsync("/api/v1/listings");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<Member> SeedMemberAsync()
    {
        var passwordHash = Factory.Services.GetRequiredService<IPasswordHasher>().Hash(Password.Create(CorrectPassword).Value);
        var member = NewMember(passwordHash: passwordHash);
        await SeedAsync(member);
        return member;
    }
}
