using System.Net;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Members.GetMembers;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Members;

public sealed class GetMembersTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_ThreeMembers_When_SearchingByName_Then_Returns200WithMatchingMembersInCreationOrder()
    {
        var anaPop = NewMember(TestIds.MemberId, "Ana Pop", "ana.pop@uaic.ro");
        Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var ion = NewMember(TestIds.SecondMemberId, "Ion Rusu", "ion.rusu@uaic.ro");
        Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var anaMaria = NewMember(TestIds.ThirdMemberId, "Ana Maria", "ana.maria@uaic.ro");
        await SeedAsync(anaPop, ion, anaMaria);

        AuthenticateAs(TestIds.MemberId);

        var response = await Client.GetAsync("/api/v1/members?search=ana&page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<GetMembersResponse>(response);
        Assert.Equal(1, body.Page);
        Assert.Equal(10, body.PageSize);
        Assert.Equal(2, body.TotalCount);
        Assert.Equal(
            new[]
            {
                new MemberSummary(anaPop.Id, "Ana Pop", "ana.pop@uaic.ro"),
                new MemberSummary(anaMaria.Id, "Ana Maria", "ana.maria@uaic.ro")
            },
            body.Items);

        Assert.Equal(3, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    [Fact]
    public async Task Given_PageZero_When_GettingMembers_Then_Returns400AndDatabaseIsUnchanged()
    {
        await SeedAsync(NewMember(TestIds.MemberId, "Ana Pop", "ana.pop@uaic.ro"));

        AuthenticateAs(TestIds.MemberId);

        var response = await Client.GetAsync("/api/v1/members?page=0");

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "page must be 1 or greater.");

        Assert.Equal(1, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    private Member NewMember(Guid id, string displayName, string email) =>
        Member.Create(displayName, Email.Create(email), "password-hash", Factory.Clock.GetUtcNow(), id);
}
