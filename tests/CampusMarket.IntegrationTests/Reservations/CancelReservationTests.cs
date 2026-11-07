using System.Net;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Reservations;

public sealed class CancelReservationTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_ActiveReservation_When_BuyerCancels_Then_Returns204AndListingIsActiveAgain()
    {
        var listing = NewReservedListing(out var reservation);
        await SeedAsync(listing);
        AuthenticateAs(TestIds.BuyerId);

        var response = await Client.DeleteAsync($"/api/v1/reservations/{reservation.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Active, saved.Status);
        Assert.Equal(4, saved.Version);
        var savedReservation = Assert.Single(saved.Reservations);
        Assert.Equal(reservation.Id, savedReservation.Id);
        Assert.Equal(ReservationStatus.Cancelled, savedReservation.Status);
    }

    [Fact]
    public async Task Given_ActiveReservation_When_AnotherMemberCancels_Then_Returns403AndReservationIsKept()
    {
        var listing = NewReservedListing(out var reservation);
        await SeedAsync(listing);
        AuthenticateAs(TestIds.MemberId);

        var response = await Client.DeleteAsync($"/api/v1/reservations/{reservation.Id}");

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "Forbidden",
            "Only the buyer who made the reservation can cancel it.");

        await AssertStoredAsync(ListingStatus.Reserved, 3, reservation.Id, ReservationStatus.Active);
    }

    [Fact]
    public async Task Given_CancelledReservation_When_BuyerCancelsAgain_Then_Returns409AndDatabaseIsUnchanged()
    {
        var listing = NewReservedListing(out var reservation);
        listing.CancelReservation(reservation.Id, Factory.Clock.GetUtcNow());
        await SeedAsync(listing);
        AuthenticateAs(TestIds.BuyerId);

        var response = await Client.DeleteAsync($"/api/v1/reservations/{reservation.Id}");

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict",
            "A Cancelled reservation cannot become Cancelled.");

        await AssertStoredAsync(ListingStatus.Active, 4, reservation.Id, ReservationStatus.Cancelled);
    }

    [Fact]
    public async Task Given_ExpiredReservation_When_BuyerCancels_Then_Returns409AndDatabaseIsUnchanged()
    {
        var listing = NewReservedListing(out var reservation);
        await SeedAsync(listing);
        Factory.Clock.Advance(Reservation.Lifetime);
        AuthenticateAs(TestIds.BuyerId);

        var response = await Client.DeleteAsync($"/api/v1/reservations/{reservation.Id}");

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict",
            "A Expired reservation cannot become Cancelled.");

        await AssertStoredAsync(ListingStatus.Reserved, 3, reservation.Id, ReservationStatus.Active);
    }

    [Fact]
    public async Task Given_UnknownReservation_When_Cancelling_Then_Returns404AndDatabaseIsUnchanged()
    {
        var listing = NewReservedListing(out var reservation);
        await SeedAsync(listing);
        var unknownId = TestIds.UnknownId;
        AuthenticateAs(TestIds.BuyerId);

        var response = await Client.DeleteAsync($"/api/v1/reservations/{unknownId}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Reservation {unknownId} was not found.");

        await AssertStoredAsync(ListingStatus.Reserved, 3, reservation.Id, ReservationStatus.Active);
    }

    private async Task AssertStoredAsync(
        ListingStatus listingStatus, int version, Guid reservationId, ReservationStatus reservationStatus)
    {
        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(listingStatus, saved.Status);
        Assert.Equal(version, saved.Version);
        var savedReservation = Assert.Single(saved.Reservations);
        Assert.Equal(reservationId, savedReservation.Id);
        Assert.Equal(reservationStatus, savedReservation.Status);
    }

    private Listing NewReservedListing(out Reservation reservation)
    {
        var listing = Listing.Create(
            TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook, ItemCondition.Good,
            Money.Create(45m), Factory.Clock.GetUtcNow(), TestIds.ListingId);
        listing.Publish();
        reservation = listing.Reserve(TestIds.BuyerId, 0, Factory.Clock.GetUtcNow());
        return listing;
    }
}
