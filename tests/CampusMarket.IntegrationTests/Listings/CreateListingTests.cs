using System.Net;
using System.Net.Http.Json;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Listings.CreateListing;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Listings;

public sealed class CreateListingTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_ExistingSeller_When_CreatingListing_Then_Returns201AndDraftListingIsStored()
    {
        var seller = Member.Create("Ana Pop", Email.Create("ana.pop@uaic.ro"), "password-hash", Factory.Clock.GetUtcNow(), TestIds.SellerId);
        await SeedAsync(seller);
        var request = new CreateListingRequest(
            "Calculus I", "Barely used", ListingCategory.Textbook, ItemCondition.Good, 45m, null);

        AuthenticateAs(seller.Id);

        var response = await Client.PostAsJsonAsync("/api/v1/listings", request, Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadBodyAsync<CreateListingResponse>(response);
        Assert.Equal($"/api/v1/listings/{body.Id}", response.Headers.Location!.OriginalString);
        Assert.NotEqual(Guid.Empty, body.Id);
        Assert.Equal(seller.Id, body.SellerId);
        Assert.Equal("Calculus I", body.Title);
        Assert.Equal("Barely used", body.Description);
        Assert.Equal(ListingCategory.Textbook, body.Category);
        Assert.Equal(ItemCondition.Good, body.Condition);
        Assert.Equal(45m, body.Price);
        Assert.Equal("RON", body.Currency);
        Assert.Equal(ListingStatus.Draft, body.Status);
        Assert.Equal(1, body.Version);
        Assert.Equal(Factory.Clock.GetUtcNow(), body.CreatedAt);

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(body.Id, saved.Id);
        Assert.Equal(seller.Id, saved.SellerId);
        Assert.Equal("Calculus I", saved.Title);
        Assert.Equal("Barely used", saved.Description);
        Assert.Equal(ListingCategory.Textbook, saved.Category);
        Assert.Equal(ItemCondition.Good, saved.Condition);
        Assert.Equal(Money.Create(45m, "RON"), saved.AskingPrice);
        Assert.Equal(ListingStatus.Draft, saved.Status);
        Assert.Equal(1, saved.Version);
        Assert.Equal(Factory.Clock.GetUtcNow(), saved.CreatedAt);
    }

    [Fact]
    public async Task Given_UnknownSeller_When_CreatingListing_Then_Returns400AndNoListingIsStored()
    {
        var unknownSellerId = TestIds.UnknownId;
        var request = new CreateListingRequest(
            "Calculus I", "Barely used", ListingCategory.Textbook, ItemCondition.Good, 45m, null);

        AuthenticateAs(unknownSellerId);

        var response = await Client.PostAsJsonAsync("/api/v1/listings", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request",
            $"Seller {unknownSellerId} does not exist.");

        Assert.Equal(0, await QueryDbAsync(db => db.Listings.CountAsync()));
    }
}
