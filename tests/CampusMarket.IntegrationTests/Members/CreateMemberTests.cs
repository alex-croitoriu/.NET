using System.Net;
using System.Net.Http.Json;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Members.CreateMember;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMarket.IntegrationTests.Members;

public sealed class CreateMemberTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_ValidRequest_When_CreatingMember_Then_Returns201AndMemberIsStored()
    {
        var request = new CreateMemberRequest("Ana Pop", "  Ana.Pop@UAIC.ro ", "campus-pass-123");

        var response = await Client.PostAsJsonAsync("/api/v1/members", request, Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadBodyAsync<CreateMemberResponse>(response);
        Assert.Equal($"/api/v1/members/{body.Id}", response.Headers.Location!.OriginalString);
        Assert.NotEqual(Guid.Empty, body.Id);
        Assert.Equal("Ana Pop", body.DisplayName);
        Assert.Equal("ana.pop@uaic.ro", body.Email);
        Assert.Equal(Factory.Clock.GetUtcNow(), body.CreatedAt);

        var saved = await QueryDbAsync(db => db.Members.SingleAsync());
        Assert.Equal(body.Id, saved.Id);
        Assert.Equal("Ana Pop", saved.DisplayName);
        Assert.Equal("ana.pop@uaic.ro", saved.Email.Value);
        Assert.Equal(Factory.Clock.GetUtcNow(), saved.CreatedAt);
        Assert.NotEqual("campus-pass-123", saved.PasswordHash);
        Assert.True(Factory.Services.GetRequiredService<IPasswordHasher>().Verify(saved.PasswordHash, "campus-pass-123"));
    }

    [Fact]
    public async Task Given_EmailAlreadyUsed_When_CreatingMember_Then_Returns409AndNoSecondMemberIsStored()
    {
        var existing = Member.Create(
            "Ana Pop", Email.Create("ana.pop@uaic.ro"), "password-hash", Factory.Clock.GetUtcNow(), TestIds.MemberId);
        await SeedAsync(existing);
        var request = new CreateMemberRequest("Ana Popescu", " Ana.Pop@UAIC.ro ", "campus-pass-123");

        var response = await Client.PostAsJsonAsync("/api/v1/members", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict",
            "A member with email ana.pop@uaic.ro already exists.");

        var saved = await QueryDbAsync(db => db.Members.SingleAsync());
        Assert.Equal(existing.Id, saved.Id);
        Assert.Equal("Ana Pop", saved.DisplayName);
    }

    [Fact]
    public async Task Given_PasswordShorterThanEightCharacters_When_CreatingMember_Then_Returns400AndNoMemberIsStored()
    {
        var request = new CreateMemberRequest("Ana Pop", "ana.pop@uaic.ro", "seven77");

        var response = await Client.PostAsJsonAsync("/api/v1/members", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "Password must be at least 8 characters.");

        Assert.Equal(0, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    [Fact]
    public async Task Given_InvalidEmail_When_CreatingMember_Then_Returns400AndNoMemberIsStored()
    {
        var request = new CreateMemberRequest("Ana Pop", "not-an-email", "campus-pass-123");

        var response = await Client.PostAsJsonAsync("/api/v1/members", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "Email is not a valid address.");

        Assert.Equal(0, await QueryDbAsync(db => db.Members.CountAsync()));
    }
}
