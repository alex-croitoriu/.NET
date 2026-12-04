using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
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
    public async Task Given_OwnDraftListing_When_SellerGetsById_Then_ReturnsListingWithoutReservations()
    {
        var sellerId = TestIds.SellerId;
        var listing = Build.DraftListing(sellerId);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetListingByIdQuery(listing.Id, sellerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new GetListingByIdResponse(listing.Id, sellerId, "Calculus I",
            "Barely used", ListingCategory.Textbook, ItemCondition.Good, 100m, "RON", ListingStatus.Draft, 1,
            Build.Now, [], null, null, null, null, []));
    }

    [Fact]
    public async Task Given_SoldListingWithPurchaseDetails_When_GettingById_Then_ReturnsPurchaseAndSaleDetails()
    {
        var sellerId = TestIds.SellerId;
        var listing = Listing.Create(sellerId, "Calculus I", "Barely used", ListingCategory.Textbook,
            ItemCondition.Good, Money.Create(100m).Value, Build.Now, TestIds.ListingId,
            Money.Create(180m).Value, new DateOnly(2025, 9, 1)).Value;
        listing.Publish();
        listing.Reserve(TestIds.BuyerId, 0, Build.Now);
        listing.ConfirmSale(sellerId, Build.Now);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetListingByIdQuery(listing.Id), CancellationToken.None);

        result.Value.Status.Should().Be(ListingStatus.Sold);
        result.Value.OriginalPrice.Should().Be(180m);
        result.Value.PurchasedOn.Should().Be(new DateOnly(2025, 9, 1));
        result.Value.SoldPrice.Should().Be(100m);
        result.Value.SoldAt.Should().Be(Build.Now);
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

    [Fact]
    public async Task Given_ListingWithPhotos_When_GettingById_Then_PhotosAreReturnedInOrder()
    {
        var listing = Build.ActiveListing();
        var first = Build.AddPhoto(listing, "image/jpeg");
        var second = Build.AddPhoto(listing, "image/png");
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetListingByIdQuery(listing.Id), CancellationToken.None);

        result.Value.Photos.Should().Equal(
            new ListingPhotoResponse(first.Id, $"/api/v1/listings/{listing.Id}/photos/{first.Id}", "image/jpeg", 1),
            new ListingPhotoResponse(second.Id, $"/api/v1/listings/{listing.Id}/photos/{second.Id}", "image/png", 2));
    }

    [Fact]
    public async Task Given_DraftListing_When_AnonymousVisitorGetsById_Then_ReturnsNotFoundLikeAMissingListing()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetListingByIdQuery(listing.Id), CancellationToken.None);

        result.Error.Should().Be(ListingErrors.NotFound(listing.Id));
    }

    [Fact]
    public async Task Given_DraftListing_When_AnotherMemberGetsById_Then_ReturnsNotFound()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(
            new GetListingByIdQuery(listing.Id, TestIds.OtherMemberId), CancellationToken.None);

        result.Error.Should().Be(ListingErrors.NotFound(listing.Id));
    }

    [Fact]
    public async Task Given_ActiveListing_When_AnonymousVisitorGetsById_Then_ReturnsListing()
    {
        var listing = Build.ActiveListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetListingByIdQuery(listing.Id), CancellationToken.None);

        result.Value.Id.Should().Be(listing.Id);
    }
}
