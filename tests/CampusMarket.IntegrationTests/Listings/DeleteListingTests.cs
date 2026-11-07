using System.Net;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Listings;

public sealed class DeleteListingTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_DraftListing_When_Deleting_Then_Returns204AndListingIsGone()
    {
        var listing = NewListing();
        await SeedAsync(listing);

        AuthenticateAs(TestIds.SellerId);

        var response = await Client.DeleteAsync($"/api/v1/listings/{listing.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        Assert.Empty(await response.Content.ReadAsByteArrayAsync());

        Assert.Equal(0, await QueryDbAsync(db => db.Listings.CountAsync()));
    }

    [Fact]
    public async Task Given_ReservedListing_When_Deleting_Then_Returns409AndListingIsKept()
    {
        var listing = NewListing();
        listing.Publish();
        var reservation = listing.Reserve(TestIds.BuyerId, 0, Factory.Clock.GetUtcNow());
        await SeedAsync(listing);

        AuthenticateAs(TestIds.SellerId);

        var response = await Client.DeleteAsync($"/api/v1/listings/{listing.Id}");

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict", "A Reserved listing cannot be deleted.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Reserved, saved.Status);
        Assert.Equal(3, saved.Version);
        var savedReservation = Assert.Single(saved.Reservations);
        Assert.Equal(reservation.Id, savedReservation.Id);
        Assert.Equal(ReservationStatus.Active, savedReservation.Status);
    }

    [Fact]
    public async Task Given_DraftListing_When_NonSellerDeletes_Then_Returns403AndListingIsKept()
    {
        var listing = NewListing();
        await SeedAsync(listing);
        AuthenticateAs(TestIds.BuyerId);

        var response = await Client.DeleteAsync($"/api/v1/listings/{listing.Id}");

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "Forbidden", "Only the seller can delete this listing.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(listing.Id, saved.Id);
        Assert.Equal(ListingStatus.Draft, saved.Status);
        Assert.Equal(1, saved.Version);
    }

    [Fact]
    public async Task Given_UnknownListing_When_Deleting_Then_Returns404AndDatabaseIsUnchanged()
    {
        var listing = NewListing();
        await SeedAsync(listing);
        var unknownId = TestIds.UnknownId;
        AuthenticateAs(TestIds.SellerId);

        var response = await Client.DeleteAsync($"/api/v1/listings/{unknownId}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Listing {unknownId} was not found.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(listing.Id, saved.Id);
        Assert.Equal(1, saved.Version);
    }

    private Listing NewListing() => Listing.Create(
        TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook, ItemCondition.Good,
        Money.Create(45m), Factory.Clock.GetUtcNow(), TestIds.ListingId);
}
