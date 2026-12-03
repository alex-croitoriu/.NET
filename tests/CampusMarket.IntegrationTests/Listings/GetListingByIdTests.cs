using System.Net;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Listings.GetListingById;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Listings;

public sealed class GetListingByIdTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_ReservedListing_When_GettingById_Then_Returns200WithSeededValuesAndReservation()
    {
        var listing = NewListing();
        listing.Publish();
        var buyerId = TestIds.BuyerId;
        var reservation = Reserve(listing, buyerId);
        await SeedAsync(listing);

        var response = await Client.GetAsync($"/api/v1/listings/{listing.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<GetListingByIdResponse>(response);
        Assert.Equal(listing.Id, body.Id);
        Assert.Equal(listing.SellerId, body.SellerId);
        Assert.Equal("Calculus I", body.Title);
        Assert.Equal("Barely used", body.Description);
        Assert.Equal(ListingCategory.Textbook, body.Category);
        Assert.Equal(ItemCondition.Good, body.Condition);
        Assert.Equal(45m, body.Price);
        Assert.Equal("RON", body.Currency);
        Assert.Equal(ListingStatus.Reserved, body.Status);
        Assert.Equal(3, body.Version);
        Assert.Equal(Factory.Clock.GetUtcNow(), body.CreatedAt);
        var bodyReservation = Assert.Single(body.Reservations);
        Assert.Equal(
            new ReservationResponse(
                reservation.Id, buyerId, ReservationStatus.Active,
                Factory.Clock.GetUtcNow(), Factory.Clock.GetUtcNow() + Reservation.Lifetime),
            bodyReservation);

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Reserved, saved.Status);
        Assert.Equal(3, saved.Version);
        Assert.Equal(reservation.Id, Assert.Single(saved.Reservations).Id);
    }

    [Fact]
    public async Task Given_SoldListingWithPurchaseDetails_When_GettingById_Then_Returns200WithPurchaseAndSaleDetails()
    {
        var listing = Listing.Create(TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook,
            ItemCondition.Good, Price(45m), Factory.Clock.GetUtcNow(), TestIds.ListingId,
            Price(120m), new DateOnly(2025, 9, 1)).Value;
        listing.Publish();
        Reserve(listing, TestIds.BuyerId);
        listing.ConfirmSale(TestIds.SellerId, Factory.Clock.GetUtcNow());
        await SeedAsync(listing);

        var response = await Client.GetAsync($"/api/v1/listings/{listing.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<GetListingByIdResponse>(response);
        Assert.Equal(ListingStatus.Sold, body.Status);
        Assert.Equal(120m, body.OriginalPrice);
        Assert.Equal(new DateOnly(2025, 9, 1), body.PurchasedOn);
        Assert.Equal(45m, body.SoldPrice);
        Assert.Equal(Factory.Clock.GetUtcNow(), body.SoldAt);

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Sold, saved.Status);
        Assert.Equal(4, saved.Version);
    }

    [Fact]
    public async Task Given_UnknownId_When_GettingById_Then_Returns404AndDatabaseIsUnchanged()
    {
        var listing = NewListing();
        await SeedAsync(listing);
        var unknownId = TestIds.UnknownId;

        var response = await Client.GetAsync($"/api/v1/listings/{unknownId}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Listing {unknownId} was not found.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(listing.Id, saved.Id);
        Assert.Equal(1, saved.Version);
    }

    [Fact]
    public async Task Given_DraftListing_When_AnonymousVisitorGetsIt_Then_Returns404LikeAMissingListing()
    {
        var listing = NewListing();
        await SeedAsync(listing);

        var response = await Client.GetAsync($"/api/v1/listings/{listing.Id}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Listing {listing.Id} was not found.");
    }

    [Fact]
    public async Task Given_DraftListing_When_AnotherMemberGetsIt_Then_Returns404()
    {
        var listing = NewListing();
        await SeedAsync(listing);
        AuthenticateAs(TestIds.BuyerId);

        var response = await Client.GetAsync($"/api/v1/listings/{listing.Id}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Listing {listing.Id} was not found.");
    }

    [Fact]
    public async Task Given_DraftListing_When_ItsSellerGetsItWithToken_Then_Returns200()
    {
        var listing = NewListing();
        await SeedAsync(listing);
        AuthenticateAs(TestIds.SellerId);

        var response = await Client.GetAsync($"/api/v1/listings/{listing.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync<GetListingByIdResponse>(response);
        Assert.Equal(ListingStatus.Draft, body.Status);
    }

    [Fact]
    public async Task Given_DraftListing_When_ItsSellerTokenHasExpired_Then_Returns404()
    {
        var listing = NewListing();
        await SeedAsync(listing);
        AuthenticateAs(TestIds.SellerId);
        Factory.Clock.Advance(TimeSpan.FromMinutes(60));

        var response = await Client.GetAsync($"/api/v1/listings/{listing.Id}");

        // An anonymous route does not challenge a bad token; the caller just counts as anonymous.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
