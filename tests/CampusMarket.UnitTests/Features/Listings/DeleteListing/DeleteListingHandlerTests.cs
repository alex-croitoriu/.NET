using CampusMarket.Domain.Common;
using CampusMarket.Features.Listings.DeleteListing;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.DeleteListing;

public sealed class DeleteListingHandlerTests
{
    private readonly FakeListingRepository _listings = new();
    private readonly FakeListingPhotoStorage _photos = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly DeleteListingHandler _handler;

    public DeleteListingHandlerTests() => _handler = new DeleteListingHandler(_listings, _photos, _unitOfWork);

    [Fact]
    public async Task Given_DraftListing_When_Deleting_Then_ReturnsSuccessAndListingIsRemoved()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _listings.Stored.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_ActiveListing_When_Deleting_Then_ReturnsSuccessAndListingIsRemoved()
    {
        var listing = Build.ActiveListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _listings.Stored.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ReservedListing_When_Deleting_Then_ReturnsConflictAndListingIsKept()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A Reserved listing cannot be deleted.");
        _listings.Stored.Should().ContainSingle().Which.Should().BeSameAs(listing);
    }

    [Fact]
    public async Task Given_SoldListing_When_Deleting_Then_ReturnsConflictAndListingIsKept()
    {
        var listing = Build.SoldListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A Sold listing cannot be deleted.");
        _listings.Stored.Should().ContainSingle().Which.Should().BeSameAs(listing);
    }

    [Fact]
    public async Task Given_MissingListing_When_Deleting_Then_ReturnsNotFound()
    {
        var id = TestIds.UnknownId;

        var result = await _handler.HandleAsync(new DeleteListingCommand(id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {id} was not found.");
    }

    [Fact]
    public async Task Given_CallerIsNotSeller_When_Deleting_Then_ReturnsForbiddenAndListingIsKept()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id, TestIds.OtherMemberId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Message.Should().Be("Only the seller can delete this listing.");
        _listings.Stored.Should().ContainSingle().Which.Should().BeSameAs(listing);
    }

    [Fact]
    public async Task Given_ConcurrentModification_When_Deleting_Then_ReturnsConflict()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);
        _unitOfWork.Conflict = new ConcurrencyConflictException(
            $"Listing {listing.Id} was changed by another request.");

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be($"Listing {listing.Id} was changed by another request.");
    }

    [Fact]
    public async Task Given_ListingWithPhotos_When_Deleting_Then_PhotoFilesAreDeleted()
    {
        var listing = Build.DraftListing();
        var first = Build.AddPhoto(listing);
        var second = Build.AddPhoto(listing);
        _photos.Seed(first.Id, [1]);
        _photos.Seed(second.Id, [2]);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _photos.Stored.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ConcurrentModification_When_DeletingListingWithPhotos_Then_PhotoFilesAreKept()
    {
        var listing = Build.DraftListing();
        var photo = Build.AddPhoto(listing);
        _photos.Seed(photo.Id, [1]);
        _listings.Seed(listing);
        _unitOfWork.Conflict = new ConcurrencyConflictException($"Listing {listing.Id} was changed by another request.");

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        _photos.Stored.Should().ContainKey(photo.Id);
    }
}
