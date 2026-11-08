using System.Net;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Auth.GetCurrentMember;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Auth;

public sealed class GetCurrentMemberTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_LoggedInMember_When_GettingMe_Then_Returns200WithOwnProfile()
    {
        var member = NewMember(TestIds.MemberId, "Ana Pop", "ana.pop@uaic.ro");
        var other = NewMember(TestIds.SecondMemberId, "Ion Rusu", "ion.rusu@uaic.ro");
        await SeedAsync(member, other);
        AuthenticateAs(member.Id);

        var response = await Client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<GetCurrentMemberResponse>(response);
        Assert.Equal(new GetCurrentMemberResponse(member.Id, "Ana Pop", "ana.pop@uaic.ro", Factory.Clock.GetUtcNow()), body);

        Assert.Equal(2, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    [Fact]
    public async Task Given_TokenForMemberThatNoLongerExists_When_GettingMe_Then_Returns404()
    {
        await SeedAsync(NewMember(TestIds.MemberId, "Ana Pop", "ana.pop@uaic.ro"));
        var deletedMemberId = TestIds.UnknownId;
        AuthenticateAs(deletedMemberId);

        var response = await Client.GetAsync("/api/v1/auth/me");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Member {deletedMemberId} was not found.");

        Assert.Equal(TestIds.MemberId, (await QueryDbAsync(db => db.Members.SingleAsync())).Id);
    }

    private Member NewMember(Guid id, string displayName, string email) =>
        Member.Create(displayName, Email.Create(email), "password-hash", Factory.Clock.GetUtcNow(), id);
}
