using System.Net;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Members.GetMyReservations;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Members;

public sealed class GetMyReservationsTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_ActiveCancelledAndLapsedReservations_When_GettingOwnReservations_Then_Returns200WithOnlyOwnNewestExpiryFirst()
    {
        var member = NewMember(TestIds.MemberId, "Ana Pop", "ana.pop@uaic.ro");
        var start = Factory.Clock.GetUtcNow();

        var lapsedListing = NewPublishedListing(TestIds.ListingId, "Calculus I");
        var lapsed = lapsedListing.Reserve(member.Id, 0, Factory.Clock.GetUtcNow());

        Factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var cancelledListing = NewPublishedListing(TestIds.SecondListingId, "Physics II");
        var cancelled = cancelledListing.Reserve(member.Id, 1, Factory.Clock.GetUtcNow());
        cancelledListing.CancelReservation(cancelled.Id, Factory.Clock.GetUtcNow());

        Factory.Clock.SetUtcNow(start + TimeSpan.FromHours(47));
        var activeListing = NewPublishedListing(TestIds.ThirdListingId, "Linear Algebra");
        var active = activeListing.Reserve(member.Id, 1, Factory.Clock.GetUtcNow());
        var otherBuyersListing = NewPublishedListing(Guid.NewGuid(), "Chemistry");
        otherBuyersListing.Reserve(TestIds.BuyerId, 0, Factory.Clock.GetUtcNow());

        await SeedAsync(member, lapsedListing, cancelledListing, activeListing, otherBuyersListing);
        Factory.Clock.SetUtcNow(start + Reservation.Lifetime + TimeSpan.FromMinutes(2));
        AuthenticateAs(member.Id);

        var response = await Client.GetAsync($"/api/v1/members/{member.Id}/reservations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<GetMyReservationsResponse>(response);
        Assert.Equal(
            new[]
            {
                new MyReservationItem(active.Id, activeListing.Id, "Linear Algebra", ReservationStatus.Active, active.ExpiresAt),
                new MyReservationItem(cancelled.Id, cancelledListing.Id, "Physics II", ReservationStatus.Cancelled, cancelled.ExpiresAt),
                new MyReservationItem(lapsed.Id, lapsedListing.Id, "Calculus I", ReservationStatus.Expired, lapsed.ExpiresAt)
            },
            body.Items);

        Assert.Equal(4, await QueryDbAsync(db => db.Listings.CountAsync()));
        var savedLapsed = await QueryDbAsync(db => db.Listings.SingleAsync(l => l.Id == lapsedListing.Id));
        Assert.Equal(ListingStatus.Reserved, savedLapsed.Status);
        Assert.Equal(ReservationStatus.Active, Assert.Single(savedLapsed.Reservations).Status);
    }

    [Fact]
    public async Task Given_MemberWithoutReservations_When_GettingOwnReservations_Then_Returns200WithEmptyList()
    {
        var member = NewMember(TestIds.MemberId, "Ana Pop", "ana.pop@uaic.ro");
        var otherBuyersListing = NewPublishedListing(TestIds.ListingId, "Calculus I");
        otherBuyersListing.Reserve(TestIds.BuyerId, 0, Factory.Clock.GetUtcNow());
        await SeedAsync(member, otherBuyersListing);
        AuthenticateAs(member.Id);

        var response = await Client.GetAsync($"/api/v1/members/{member.Id}/reservations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<GetMyReservationsResponse>(response);
        Assert.Empty(body.Items);

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(TestIds.BuyerId, Assert.Single(saved.Reservations).BuyerId);
    }

    [Fact]
    public async Task Given_AnotherMembersId_When_GettingReservations_Then_Returns403()
    {
        var member = NewMember(TestIds.MemberId, "Ana Pop", "ana.pop@uaic.ro");
        var other = NewMember(TestIds.BuyerId, "Ion Rusu", "ion.rusu@uaic.ro");
        var listing = NewPublishedListing(TestIds.ListingId, "Calculus I");
        listing.Reserve(other.Id, 0, Factory.Clock.GetUtcNow());
        await SeedAsync(member, other, listing);
        AuthenticateAs(member.Id);

        var response = await Client.GetAsync($"/api/v1/members/{other.Id}/reservations");

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "Forbidden", "You can only view your own reservations.");

        Assert.Equal(2, await QueryDbAsync(db => db.Members.CountAsync()));
        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ReservationStatus.Active, Assert.Single(saved.Reservations).Status);
    }

    [Fact]
    public async Task Given_TokenForMemberThatNoLongerExists_When_GettingOwnReservations_Then_Returns404()
    {
        await SeedAsync(NewMember(TestIds.MemberId, "Ana Pop", "ana.pop@uaic.ro"));
        var deletedMemberId = TestIds.UnknownId;
        AuthenticateAs(deletedMemberId);

        var response = await Client.GetAsync($"/api/v1/members/{deletedMemberId}/reservations");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Member {deletedMemberId} was not found.");

        Assert.Equal(TestIds.MemberId, (await QueryDbAsync(db => db.Members.SingleAsync())).Id);
    }

    private Member NewMember(Guid id, string displayName, string email) =>
        Member.Create(displayName, Email.Create(email), "password-hash", Factory.Clock.GetUtcNow(), id);

    private Listing NewPublishedListing(Guid id, string title)
    {
        var listing = Listing.Create(
            TestIds.SellerId, title, "Barely used", ListingCategory.Textbook, ItemCondition.Good,
            Money.Create(45m), Factory.Clock.GetUtcNow(), id);
        listing.Publish();
        return listing;
    }
}
