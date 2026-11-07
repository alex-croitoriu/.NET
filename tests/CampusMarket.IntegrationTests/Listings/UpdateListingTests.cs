using System.Net;
using System.Net.Http.Json;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.UpdateListing;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Listings;

public sealed class UpdateListingTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_DraftListing_When_Updating_Then_Returns200AndNewValuesAreStored()
    {
        var listing = NewListing();
        await SeedAsync(listing);
        var request = new UpdateListingRequest(
            "Calculus II", "Some notes inside", ListingCategory.ProblemSet, ItemCondition.Worn, 30.5m, "EUR");

        AuthenticateAs(TestIds.SellerId);

        var response = await Client.PutAsJsonAsync($"/api/v1/listings/{listing.Id}", request, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<UpdateListingResponse>(response);
        Assert.Equal(listing.Id, body.Id);
        Assert.Equal(listing.SellerId, body.SellerId);
        Assert.Equal("Calculus II", body.Title);
        Assert.Equal("Some notes inside", body.Description);
        Assert.Equal(ListingCategory.ProblemSet, body.Category);
        Assert.Equal(ItemCondition.Worn, body.Condition);
        Assert.Equal(30.5m, body.Price);
        Assert.Equal("EUR", body.Currency);
        Assert.Equal(ListingStatus.Draft, body.Status);
        Assert.Equal(2, body.Version);
        Assert.Equal(Factory.Clock.GetUtcNow(), body.CreatedAt);

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal("Calculus II", saved.Title);
        Assert.Equal("Some notes inside", saved.Description);
        Assert.Equal(ListingCategory.ProblemSet, saved.Category);
        Assert.Equal(ItemCondition.Worn, saved.Condition);
        Assert.Equal(Money.Create(30.5m, "EUR"), saved.AskingPrice);
        Assert.Equal(ListingStatus.Draft, saved.Status);
        Assert.Equal(2, saved.Version);
    }

    [Fact]
    public async Task Given_ZeroPrice_When_Updating_Then_Returns400AndOldValuesAreKept()
    {
        var listing = NewListing();
        await SeedAsync(listing);
        var request = new UpdateListingRequest(
            "Calculus II", "Some notes inside", ListingCategory.ProblemSet, ItemCondition.Worn, 0m, null);

        AuthenticateAs(TestIds.SellerId);

        var response = await Client.PutAsJsonAsync($"/api/v1/listings/{listing.Id}", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "Price must be greater than zero.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal("Calculus I", saved.Title);
        Assert.Equal("Barely used", saved.Description);
        Assert.Equal(ListingCategory.Textbook, saved.Category);
        Assert.Equal(ItemCondition.Good, saved.Condition);
        Assert.Equal(Money.Create(45m), saved.AskingPrice);
        Assert.Equal(1, saved.Version);
    }

    [Fact]
    public async Task Given_DraftListing_When_NonSellerUpdates_Then_Returns403AndOldValuesAreKept()
    {
        var listing = NewListing();
        await SeedAsync(listing);
        var request = new UpdateListingRequest(
            "Calculus II", "Some notes inside", ListingCategory.ProblemSet, ItemCondition.Worn, 30.5m, "EUR");
        AuthenticateAs(TestIds.BuyerId);

        var response = await Client.PutAsJsonAsync($"/api/v1/listings/{listing.Id}", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "Forbidden", "Only the seller can update this listing.");

        await AssertOriginalValuesKeptAsync(ListingStatus.Draft, 1);
    }

    [Fact]
    public async Task Given_UnknownListing_When_Updating_Then_Returns404AndDatabaseIsUnchanged()
    {
        var listing = NewListing();
        await SeedAsync(listing);
        var unknownId = TestIds.UnknownId;
        var request = new UpdateListingRequest(
            "Calculus II", "Some notes inside", ListingCategory.ProblemSet, ItemCondition.Worn, 30.5m, "EUR");
        AuthenticateAs(TestIds.SellerId);

        var response = await Client.PutAsJsonAsync($"/api/v1/listings/{unknownId}", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Listing {unknownId} was not found.");

        await AssertOriginalValuesKeptAsync(ListingStatus.Draft, 1);
    }

    [Fact]
    public async Task Given_ReservedListing_When_SellerUpdates_Then_Returns400AndOldValuesAreKept()
    {
        var listing = NewListing();
        listing.Publish();
        listing.Reserve(TestIds.BuyerId, 0, Factory.Clock.GetUtcNow());
        await SeedAsync(listing);
        var request = new UpdateListingRequest(
            "Calculus II", "Some notes inside", ListingCategory.ProblemSet, ItemCondition.Worn, 30.5m, "EUR");
        AuthenticateAs(TestIds.SellerId);

        var response = await Client.PutAsJsonAsync($"/api/v1/listings/{listing.Id}", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "A Reserved listing cannot be edited.");

        await AssertOriginalValuesKeptAsync(ListingStatus.Reserved, 3);
    }

    private async Task AssertOriginalValuesKeptAsync(ListingStatus status, int version)
    {
        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal("Calculus I", saved.Title);
        Assert.Equal("Barely used", saved.Description);
        Assert.Equal(ListingCategory.Textbook, saved.Category);
        Assert.Equal(ItemCondition.Good, saved.Condition);
        Assert.Equal(Money.Create(45m), saved.AskingPrice);
        Assert.Equal(status, saved.Status);
        Assert.Equal(version, saved.Version);
    }

    private Listing NewListing() => Listing.Create(
        TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook, ItemCondition.Good,
        Money.Create(45m), Factory.Clock.GetUtcNow(), TestIds.ListingId);
}
