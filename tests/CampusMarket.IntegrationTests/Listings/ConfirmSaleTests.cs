using System.Net;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Listings.ConfirmSale;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Listings;

public sealed class ConfirmSaleTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_ReservedListing_When_SellerConfirmsSale_Then_Returns200AndListingIsSold()
    {
        var listing = NewReservedListing(out var reservation);
        await SeedAsync(listing);
        AuthenticateAs(TestIds.SellerId);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/confirm-sale", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<ConfirmSaleResponse>(response);
        Assert.Equal(new ConfirmSaleResponse(listing.Id, ListingStatus.Sold, 4), body);

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Sold, saved.Status);
        Assert.Equal(4, saved.Version);
        var savedReservation = Assert.Single(saved.Reservations);
        Assert.Equal(reservation.Id, savedReservation.Id);
        Assert.Equal(ReservationStatus.Confirmed, savedReservation.Status);
    }

    [Fact]
    public async Task Given_ReservedListing_When_NonSellerConfirmsSale_Then_Returns403AndListingIsUnchanged()
    {
        var listing = NewReservedListing(out var reservation);
        await SeedAsync(listing);
        AuthenticateAs(TestIds.BuyerId);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/confirm-sale", null);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "Forbidden", "Only the seller can confirm the sale.");

        await AssertStillReservedAsync(reservation.Id);
    }

    [Fact]
    public async Task Given_ActiveListing_When_SellerConfirmsSale_Then_Returns409AndListingIsUnchanged()
    {
        var listing = NewListing();
        listing.Publish();
        await SeedAsync(listing);
        AuthenticateAs(TestIds.SellerId);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/confirm-sale", null);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict",
            "Only a reserved listing can be sold (current status: Active).");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Active, saved.Status);
        Assert.Equal(2, saved.Version);
        Assert.Empty(saved.Reservations);
    }

    [Fact]
    public async Task Given_ReservationExpired_When_SellerConfirmsSale_Then_Returns409AndDatabaseIsUnchanged()
    {
        var listing = NewReservedListing(out var reservation);
        await SeedAsync(listing);
        Factory.Clock.Advance(Reservation.Lifetime);
        AuthenticateAs(TestIds.SellerId);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/confirm-sale", null);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict",
            "Only a reserved listing can be sold (current status: Active).");

        await AssertStillReservedAsync(reservation.Id);
    }

    [Fact]
    public async Task Given_UnknownListing_When_ConfirmingSale_Then_Returns404AndDatabaseIsUnchanged()
    {
        var listing = NewReservedListing(out var reservation);
        await SeedAsync(listing);
        var unknownId = TestIds.UnknownId;
        AuthenticateAs(TestIds.SellerId);

        var response = await Client.PostAsync($"/api/v1/listings/{unknownId}/confirm-sale", null);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Listing {unknownId} was not found.");

        await AssertStillReservedAsync(reservation.Id);
    }

    private async Task AssertStillReservedAsync(Guid reservationId)
    {
        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Reserved, saved.Status);
        Assert.Equal(3, saved.Version);
        var savedReservation = Assert.Single(saved.Reservations);
        Assert.Equal(reservationId, savedReservation.Id);
        Assert.Equal(ReservationStatus.Active, savedReservation.Status);
    }

    private Listing NewReservedListing(out Reservation reservation)
    {
        var listing = NewListing();
        listing.Publish();
        reservation = listing.Reserve(TestIds.BuyerId, 0, Factory.Clock.GetUtcNow());
        return listing;
    }

    private Listing NewListing() => Listing.Create(
        TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook, ItemCondition.Good,
        Money.Create(45m), Factory.Clock.GetUtcNow(), TestIds.ListingId);
}
