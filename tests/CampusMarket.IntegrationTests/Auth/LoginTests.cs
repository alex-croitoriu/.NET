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

    private async Task<Member> SeedMemberAsync()
    {
        var passwordHash = Factory.Services.GetRequiredService<IPasswordHasher>().Hash(Password.Create(CorrectPassword));
        var member = Member.Create(
            "Ana Pop", Email.Create("ana.pop@uaic.ro"), passwordHash, Factory.Clock.GetUtcNow(), TestIds.MemberId);
        await SeedAsync(member);
        return member;
    }
}
