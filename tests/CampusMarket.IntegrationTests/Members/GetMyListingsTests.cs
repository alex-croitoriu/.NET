using System.Net;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Members.GetMyListings;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Members;

public sealed class GetMyListingsTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_OwnDraftsActiveListingAndOtherSellersDraft_When_GettingOwnDrafts_Then_Returns200WithOnlyOwnDraftsNewestFirst()
    {
        var member = NewMember(TestIds.MemberId);
        var olderDraft = NewListing(TestIds.ListingId, "Calculus I", sellerId: member.Id);
        Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var newerDraft = NewListing(TestIds.SecondListingId, "ThinkPad X1", ListingCategory.Laptop, 1500m, member.Id);
        var published = NewListing(TestIds.ThirdListingId, "Physics II", sellerId: member.Id);
        published.Publish();
        var otherSellersDraft = NewListing(Guid.NewGuid(), "Chemistry", sellerId: TestIds.SecondMemberId);
        await SeedAsync(member, olderDraft, newerDraft, published, otherSellersDraft);
        AuthenticateAs(member.Id);

        var response = await Client.GetAsync($"/api/v1/members/{member.Id}/listings?status=Draft");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<GetMyListingsResponse>(response);
        Assert.Equal(
            new[]
            {
                new MyListingItem(newerDraft.Id, "ThinkPad X1", ListingCategory.Laptop, ItemCondition.Good, 1500m, "RON",
                    ListingStatus.Draft, Factory.Clock.GetUtcNow(), null),
                new MyListingItem(olderDraft.Id, "Calculus I", ListingCategory.Textbook, ItemCondition.Good, 45m, "RON",
                    ListingStatus.Draft, Factory.Clock.GetUtcNow() - TimeSpan.FromMinutes(1), null)
            },
            body.Items);

        Assert.Equal(4, await QueryDbAsync(db => db.Listings.CountAsync()));
        var saved = await QueryDbAsync(db => db.Listings.SingleAsync(l => l.Id == olderDraft.Id));
        Assert.Equal(ListingStatus.Draft, saved.Status);
        Assert.Equal(1, saved.Version);
    }

    [Fact]
    public async Task Given_AnotherMembersId_When_GettingListings_Then_Returns403()
    {
        var member = NewMember(TestIds.MemberId);
        var other = NewMember(TestIds.SecondMemberId, "Ion Rusu", "ion.rusu@uaic.ro");
        var draft = NewListing(TestIds.ListingId, sellerId: other.Id);
        await SeedAsync(member, other, draft);
        AuthenticateAs(member.Id);

        var response = await Client.GetAsync($"/api/v1/members/{other.Id}/listings?status=Draft");

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "Forbidden", "You can only view your own listings.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Draft, saved.Status);
        Assert.Equal(1, saved.Version);
    }

    [Fact]
    public async Task Given_NoToken_When_GettingListings_Then_Returns401()
    {
        var member = NewMember(TestIds.MemberId);
        await SeedAsync(member, NewListing(TestIds.ListingId, sellerId: member.Id));

        var response = await Client.GetAsync($"/api/v1/members/{member.Id}/listings");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        Assert.Equal(1, await QueryDbAsync(db => db.Listings.CountAsync()));
    }

    [Fact]
    public async Task Given_TokenForMemberThatNoLongerExists_When_GettingListings_Then_Returns404()
    {
        await SeedAsync(NewMember(TestIds.MemberId));
        var deletedMemberId = TestIds.UnknownId;
        AuthenticateAs(deletedMemberId);

        var response = await Client.GetAsync($"/api/v1/members/{deletedMemberId}/listings");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Member {deletedMemberId} was not found.");

        Assert.Equal(TestIds.MemberId, (await QueryDbAsync(db => db.Members.SingleAsync())).Id);
    }
}
