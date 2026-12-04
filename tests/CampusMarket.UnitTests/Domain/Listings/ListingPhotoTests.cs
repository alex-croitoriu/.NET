using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using CampusMarket.UnitTests.TestData;

namespace CampusMarket.UnitTests.Domain.Listings;

public sealed class ListingPhotoTests
{
    [Fact]
    public void Given_DraftListing_When_AddingPhoto_Then_PhotoIsStoredWithMetadataAndVersionIncreases()
    {
        var listing = Build.DraftListing();

        var result = listing.AddPhoto(TestIds.SellerId, "image/png", 2048, Build.Now);

        result.IsSuccess.Should().BeTrue();
        var photo = result.Value;
        photo.Id.Should().NotBe(Guid.Empty);
        photo.ListingId.Should().Be(listing.Id);
        photo.ContentType.Should().Be("image/png");
        photo.SizeBytes.Should().Be(2048);
        photo.Position.Should().Be(1);
        photo.UploadedAt.Should().Be(Build.Now);
        listing.Photos.Should().ContainSingle().Which.Should().BeSameAs(photo);
        listing.Version.Should().Be(2);
    }

    [Fact]
    public void Given_ActiveListing_When_AddingPhoto_Then_ReturnsSuccess()
    {
        var listing = Build.ActiveListing();

        var result = listing.AddPhoto(TestIds.SellerId, "image/webp", 10, Build.Now);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_ListingWithPhotos_When_AddingAnother_Then_ItGoesAfterTheLastOne()
    {
        var listing = Build.DraftListing();
        var first = Build.AddPhoto(listing);
        var second = Build.AddPhoto(listing);
        listing.RemovePhoto(TestIds.SellerId, first.Id, Build.Now);

        var third = Build.AddPhoto(listing);

        third.Position.Should().Be(3);
        listing.Photos.Should().Equal(second, third);
    }

    [Fact]
    public void Given_CallerIsNotSeller_When_AddingPhoto_Then_ReturnsForbidden()
    {
        var listing = Build.DraftListing();

        var result = listing.AddPhoto(TestIds.OtherMemberId, "image/jpeg", 10, Build.Now);

        result.Error.Should().Be(ListingErrors.NotSellerToChangePhotos);
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        listing.Photos.Should().BeEmpty();
        listing.Version.Should().Be(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_EmptyFile_When_AddingPhoto_Then_ReturnsValidationError(long sizeBytes)
    {
        var listing = Build.DraftListing();

        var result = listing.AddPhoto(TestIds.SellerId, "image/jpeg", sizeBytes, Build.Now);

        result.Error.Should().Be(ListingErrors.PhotoEmpty);
        result.Error!.Message.Should().Be("A photo file is required.");
    }

    [Fact]
    public void Given_FileOverTheLimit_When_AddingPhoto_Then_ReturnsValidationError()
    {
        var listing = Build.DraftListing();

        var result = listing.AddPhoto(TestIds.SellerId, "image/jpeg", ListingPhoto.MaxSizeBytes + 1, Build.Now);

        result.Error.Should().Be(ListingErrors.PhotoTooLarge);
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("A photo can be at most 5 MB.");
    }

    [Fact]
    public void Given_FileExactlyAtTheLimit_When_AddingPhoto_Then_ReturnsSuccess()
    {
        var listing = Build.DraftListing();

        var result = listing.AddPhoto(TestIds.SellerId, "image/jpeg", ListingPhoto.MaxSizeBytes, Build.Now);

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("image/gif")]
    [InlineData("text/plain")]
    public void Given_UnsupportedType_When_AddingPhoto_Then_ReturnsValidationError(string? contentType)
    {
        var listing = Build.DraftListing();

        var result = listing.AddPhoto(TestIds.SellerId, contentType, 10, Build.Now);

        result.Error.Should().Be(ListingErrors.UnsupportedPhotoType);
        result.Error!.Message.Should().Be("A photo must be a JPEG, PNG or WebP image.");
    }

    [Fact]
    public void Given_ReservedListing_When_AddingPhoto_Then_ReturnsConflict()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId);

        var result = listing.AddPhoto(TestIds.SellerId, "image/jpeg", 10, Build.Now);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("The photos of a Reserved listing cannot be changed.");
    }

    [Fact]
    public void Given_SoldListing_When_AddingPhoto_Then_ReturnsConflict()
    {
        var listing = Build.SoldListing();

        var result = listing.AddPhoto(TestIds.SellerId, "image/jpeg", 10, Build.Now);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("The photos of a Sold listing cannot be changed.");
    }

    [Fact]
    public void Given_ListingWithMaxPhotos_When_AddingPhoto_Then_ReturnsConflict()
    {
        var listing = Build.DraftListing();
        for (var i = 0; i < Listing.MaxPhotos; i++)
            Build.AddPhoto(listing);

        var result = listing.AddPhoto(TestIds.SellerId, "image/jpeg", 10, Build.Now);

        result.Error.Should().Be(ListingErrors.TooManyPhotos);
        result.Error!.Message.Should().Be("A listing can have at most 5 photos.");
        listing.Photos.Should().HaveCount(Listing.MaxPhotos);
    }

    [Fact]
    public void Given_ListingWithPhoto_When_RemovingIt_Then_PhotoIsGoneAndVersionIncreases()
    {
        var listing = Build.DraftListing();
        var photo = Build.AddPhoto(listing);
        var version = listing.Version;

        var result = listing.RemovePhoto(TestIds.SellerId, photo.Id, Build.Now);

        result.IsSuccess.Should().BeTrue();
        listing.Photos.Should().BeEmpty();
        listing.Version.Should().Be(version + 1);
    }

    [Fact]
    public void Given_CallerIsNotSeller_When_RemovingPhoto_Then_ReturnsForbiddenAndPhotoIsKept()
    {
        var listing = Build.DraftListing();
        var photo = Build.AddPhoto(listing);

        var result = listing.RemovePhoto(TestIds.OtherMemberId, photo.Id, Build.Now);

        result.Error.Should().Be(ListingErrors.NotSellerToChangePhotos);
        listing.Photos.Should().ContainSingle();
    }

    [Fact]
    public void Given_UnknownPhoto_When_RemovingPhoto_Then_ReturnsNotFound()
    {
        var listing = Build.DraftListing();

        var result = listing.RemovePhoto(TestIds.SellerId, TestIds.UnknownId, Build.Now);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Photo {TestIds.UnknownId} was not found on this listing.");
    }

    [Fact]
    public void Given_ReservedListingWithPhoto_When_RemovingPhoto_Then_ReturnsConflictAndPhotoIsKept()
    {
        var listing = Build.ActiveListing();
        var photo = Build.AddPhoto(listing);
        listing.Reserve(TestIds.BuyerId, 0, Build.Now);

        var result = listing.RemovePhoto(TestIds.SellerId, photo.Id, Build.Now);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("The photos of a Reserved listing cannot be changed.");
        listing.Photos.Should().ContainSingle();
    }

    [Fact]
    public void Given_ReservationExpired_When_AddingPhoto_Then_ReservationIsReleasedAndPhotoIsAdded()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now);

