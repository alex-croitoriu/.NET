using System.Net;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.PublishListing;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Listings;

public sealed class PublishListingTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_DraftListing_When_Publishing_Then_Returns200AndListingIsActive()
    {
        var listing = NewListing();
        await SeedAsync(listing);

        AuthenticateAs(TestIds.SellerId);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/publish", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<PublishListingResponse>(response);
        Assert.Equal(listing.Id, body.Id);
        Assert.Equal(ListingStatus.Active, body.Status);
        Assert.Equal(2, body.Version);

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Active, saved.Status);
        Assert.Equal(2, saved.Version);
    }

    [Fact]
    public async Task Given_PublishedListing_When_Publishing_Then_Returns409AndListingIsUnchanged()
    {
        var listing = NewListing();
        listing.Publish();
        await SeedAsync(listing);

        AuthenticateAs(TestIds.SellerId);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/publish", null);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict",
            "Only a draft listing can be published (current status: Active).");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Active, saved.Status);
        Assert.Equal(2, saved.Version);
    }

    [Fact]
    public async Task Given_DraftListing_When_NonSellerPublishes_Then_Returns403AndListingStaysDraft()
    {
        var listing = NewListing();
        await SeedAsync(listing);
        AuthenticateAs(TestIds.BuyerId);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/publish", null);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "Forbidden", "Only the seller can publish this listing.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Draft, saved.Status);
        Assert.Equal(1, saved.Version);
    }

    [Fact]
    public async Task Given_UnknownListing_When_Publishing_Then_Returns404AndDatabaseIsUnchanged()
    {
        var listing = NewListing();
        await SeedAsync(listing);
        var unknownId = TestIds.UnknownId;
        AuthenticateAs(TestIds.SellerId);

        var response = await Client.PostAsync($"/api/v1/listings/{unknownId}/publish", null);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Listing {unknownId} was not found.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Draft, saved.Status);
        Assert.Equal(1, saved.Version);
    }

    private Listing NewListing() => Listing.Create(
        TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook, ItemCondition.Good,
        Money.Create(45m), Factory.Clock.GetUtcNow(), TestIds.ListingId);
}
