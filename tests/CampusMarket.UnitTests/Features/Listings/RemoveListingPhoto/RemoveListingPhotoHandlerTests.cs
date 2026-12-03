using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.RemoveListingPhoto;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.RemoveListingPhoto;

public sealed class RemoveListingPhotoHandlerTests
{
    private readonly FakeListingRepository _listings = new();
    private readonly FakeListingPhotoStorage _photos = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly RemoveListingPhotoHandler _handler;

    public RemoveListingPhotoHandlerTests() => _handler = new RemoveListingPhotoHandler(_listings, _photos, _unitOfWork, new FakeClock(Build.Now));

    [Fact]
    public async Task Given_SellerAndPhoto_When_Removing_Then_PhotoAndFileAreGone()
    {
        var listing = Build.DraftListing();
        var photo = Build.AddPhoto(listing);
        _photos.Seed(photo.Id, Images.Jpeg());
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(
            new RemoveListingPhotoCommand(listing.Id, photo.Id, TestIds.SellerId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        listing.Photos.Should().BeEmpty();
        _photos.Stored.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_CallerIsNotSeller_When_Removing_Then_ReturnsForbiddenAndFileIsKept()
    {
        var listing = Build.DraftListing();
        var photo = Build.AddPhoto(listing);
        _photos.Seed(photo.Id, Images.Jpeg());
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(
            new RemoveListingPhotoCommand(listing.Id, photo.Id, TestIds.OtherMemberId), CancellationToken.None);

        result.Error.Should().Be(ListingErrors.NotSellerToChangePhotos);
        _photos.Stored.Should().ContainKey(photo.Id);
    }

    [Fact]
    public async Task Given_MissingListing_When_Removing_Then_ReturnsNotFound()
    {
        var result = await _handler.HandleAsync(
            new RemoveListingPhotoCommand(TestIds.UnknownId, TestIds.ListingId, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {TestIds.UnknownId} was not found.");
    }

    [Fact]
    public async Task Given_ConcurrentModification_When_Removing_Then_ReturnsConflictAndFileIsKept()
    {
        var listing = Build.DraftListing();
        var photo = Build.AddPhoto(listing);
        _photos.Seed(photo.Id, Images.Jpeg());
        _listings.Seed(listing);
        _unitOfWork.Conflict = new ConcurrencyConflictException($"Listing {listing.Id} was changed by another request.");

        var result = await _handler.HandleAsync(
            new RemoveListingPhotoCommand(listing.Id, photo.Id, TestIds.SellerId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        _photos.Stored.Should().ContainKey(photo.Id);
    }
}
