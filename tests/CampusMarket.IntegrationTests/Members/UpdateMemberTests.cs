using System.Net;
using System.Net.Http.Json;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Members.UpdateMember;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Members;

public sealed class UpdateMemberTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_ExistingMember_When_Updating_Then_Returns200AndNewValuesAreStored()
    {
        var member = NewMember();
        await SeedAsync(member);
        var request = new UpdateMemberRequest("Ana Ionescu", "Ana.Ionescu@UAIC.ro");

        AuthenticateAs(member.Id);

        var response = await Client.PutAsJsonAsync($"/api/v1/members/{member.Id}", request, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<UpdateMemberResponse>(response);
        Assert.Equal(member.Id, body.Id);
        Assert.Equal("Ana Ionescu", body.DisplayName);
        Assert.Equal("ana.ionescu@uaic.ro", body.Email);
        Assert.Equal(Factory.Clock.GetUtcNow(), body.CreatedAt);

        var saved = await QueryDbAsync(db => db.Members.SingleAsync());
        Assert.Equal("Ana Ionescu", saved.DisplayName);
        Assert.Equal("ana.ionescu@uaic.ro", saved.Email.Value);
        Assert.Equal(Factory.Clock.GetUtcNow(), saved.CreatedAt);
    }

    [Fact]
    public async Task Given_BlankDisplayName_When_Updating_Then_Returns400AndOldValuesAreKept()
    {
        var member = NewMember();
        await SeedAsync(member);
        var request = new UpdateMemberRequest("   ", "ana.ionescu@uaic.ro");

        AuthenticateAs(member.Id);

        var response = await Client.PutAsJsonAsync($"/api/v1/members/{member.Id}", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "DisplayName is required.");

        var saved = await QueryDbAsync(db => db.Members.SingleAsync());
        Assert.Equal("Ana Pop", saved.DisplayName);
        Assert.Equal("ana.pop@uaic.ro", saved.Email.Value);
    }

    [Fact]
    public async Task Given_AnotherMember_When_Updating_Then_Returns403AndOldValuesAreKept()
    {
        var member = NewMember();
        await SeedAsync(member);
        var request = new UpdateMemberRequest("Ana Ionescu", "ana.ionescu@uaic.ro");
        AuthenticateAs(TestIds.SecondMemberId);

        var response = await Client.PutAsJsonAsync($"/api/v1/members/{member.Id}", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "Forbidden", "You can only update your own account.");

        var saved = await QueryDbAsync(db => db.Members.SingleAsync());
        Assert.Equal("Ana Pop", saved.DisplayName);
        Assert.Equal("ana.pop@uaic.ro", saved.Email.Value);
    }

    [Fact]
    public async Task Given_EmailUsedByAnotherMember_When_Updating_Then_Returns409AndOldValuesAreKept()
    {
        var member = NewMember();
        var other = Member.Create(
            "Ion Rusu", Email.Create("ion.rusu@uaic.ro"), "password-hash", Factory.Clock.GetUtcNow(), TestIds.SecondMemberId);
        await SeedAsync(member, other);
        var request = new UpdateMemberRequest("Ana Ionescu", " Ion.Rusu@UAIC.ro ");
        AuthenticateAs(member.Id);

        var response = await Client.PutAsJsonAsync($"/api/v1/members/{member.Id}", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict",
            "A member with email ion.rusu@uaic.ro already exists.");

        var saved = await QueryDbAsync(db => db.Members.SingleAsync(m => m.Id == member.Id));
        Assert.Equal("Ana Pop", saved.DisplayName);
        Assert.Equal("ana.pop@uaic.ro", saved.Email.Value);
        Assert.Equal(2, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    private Member NewMember() =>
        Member.Create("Ana Pop", Email.Create("ana.pop@uaic.ro"), "password-hash", Factory.Clock.GetUtcNow(), TestIds.MemberId);
}
