using System.Net;
using System.Net.Http.Json;
using CampusMarket.Features.Members.CreateMember;
using Microsoft.EntityFrameworkCore;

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
