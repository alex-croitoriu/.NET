using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.AddListingPhoto;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.AddListingPhoto;

public sealed class AddListingPhotoHandlerTests
{
    private readonly FakeListingRepository _listings = new();
    private readonly FakeListingPhotoStorage _photos = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly AddListingPhotoHandler _handler;

    public AddListingPhotoHandlerTests() =>
        _handler = new AddListingPhotoHandler(_listings, _photos, _unitOfWork, new FakeClock(Build.Now));

    private Task<Result<AddListingPhotoResponse>> Upload(byte[] content, Guid? callerId = null, Guid? listingId = null) =>
        _handler.HandleAsync(
            new AddListingPhotoCommand(listingId ?? TestIds.ListingId, callerId ?? TestIds.SellerId, new MemoryStream(content)),
            CancellationToken.None);

    [Fact]
    public async Task Given_SellerAndJpeg_When_Uploading_Then_PhotoIsAddedStoredAndSaved()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);
        var content = Images.Jpeg(300_000);

        var result = await Upload(content);

        result.IsSuccess.Should().BeTrue();
        var photo = listing.Photos.Should().ContainSingle().Subject;
        result.Value.Should().Be(new AddListingPhotoResponse(
            photo.Id, $"/api/v1/listings/{listing.Id}/photos/{photo.Id}", "image/jpeg", 300_000, 1));
        _photos.Stored[photo.Id].Should().Equal(content);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_ClientClaimsJpegButSendsText_When_Uploading_Then_ReturnsValidationErrorAndStoresNothing()
    {
        _listings.Seed(Build.DraftListing());

        var result = await Upload(Images.Text());

        result.Error.Should().Be(ListingErrors.UnsupportedPhotoType);
        _photos.Stored.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_FileOverTheLimit_When_Uploading_Then_ReturnsValidationErrorAndStoresNothing()
    {
        _listings.Seed(Build.DraftListing());

        var result = await Upload(Images.Png(ListingPhoto.MaxSizeBytes + 200_000));

        result.Error.Should().Be(ListingErrors.PhotoTooLarge);
        _photos.Stored.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_EmptyFile_When_Uploading_Then_ReturnsValidationError()
    {
        _listings.Seed(Build.DraftListing());

        var result = await Upload([]);

        result.Error.Should().Be(ListingErrors.PhotoEmpty);
    }

    [Fact]
    public async Task Given_CallerIsNotSeller_When_Uploading_Then_ReturnsForbidden()
    {
        _listings.Seed(Build.DraftListing());

        var result = await Upload(Images.Jpeg(), callerId: TestIds.OtherMemberId);

        result.Error.Should().Be(ListingErrors.NotSellerToChangePhotos);
        _photos.Stored.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_MissingListing_When_Uploading_Then_ReturnsNotFound()
    {
        var result = await Upload(Images.Jpeg(), listingId: TestIds.UnknownId);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {TestIds.UnknownId} was not found.");
    }

    [Fact]
    public async Task Given_ConcurrentModification_When_Uploading_Then_ReturnsConflictAndFileIsRemoved()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);
        _unitOfWork.Conflict = new ConcurrencyConflictException($"Listing {listing.Id} was changed by another request.");

        var result = await Upload(Images.Webp());

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be($"Listing {listing.Id} was changed by another request.");
        _photos.Stored.Should().BeEmpty();
    }
}