        var result = listing.AddPhoto(TestIds.SellerId, "image/jpeg", 10, Build.Now + Reservation.Lifetime);

        result.IsSuccess.Should().BeTrue();
        listing.Status.Should().Be(ListingStatus.Active);
        listing.Reservations.Single().Status.Should().Be(ReservationStatus.Expired);
    }

    [Fact]
    public void Given_ReservationStillActive_When_AddingPhoto_Then_ReturnsConflict()
    {
        var listing = Build.ReservedListing(TestIds.BuyerId, Build.Now);

        var result = listing.AddPhoto(TestIds.SellerId, "image/jpeg", 10, Build.Now + Reservation.Lifetime - TimeSpan.FromMinutes(1));

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        listing.Status.Should().Be(ListingStatus.Reserved);
    }

    [Fact]
    public void Given_ReservationExpired_When_RemovingPhoto_Then_ReservationIsReleasedAndPhotoIsRemoved()
    {
        var listing = Build.ActiveListing();
        var photo = Build.AddPhoto(listing);
        listing.Reserve(TestIds.BuyerId, 0, Build.Now);

        var result = listing.RemovePhoto(TestIds.SellerId, photo.Id, Build.Now + Reservation.Lifetime);

        result.IsSuccess.Should().BeTrue();
        listing.Status.Should().Be(ListingStatus.Active);
        listing.Photos.Should().BeEmpty();
    }
}
