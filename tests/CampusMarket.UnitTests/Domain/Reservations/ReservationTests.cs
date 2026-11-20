using CampusMarket.Domain.Reservations;
using CampusMarket.UnitTests.TestData;

namespace CampusMarket.UnitTests.Domain.Reservations;

public sealed class ReservationTests
{
    private static readonly DateTimeOffset ExpiresAt = new(2026, 1, 17, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Given_ActiveListing_When_Reserving_Then_ReservationHoldsBuyerListingAndTimes()
    {
        var buyerId = TestIds.BuyerId;
        var listing = Build.ActiveListing();

        var reservation = listing.Reserve(buyerId, 0, Build.Now).Value;

        reservation.Id.Should().NotBeEmpty();
        reservation.ListingId.Should().Be(listing.Id);
        reservation.BuyerId.Should().Be(buyerId);
        reservation.CreatedAt.Should().Be(Build.Now);
        reservation.ExpiresAt.Should().Be(ExpiresAt);
        reservation.Status.Should().Be(ReservationStatus.Active);
    }

    [Fact]
    public void Given_ActiveReservation_When_CheckingJustBeforeExpiry_Then_IsActive()
    {
        var reservation = Build.ActiveListing().Reserve(TestIds.BuyerId, 0, Build.Now).Value;

        var isActive = reservation.IsActiveAt(ExpiresAt - TimeSpan.FromTicks(1));

        isActive.Should().BeTrue();
    }

    [Fact]
    public void Given_ActiveReservation_When_CheckingAtExpiry_Then_IsNotActive()
    {
        var reservation = Build.ActiveListing().Reserve(TestIds.BuyerId, 0, Build.Now).Value;

        var isActive = reservation.IsActiveAt(ExpiresAt);

        isActive.Should().BeFalse();
    }

    [Fact]
    public void Given_CancelledReservation_When_CheckingBeforeExpiry_Then_IsNotActive()
    {
        var listing = Build.ActiveListing();
        var reservation = listing.Reserve(TestIds.BuyerId, 0, Build.Now).Value;
        listing.CancelReservation(reservation.Id, Build.Now);

        var isActive = reservation.IsActiveAt(Build.Now);

        isActive.Should().BeFalse();
    }
}
