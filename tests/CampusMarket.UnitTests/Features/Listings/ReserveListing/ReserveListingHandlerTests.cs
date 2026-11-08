using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Common;
using CampusMarket.Features.Listings.ReserveListing;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.ReserveListing;

public sealed class ReserveListingHandlerTests
{
    private static readonly DateTimeOffset TwoDaysEarlier = new(2026, 1, 13, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeListingRepository _listings = new();
    private readonly FakeMemberRepository _members = new();
    private readonly FakeClock _clock = new(Build.Now);
    private readonly ReserveListingHandler _handler;

    public ReserveListingHandlerTests()
    {
        _members.Seed(Build.NewMember(id: TestIds.BuyerId));
        _handler = new ReserveListingHandler(_listings, _members, _clock);
    }

    [Fact]
    public async Task Given_ActiveListing_When_Reserving_Then_ReturnsActiveReservationExpiringIn48Hours()
    {
        var listing = Build.ActiveListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new ReserveListingCommand(listing.Id, TestIds.BuyerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new ReserveListingResponse(listing.Reservations.Single().Id, listing.Id, TestIds.BuyerId,
            ReservationStatus.Active, Build.Now, new DateTimeOffset(2026, 1, 17, 10, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public async Task Given_ActiveListing_When_Reserving_Then_StoredListingIsReserved()
    {
        var listing = Build.ActiveListing();
        _listings.Seed(listing);

        await _handler.HandleAsync(new ReserveListingCommand(listing.Id, TestIds.BuyerId), CancellationToken.None);

        var stored = _listings.Stored.Should().ContainSingle().Subject;
        stored.Status.Should().Be(ListingStatus.Reserved);
        stored.Reservations.Should().ContainSingle().Which.BuyerId.Should().Be(TestIds.BuyerId);
    }

    [Fact]
    public async Task Given_MissingListing_When_Reserving_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(new ReserveListingCommand(id, TestIds.BuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {id} was not found.");
    }

    [Fact]
    public async Task Given_MissingBuyer_When_Reserving_Then_ReturnsValidationAndListingIsUnchanged()
    {
        var listing = Build.ActiveListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new ReserveListingCommand(listing.Id, TestIds.OtherBuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be($"Buyer {TestIds.OtherBuyerId} does not exist.");
        listing.Status.Should().Be(ListingStatus.Active);
    }

    [Fact]
    public async Task Given_DraftListing_When_Reserving_Then_ReturnsConflict()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new ReserveListingCommand(listing.Id, TestIds.BuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("Only published listings can be reserved.");
        listing.Reservations.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_BuyerWithThreeActiveReservations_When_Reserving_Then_ReturnsConflict()
    {
        var listing = Build.ActiveListing();
        _listings.Seed(
            listing,
            Build.ReservedListing(TestIds.BuyerId, Build.Now, id: TestIds.OtherListingId),
            Build.ReservedListing(TestIds.BuyerId, Build.Now, id: TestIds.ThirdListingId),
            Build.ReservedListing(TestIds.BuyerId, Build.Now, id: TestIds.UnknownId));

        var result = await _handler.HandleAsync(new ReserveListingCommand(listing.Id, TestIds.BuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A buyer can hold at most 3 active reservations.");
        listing.Status.Should().Be(ListingStatus.Active);
    }

    [Fact]
    public async Task Given_BuyerWithThreeExpiredReservations_When_Reserving_Then_ListingIsReserved()
    {
        var listing = Build.ActiveListing();
        _listings.Seed(
            listing,
            Build.ReservedListing(TestIds.BuyerId, TwoDaysEarlier, id: TestIds.OtherListingId),
            Build.ReservedListing(TestIds.BuyerId, TwoDaysEarlier, id: TestIds.ThirdListingId),
            Build.ReservedListing(TestIds.BuyerId, TwoDaysEarlier, id: TestIds.UnknownId));

        var result = await _handler.HandleAsync(new ReserveListingCommand(listing.Id, TestIds.BuyerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        listing.Status.Should().Be(ListingStatus.Reserved);
    }

    [Fact]
    public async Task Given_AnotherBuyersActiveReservationOnBuyersListing_When_Reserving_Then_ItIsNotCounted()
    {
        var listing = Build.ActiveListing();
        var takenOver = Build.ReservedListing(TestIds.BuyerId, TwoDaysEarlier, id: TestIds.UnknownId);
        takenOver.Reserve(TestIds.OtherBuyerId, 0, Build.Now);
        _listings.Seed(
            listing,
            Build.ReservedListing(TestIds.BuyerId, Build.Now, id: TestIds.OtherListingId),
            Build.ReservedListing(TestIds.BuyerId, Build.Now, id: TestIds.ThirdListingId),
            takenOver);

        var result = await _handler.HandleAsync(new ReserveListingCommand(listing.Id, TestIds.BuyerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        listing.Status.Should().Be(ListingStatus.Reserved);
    }

    [Fact]
    public async Task Given_ListingDeletedConcurrently_When_Reserving_Then_ReturnsNotFound()
    {
        var listing = Build.ActiveListing();
        _listings.Seed(listing);
        _listings.UpdateSucceeds = false;

        var result = await _handler.HandleAsync(new ReserveListingCommand(listing.Id, TestIds.BuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {listing.Id} was not found.");
    }

    [Fact]
    public async Task Given_ConcurrentModification_When_Reserving_Then_ReturnsConflict()
    {
        var listing = Build.ActiveListing();
        _listings.Seed(listing);
        _listings.UpdateThrowsConcurrencyConflict = true;

        var result = await _handler.HandleAsync(new ReserveListingCommand(listing.Id, TestIds.BuyerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be($"Listing {listing.Id} was changed by another request. Reload it and try again.");
    }
}
