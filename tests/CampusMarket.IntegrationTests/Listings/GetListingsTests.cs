using System.Net;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.GetListings;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Listings;

public sealed class GetListingsTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_ListingsInTwoCategories_When_FilteringByCategory_Then_Returns200WithMatchingPublishedListingsOnly()
    {
        var draft = NewListing(TestIds.ListingId, "Calculus I", ListingCategory.Textbook, 45m);
        Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var laptop = NewListing(TestIds.SecondListingId, "ThinkPad X1", ListingCategory.Laptop, 1500m);
        Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var physics = NewListing(TestIds.ThirdListingId, "Physics II", ListingCategory.Textbook, 30m);
        physics.Publish();
        await SeedAsync(draft, laptop, physics);

        // No token: an anonymous visitor must not see the Textbook draft.
        var response = await Client.GetAsync("/api/v1/listings?category=Textbook&page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<GetListingsResponse>(response);
        Assert.Equal(1, body.Page);
        Assert.Equal(10, body.PageSize);
        Assert.Equal(1, body.TotalCount);
        Assert.Equal(
            new[]
            {
                new ListingSummary(physics.Id, TestIds.SellerId, "Physics II", ListingCategory.Textbook, ItemCondition.Good, 30m, "RON", ListingStatus.Active, null)
            },
            body.Items);

        Assert.Equal(3, await QueryDbAsync(db => db.Listings.CountAsync()));
    }

    [Fact]
    public async Task Given_DraftAndPublishedListings_When_GettingNewestActive_Then_Returns200WithPublishedListingsNewestFirst()
    {
        var calculus = NewListing(TestIds.ListingId, "Calculus I", ListingCategory.Textbook, 45m);
        calculus.Publish();
        Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var draft = NewListing(TestIds.SecondListingId, "Physics II", ListingCategory.Textbook, 30m);
        Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var laptop = NewListing(TestIds.ThirdListingId, "ThinkPad X1", ListingCategory.Laptop, 1500m);
        laptop.Publish();
        await SeedAsync(calculus, draft, laptop);

        var response = await Client.GetAsync("/api/v1/listings?status=Active&sort=Newest&pageSize=6");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<GetListingsResponse>(response);
        Assert.Equal(2, body.TotalCount);
        Assert.Equal(new[] { laptop.Id, calculus.Id }, body.Items.Select(i => i.Id));
        Assert.All(body.Items, item => Assert.Equal(ListingStatus.Active, item.Status));

        Assert.Equal(3, await QueryDbAsync(db => db.Listings.CountAsync()));
    }

    [Fact]
    public async Task Given_MinPriceAboveMaxPrice_When_GettingListings_Then_Returns400AndDatabaseIsUnchanged()
    {
        await SeedAsync(NewListing(TestIds.ListingId, "Calculus I", ListingCategory.Textbook, 45m));

        var response = await Client.GetAsync("/api/v1/listings?minPrice=100&maxPrice=10");

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request",
            "minPrice cannot be greater than maxPrice.");

        Assert.Equal(1, await QueryDbAsync(db => db.Listings.CountAsync()));
    }

    [Fact]
    public async Task Given_ListingsWithDiacritics_When_SearchingWithoutThem_Then_Returns200WithMatchesOnly()
    {
        var match = NewListing(TestIds.ListingId, "Cărți de Matematică");
        match.Publish();
        var other = NewListing(TestIds.SecondListingId, "ThinkPad X1", ListingCategory.Laptop);
        other.Publish();
        await SeedAsync(match, other);

        var response = await Client.GetAsync("/api/v1/listings?search=CARTI%20matematica");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync<GetListingsResponse>(response);
        Assert.Equal(1, body.TotalCount);
        Assert.Equal(match.Id, Assert.Single(body.Items).Id);
    }

    [Fact]
    public async Task Given_SearchOverTheLimit_When_GettingListings_Then_Returns400()
    {
        var response = await Client.GetAsync($"/api/v1/listings?search={new string('a', 101)}");

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "search must be at most 100 characters.");
    }

    [Fact]
    public async Task Given_SellerSignedIn_When_GettingListings_Then_TheirOwnDraftsAreStillNotListed()
    {
        await SeedAsync(NewListing());
        AuthenticateAs(TestIds.SellerId);

        var body = await ReadBodyAsync<GetListingsResponse>(await Client.GetAsync("/api/v1/listings"));

        Assert.Empty(body.Items);
        Assert.Equal(0, body.TotalCount);
    }

    [Fact]
    public async Task Given_DraftStatusFilter_When_GettingListings_Then_Returns400()
    {
        await SeedAsync(NewListing());

        var response = await Client.GetAsync("/api/v1/listings?status=Draft");

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request",
            "Drafts are not listed publicly. A seller sees their own drafts at GET /api/v1/members/{id}/listings.");
    }
}
