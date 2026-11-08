using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Common;
using CampusMarket.Features.Listings.ConfirmSale;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.ConfirmSale;

public sealed class ConfirmSaleHandlerTests
{
    private readonly FakeListingRepository _listings = new();
    private readonly FakeClock _clock = new(Build.Now);
    private readonly ConfirmSaleHandler _handler;

    public ConfirmSaleHandlerTests() => _handler = new ConfirmSaleHandler(_listings, _clock);

    [Fact]
    public async Task Given_ReservedListing_When_SellerConfirmsSale_Then_ReturnsSoldListing()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new ConfirmSaleCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new ConfirmSaleResponse(listing.Id, ListingStatus.Sold, 4));
    }

    [Fact]
    public async Task Given_ReservedListing_When_SellerConfirmsSale_Then_StoredReservationIsConfirmed()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);

        await _handler.HandleAsync(new ConfirmSaleCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        var stored = _listings.Stored.Should().ContainSingle().Subject;
        stored.Status.Should().Be(ListingStatus.Sold);
        stored.Reservations.Single().Status.Should().Be(ReservationStatus.Confirmed);
    }

    [Fact]
    public async Task Given_MissingListing_When_ConfirmingSale_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(new ConfirmSaleCommand(id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {id} was not found.");
    }

    [Fact]
    public async Task Given_CallerIsNotSeller_When_ConfirmingSale_Then_ReturnsForbiddenAndListingStaysReserved()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new ConfirmSaleCommand(listing.Id, TestIds.BuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Message.Should().Be("Only the seller can confirm the sale.");
        listing.Status.Should().Be(ListingStatus.Reserved);
    }

    [Fact]
    public async Task Given_ActiveListing_When_ConfirmingSale_Then_ReturnsConflict()
    {
        var listing = Build.ActiveListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new ConfirmSaleCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("Only a reserved listing can be sold (current status: Active).");
    }

    [Fact]
    public async Task Given_ExpiredReservation_When_ConfirmingSale_Then_ReturnsConflictAndReservationIsExpired()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);
        _clock.Advance(Reservation.Lifetime);

        var result = await _handler.HandleAsync(new ConfirmSaleCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("Only a reserved listing can be sold (current status: Active).");
        listing.Reservations.Single().Status.Should().Be(ReservationStatus.Expired);
    }

    [Fact]
    public async Task Given_ListingDeletedConcurrently_When_ConfirmingSale_Then_ReturnsNotFound()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);
        _listings.UpdateSucceeds = false;

        var result = await _handler.HandleAsync(new ConfirmSaleCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {listing.Id} was not found.");
    }

    [Fact]
    public async Task Given_ConcurrentModification_When_ConfirmingSale_Then_ReturnsConflict()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);
        _listings.UpdateThrowsConcurrencyConflict = true;

        var result = await _handler.HandleAsync(new ConfirmSaleCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be($"Listing {listing.Id} was changed by another request. Reload it and try again.");
    }
}
