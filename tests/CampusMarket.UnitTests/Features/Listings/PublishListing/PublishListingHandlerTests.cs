using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;
using CampusMarket.Features.Listings.PublishListing;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.PublishListing;

public sealed class PublishListingHandlerTests
{
    private readonly FakeListingRepository _listings = new();
    private readonly PublishListingHandler _handler;

    public PublishListingHandlerTests() => _handler = new PublishListingHandler(_listings);

    [Fact]
    public async Task Given_DraftListing_When_Publishing_Then_ReturnsActiveListing()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new PublishListingCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new PublishListingResponse(listing.Id, ListingStatus.Active, 2));
        _listings.Stored.Single().Status.Should().Be(ListingStatus.Active);
    }

    [Fact]
    public async Task Given_ActiveListing_When_Publishing_Then_ReturnsConflict()
    {
        var listing = Build.ActiveListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new PublishListingCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("Only a draft listing can be published (current status: Active).");
        _listings.Stored.Single().Version.Should().Be(2);
    }

    [Fact]
    public async Task Given_MissingListing_When_Publishing_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(new PublishListingCommand(id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {id} was not found.");
    }

    [Fact]
    public async Task Given_ListingDeletedConcurrently_When_Publishing_Then_ReturnsNotFound()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);
        _listings.UpdateSucceeds = false;

        var result = await _handler.HandleAsync(new PublishListingCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {listing.Id} was not found.");
    }

    [Fact]
    public async Task Given_CallerIsNotSeller_When_Publishing_Then_ReturnsForbiddenAndListingIsUnchanged()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new PublishListingCommand(listing.Id, TestIds.OtherMemberId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Message.Should().Be("Only the seller can publish this listing.");
        _listings.Stored.Single().Status.Should().Be(ListingStatus.Draft);
    }

    [Fact]
    public async Task Given_ConcurrentModification_When_Publishing_Then_ReturnsConflict()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);
        _listings.UpdateThrowsConcurrencyConflict = true;

        var result = await _handler.HandleAsync(new PublishListingCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be($"Listing {listing.Id} was changed by another request. Reload it and try again.");
    }
}
