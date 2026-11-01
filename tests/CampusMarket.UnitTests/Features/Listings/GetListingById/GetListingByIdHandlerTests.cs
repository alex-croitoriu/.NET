using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Common;
using CampusMarket.Features.Listings.GetListingById;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.GetListingById;

public sealed class GetListingByIdHandlerTests
{
    private static readonly DateTimeOffset ReservationExpiresAt = new(2026, 1, 17, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeListingRepository _listings = new();
    private readonly GetListingByIdHandler _handler;

    public GetListingByIdHandlerTests() => _handler = new GetListingByIdHandler(_listings);

    [Fact]
    public async Task Given_DraftListing_When_GettingById_Then_ReturnsListingWithoutReservations()
    {
        var sellerId = TestIds.SellerId;
        var listing = Build.DraftListing(sellerId);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetListingByIdQuery(listing.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new GetListingByIdResponse(listing.Id, sellerId, "Calculus I",
            "Barely used", ListingCategory.Textbook, ItemCondition.Good, 100m, "RON", ListingStatus.Draft, 1,
            Build.Now, []));
    }

    [Fact]
    public async Task Given_ReservedListing_When_GettingById_Then_ReturnsMappedReservations()
    {
        var buyerId = TestIds.BuyerId;
        var listing = Build.ReservedListing(buyerId, Build.Now);
        var reservationId = listing.Reservations.Single().Id;
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetListingByIdQuery(listing.Id), CancellationToken.None);

        result.Value.Status.Should().Be(ListingStatus.Reserved);
        result.Value.Version.Should().Be(3);
        result.Value.Reservations.Should().BeEquivalentTo([
            new ReservationResponse(reservationId, buyerId, ReservationStatus.Active, Build.Now, ReservationExpiresAt)]);
    }

    [Fact]
    public async Task Given_MissingListing_When_GettingById_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(new GetListingByIdQuery(id), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {id} was not found.");
    }

    [Fact]
    public async Task Given_StoredListing_When_GettingById_Then_NothingIsWritten()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        await _handler.HandleAsync(new GetListingByIdQuery(listing.Id), CancellationToken.None);

        _listings.WriteCount.Should().Be(0);
    }
}
