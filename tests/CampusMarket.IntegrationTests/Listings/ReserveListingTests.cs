using System.Net;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Listings.ReserveListing;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Listings;

public sealed class ReserveListingTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_ActiveListing_When_AnotherMemberReserves_Then_Returns201AndListingIsReserved()
    {
        var buyer = NewMember(TestIds.BuyerId, "Ion Rusu", "ion.rusu@uaic.ro");
        var listing = NewListing(TestIds.ListingId);
        listing.Publish();
        await SeedAsync(buyer, listing);
        AuthenticateAs(buyer.Id);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/reservations", null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/v1/listings/{listing.Id}", response.Headers.Location!.OriginalString);

        var body = await ReadBodyAsync<ReserveListingResponse>(response);
        Assert.NotEqual(Guid.Empty, body.Id);
        Assert.Equal(listing.Id, body.ListingId);
        Assert.Equal(buyer.Id, body.BuyerId);
        Assert.Equal(ReservationStatus.Active, body.Status);
        Assert.Equal(Factory.Clock.GetUtcNow(), body.CreatedAt);
        Assert.Equal(Factory.Clock.GetUtcNow() + Reservation.Lifetime, body.ExpiresAt);

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Reserved, saved.Status);
        Assert.Equal(3, saved.Version);
        var reservation = Assert.Single(saved.Reservations);
        Assert.Equal(body.Id, reservation.Id);
        Assert.Equal(buyer.Id, reservation.BuyerId);
        Assert.Equal(ReservationStatus.Active, reservation.Status);
        Assert.Equal(Factory.Clock.GetUtcNow() + Reservation.Lifetime, reservation.ExpiresAt);
    }

    [Fact]
    public async Task Given_ActiveListing_When_SellerReservesOwnListing_Then_Returns409AndListingIsUnchanged()
    {
        var seller = NewMember(TestIds.SellerId, "Ana Pop", "ana.pop@uaic.ro");
        var listing = NewListing(TestIds.ListingId);
        listing.Publish();
        await SeedAsync(seller, listing);
        AuthenticateAs(seller.Id);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/reservations", null);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict", "Sellers cannot reserve their own listing.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Active, saved.Status);
        Assert.Equal(2, saved.Version);
        Assert.Empty(saved.Reservations);
    }

    [Fact]
    public async Task Given_ReservedListing_When_AnotherMemberReserves_Then_Returns409AndFirstReservationIsKept()
    {
        var buyer = NewMember(TestIds.BuyerId, "Ion Rusu", "ion.rusu@uaic.ro");
        var listing = NewListing(TestIds.ListingId);
        listing.Publish();
        var firstReservation = listing.Reserve(TestIds.MemberId, 0, Factory.Clock.GetUtcNow());
        await SeedAsync(buyer, listing);
        AuthenticateAs(buyer.Id);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/reservations", null);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict", "This listing is already reserved.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Reserved, saved.Status);
        Assert.Equal(3, saved.Version);
        var reservation = Assert.Single(saved.Reservations);
        Assert.Equal(firstReservation.Id, reservation.Id);
        Assert.Equal(TestIds.MemberId, reservation.BuyerId);
    }

    [Fact]
    public async Task Given_DraftListing_When_Reserving_Then_Returns409AndListingIsUnchanged()
    {
        var buyer = NewMember(TestIds.BuyerId, "Ion Rusu", "ion.rusu@uaic.ro");
        var listing = NewListing(TestIds.ListingId);
        await SeedAsync(buyer, listing);
        AuthenticateAs(buyer.Id);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/reservations", null);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict", "Only published listings can be reserved.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Draft, saved.Status);
        Assert.Equal(1, saved.Version);
        Assert.Empty(saved.Reservations);
    }

    [Fact]
    public async Task Given_BuyerHoldingThreeActiveReservations_When_ReservingAFourth_Then_Returns409AndListingIsUnchanged()
    {
        var buyer = NewMember(TestIds.BuyerId, "Ion Rusu", "ion.rusu@uaic.ro");
        var firstHeld = NewReservedListing(TestIds.SecondListingId, buyer.Id);
        var secondHeld = NewReservedListing(TestIds.ThirdListingId, buyer.Id);
        var thirdHeld = NewReservedListing(TestIds.FourthListingId, buyer.Id);
        var target = NewListing(TestIds.ListingId);
        target.Publish();
        await SeedAsync(buyer, target, firstHeld, secondHeld, thirdHeld);
        AuthenticateAs(buyer.Id);

        var response = await Client.PostAsync($"/api/v1/listings/{target.Id}/reservations", null);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict", "A buyer can hold at most 3 active reservations.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync(l => l.Id == TestIds.ListingId));
        Assert.Equal(ListingStatus.Active, saved.Status);
        Assert.Equal(2, saved.Version);
        Assert.Empty(saved.Reservations);
        Assert.Equal(3, await QueryDbAsync(db => db.Listings.CountAsync(l => l.Status == ListingStatus.Reserved)));
    }

    [Fact]
    public async Task Given_PreviousReservationExpired_When_AnotherMemberReserves_Then_Returns201AndOldReservationIsExpired()
    {
        var buyer = NewMember(TestIds.BuyerId, "Ion Rusu", "ion.rusu@uaic.ro");
        var listing = NewListing(TestIds.ListingId);
        listing.Publish();
        var oldReservation = listing.Reserve(TestIds.MemberId, 0, Factory.Clock.GetUtcNow());
        await SeedAsync(buyer, listing);
        Factory.Clock.Advance(Reservation.Lifetime);
        AuthenticateAs(buyer.Id);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/reservations", null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/v1/listings/{listing.Id}", response.Headers.Location!.OriginalString);

        var body = await ReadBodyAsync<ReserveListingResponse>(response);
        Assert.Equal(listing.Id, body.ListingId);
        Assert.Equal(buyer.Id, body.BuyerId);
        Assert.Equal(ReservationStatus.Active, body.Status);
        Assert.Equal(Factory.Clock.GetUtcNow(), body.CreatedAt);
        Assert.Equal(Factory.Clock.GetUtcNow() + Reservation.Lifetime, body.ExpiresAt);

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Reserved, saved.Status);
        Assert.Equal(5, saved.Version);
        Assert.Equal(2, saved.Reservations.Count);
        Assert.Equal(ReservationStatus.Expired, saved.Reservations.Single(r => r.Id == oldReservation.Id).Status);
        Assert.Equal(ReservationStatus.Active, saved.Reservations.Single(r => r.Id == body.Id).Status);
    }

    [Fact]
    public async Task Given_UnknownListing_When_Reserving_Then_Returns404AndNothingIsStored()
    {
        var buyer = NewMember(TestIds.BuyerId, "Ion Rusu", "ion.rusu@uaic.ro");
        await SeedAsync(buyer);
        var unknownId = TestIds.UnknownId;
        AuthenticateAs(buyer.Id);

        var response = await Client.PostAsync($"/api/v1/listings/{unknownId}/reservations", null);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Listing {unknownId} was not found.");

        Assert.Equal(0, await QueryDbAsync(db => db.Listings.CountAsync()));
    }

    [Fact]
    public async Task Given_TokenForMemberThatNoLongerExists_When_Reserving_Then_Returns400AndListingIsUnchanged()
    {
        var listing = NewListing(TestIds.ListingId);
        listing.Publish();
        await SeedAsync(listing);
        var deletedMemberId = TestIds.UnknownId;
        AuthenticateAs(deletedMemberId);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/reservations", null);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", $"Buyer {deletedMemberId} does not exist.");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Active, saved.Status);
        Assert.Equal(2, saved.Version);
        Assert.Empty(saved.Reservations);
    }

    private Member NewMember(Guid id, string displayName, string email) =>
        Member.Create(displayName, Email.Create(email), "password-hash", Factory.Clock.GetUtcNow(), id);

    private Listing NewListing(Guid id) => Listing.Create(
        TestIds.SellerId, "Calculus I", "Barely used", ListingCategory.Textbook, ItemCondition.Good,
        Money.Create(45m), Factory.Clock.GetUtcNow(), id);

    private Listing NewReservedListing(Guid id, Guid buyerId)
    {
        var listing = NewListing(id);
        listing.Publish();
        listing.Reserve(buyerId, 0, Factory.Clock.GetUtcNow());
        return listing;
    }
}
