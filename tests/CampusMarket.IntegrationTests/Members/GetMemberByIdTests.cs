using System.Net;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Members.GetMemberById;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Members;

public sealed class GetMemberByIdTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_ExistingMember_When_GettingById_Then_Returns200WithSeededValues()
    {
        var member = Member.Create("Ana Pop", Email.Create("ana.pop@uaic.ro"), "password-hash", Factory.Clock.GetUtcNow(), TestIds.MemberId);
        await SeedAsync(member);

        AuthenticateAs(member.Id);

        var response = await Client.GetAsync($"/api/v1/members/{member.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<GetMemberByIdResponse>(response);
        Assert.Equal(member.Id, body.Id);
        Assert.Equal("Ana Pop", body.DisplayName);
        Assert.Equal("ana.pop@uaic.ro", body.Email);
        Assert.Equal(Factory.Clock.GetUtcNow(), body.CreatedAt);

        var saved = await QueryDbAsync(db => db.Members.SingleAsync());
        Assert.Equal(member.Id, saved.Id);
        Assert.Equal("Ana Pop", saved.DisplayName);
    }

    [Fact]
    public async Task Given_UnknownId_When_GettingById_Then_Returns404AndDatabaseIsUnchanged()
    {
        var member = Member.Create("Ana Pop", Email.Create("ana.pop@uaic.ro"), "password-hash", Factory.Clock.GetUtcNow(), TestIds.MemberId);
        await SeedAsync(member);
        var unknownId = TestIds.UnknownId;

        AuthenticateAs(member.Id);

        var response = await Client.GetAsync($"/api/v1/members/{unknownId}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Member {unknownId} was not found.");

        var saved = await QueryDbAsync(db => db.Members.SingleAsync());
        Assert.Equal(member.Id, saved.Id);
    }
}
