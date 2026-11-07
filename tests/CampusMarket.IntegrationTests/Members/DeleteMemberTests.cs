using System.Net;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Members;

public sealed class DeleteMemberTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_MemberWithoutListings_When_Deleting_Then_Returns204AndMemberIsGone()
    {
        var member = NewMember();
        await SeedAsync(member);

        AuthenticateAs(member.Id);

        var response = await Client.DeleteAsync($"/api/v1/members/{member.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        Assert.Empty(await response.Content.ReadAsByteArrayAsync());

        Assert.Equal(0, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    [Fact]
    public async Task Given_MemberWithListing_When_Deleting_Then_Returns409AndMemberAndListingAreKept()
    {
        var member = NewMember();
        var listing = Listing.Create(
            member.Id, "Calculus I", "Barely used", ListingCategory.Textbook, ItemCondition.Good,
            Money.Create(45m), Factory.Clock.GetUtcNow(), TestIds.ListingId);
        await SeedAsync(member, listing);

        AuthenticateAs(member.Id);

        var response = await Client.DeleteAsync($"/api/v1/members/{member.Id}");

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict",
            "A member who still has listings cannot be deleted. Delete their listings first.");

        var savedMember = await QueryDbAsync(db => db.Members.SingleAsync());
        Assert.Equal(member.Id, savedMember.Id);
        var savedListing = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(listing.Id, savedListing.Id);
        Assert.Equal(member.Id, savedListing.SellerId);
    }

    [Fact]
    public async Task Given_AnotherMember_When_Deleting_Then_Returns403AndMemberIsKept()
    {
        var member = NewMember();
        await SeedAsync(member);
        AuthenticateAs(TestIds.SecondMemberId);

        var response = await Client.DeleteAsync($"/api/v1/members/{member.Id}");

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "Forbidden", "You can only delete your own account.");

        var saved = await QueryDbAsync(db => db.Members.SingleAsync());
        Assert.Equal(member.Id, saved.Id);
    }

    private Member NewMember() =>
        Member.Create("Ana Pop", Email.Create("ana.pop@uaic.ro"), "password-hash", Factory.Clock.GetUtcNow(), TestIds.MemberId);
}
