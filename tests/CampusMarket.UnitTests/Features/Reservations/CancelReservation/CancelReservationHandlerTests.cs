using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Common;
using CampusMarket.Features.Reservations.CancelReservation;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Reservations.CancelReservation;

public sealed class CancelReservationHandlerTests
{
    private readonly FakeListingRepository _listings = new();
    private readonly FakeClock _clock = new(Build.Now);
    private readonly CancelReservationHandler _handler;

    public CancelReservationHandlerTests() => _handler = new CancelReservationHandler(_listings, _clock);

    [Fact]
    public async Task Given_ActiveReservation_When_BuyerCancels_Then_ReturnsSuccessAndListingIsActive()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);
        var reservationId = listing.Reservations.Single().Id;

        var result = await _handler.HandleAsync(new CancelReservationCommand(reservationId, TestIds.BuyerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var stored = _listings.Stored.Should().ContainSingle().Subject;
        stored.Status.Should().Be(ListingStatus.Active);
        stored.Reservations.Single().Status.Should().Be(ReservationStatus.Cancelled);
    }

    [Fact]
    public async Task Given_UnknownReservation_When_Cancelling_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(new CancelReservationCommand(id, TestIds.BuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Reservation {id} was not found.");
    }

    [Fact]
    public async Task Given_CallerIsNotBuyer_When_Cancelling_Then_ReturnsForbiddenAndReservationStaysActive()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);
        var reservationId = listing.Reservations.Single().Id;

        var result = await _handler.HandleAsync(new CancelReservationCommand(reservationId, TestIds.OtherBuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Message.Should().Be("Only the buyer who made the reservation can cancel it.");
        listing.Reservations.Single().Status.Should().Be(ReservationStatus.Active);
    }

    [Fact]
    public async Task Given_AlreadyCancelledReservation_When_Cancelling_Then_ReturnsConflict()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        var reservationId = listing.Reservations.Single().Id;
        listing.CancelReservation(reservationId, Build.Now);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new CancelReservationCommand(reservationId, TestIds.BuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A Cancelled reservation cannot become Cancelled.");
    }

    [Fact]
    public async Task Given_ExpiredReservation_When_Cancelling_Then_ReturnsConflictAndReservationIsExpired()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);
        var reservationId = listing.Reservations.Single().Id;
        _clock.Advance(Reservation.Lifetime);

        var result = await _handler.HandleAsync(new CancelReservationCommand(reservationId, TestIds.BuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A Expired reservation cannot become Cancelled.");
        listing.Reservations.Single().Status.Should().Be(ReservationStatus.Expired);
    }

    [Fact]
    public async Task Given_ListingDeletedConcurrently_When_Cancelling_Then_ReturnsNotFound()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);
        var reservationId = listing.Reservations.Single().Id;
        _listings.UpdateSucceeds = false;

        var result = await _handler.HandleAsync(new CancelReservationCommand(reservationId, TestIds.BuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Reservation {reservationId} was not found.");
    }

    [Fact]
    public async Task Given_ConcurrentModification_When_Cancelling_Then_ReturnsConflict()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);
        var reservationId = listing.Reservations.Single().Id;
        _listings.UpdateThrowsConcurrencyConflict = true;

        var result = await _handler.HandleAsync(new CancelReservationCommand(reservationId, TestIds.BuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be($"Listing {listing.Id} was changed by another request. Reload it and try again.");
    }
}
