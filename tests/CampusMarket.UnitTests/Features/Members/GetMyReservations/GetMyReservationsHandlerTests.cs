using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Common;
using CampusMarket.Features.Members.GetMyReservations;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Members.GetMyReservations;

public sealed class GetMyReservationsHandlerTests
{
    private static readonly DateTimeOffset TwoDaysEarlier = new(2026, 1, 13, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset OneHourLater = new(2026, 1, 15, 11, 0, 0, TimeSpan.Zero);

    private readonly FakeMemberRepository _members = new();
    private readonly FakeListingRepository _listings = new();
    private readonly FakeClock _clock = new(Build.Now);
    private readonly GetMyReservationsHandler _handler;

    public GetMyReservationsHandlerTests()
    {
        _members.Seed(Build.NewMember(id: TestIds.BuyerId));
        _handler = new GetMyReservationsHandler(_members, _listings, _clock);
    }

    [Fact]
    public async Task Given_MissingMember_When_GettingReservations_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(new GetMyReservationsQuery(id, id), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Member {id} was not found.");
    }

    [Fact]
    public async Task Given_AnotherMembersId_When_GettingReservations_Then_ReturnsForbiddenAndNothingIsWritten()
    {
        _listings.Seed(Build.ReservedListing(TestIds.BuyerId));

        var result = await _handler.HandleAsync(
            new GetMyReservationsQuery(TestIds.BuyerId, TestIds.OtherBuyerId), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Message.Should().Be("You can only view your own reservations.");
        _listings.WriteCount.Should().Be(0);
        _members.WriteCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_MemberWithoutReservations_When_GettingReservations_Then_ReturnsEmptyList()
    {
        _listings.Seed(Build.ActiveListing());

        var result = await _handler.HandleAsync(new GetMyReservationsQuery(TestIds.BuyerId, TestIds.BuyerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ActiveReservation_When_GettingReservations_Then_ReturnsItWithListingDetails()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetMyReservationsQuery(TestIds.BuyerId, TestIds.BuyerId), CancellationToken.None);

        result.Value.Items.Should().BeEquivalentTo([new MyReservationItem(listing.Reservations.Single().Id, listing.Id, "Calculus I",
            ReservationStatus.Active, new DateTimeOffset(2026, 1, 17, 10, 0, 0, TimeSpan.Zero))]);
    }

    [Fact]
    public async Task Given_StoredActiveReservationPastExpiry_When_GettingReservations_Then_StatusIsExpired()
    {
        _listings.Seed(Build.ReservedListing(TestIds.BuyerId));
        _clock.Advance(Reservation.Lifetime);

        var result = await _handler.HandleAsync(new GetMyReservationsQuery(TestIds.BuyerId, TestIds.BuyerId), CancellationToken.None);

        result.Value.Items.Single().Status.Should().Be(ReservationStatus.Expired);
    }

    [Fact]
    public async Task Given_CancelledReservation_When_GettingReservations_Then_StatusIsCancelled()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        listing.CancelReservation(listing.Reservations.Single().Id, Build.Now);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetMyReservationsQuery(TestIds.BuyerId, TestIds.BuyerId), CancellationToken.None);

        result.Value.Items.Single().Status.Should().Be(ReservationStatus.Cancelled);
    }

    [Fact]
    public async Task Given_ReservationsOnSeveralListings_When_GettingReservations_Then_LatestExpiryComesFirst()
    {
        _listings.Seed(
            Build.ReservedListing(TestIds.BuyerId, Build.Now, id: TestIds.ListingId),
            Build.ReservedListing(TestIds.BuyerId, OneHourLater, id: TestIds.OtherListingId));

        var result = await _handler.HandleAsync(new GetMyReservationsQuery(TestIds.BuyerId, TestIds.BuyerId), CancellationToken.None);

        result.Value.Items.Select(i => i.ListingId).Should().Equal(TestIds.OtherListingId, TestIds.ListingId);
    }

    [Fact]
    public async Task Given_ListingAlsoReservedByAnotherBuyer_When_GettingReservations_Then_OnlyOwnReservationIsReturned()
    {
        var listing = Build.ReservedListing(TestIds.OtherBuyerId, TwoDaysEarlier);
        listing.Reserve(TestIds.BuyerId, 0, Build.Now);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetMyReservationsQuery(TestIds.BuyerId, TestIds.BuyerId), CancellationToken.None);

        result.Value.Items.Should().ContainSingle().Which.ReservationId.Should().Be(listing.Reservations[1].Id);
    }

    [Fact]
    public async Task Given_ActiveReservation_When_GettingReservations_Then_NothingIsWritten()
    {
        _listings.Seed(Build.ReservedListing(TestIds.BuyerId));

        await _handler.HandleAsync(new GetMyReservationsQuery(TestIds.BuyerId, TestIds.BuyerId), CancellationToken.None);

        _listings.WriteCount.Should().Be(0);
        _members.WriteCount.Should().Be(0);
    }
}
