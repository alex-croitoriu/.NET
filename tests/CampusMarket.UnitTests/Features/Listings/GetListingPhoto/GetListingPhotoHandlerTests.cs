using CampusMarket.Domain.Common;
using CampusMarket.Features.Listings.GetListingPhoto;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.GetListingPhoto;

public sealed class GetListingPhotoHandlerTests
{
    private readonly FakeListingRepository _listings = new();
    private readonly FakeListingPhotoStorage _photos = new();
    private readonly GetListingPhotoHandler _handler;

    public GetListingPhotoHandlerTests() => _handler = new GetListingPhotoHandler(_listings, _photos);

    [Fact]
    public async Task Given_StoredPhoto_When_Getting_Then_ReturnsItsBytesAndContentType()
    {
        var listing = Build.DraftListing();
        var photo = Build.AddPhoto(listing, "image/png");
        var bytes = Images.Png();
        _photos.Seed(photo.Id, bytes);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetListingPhotoQuery(listing.Id, photo.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.ContentType.Should().Be("image/png");
        using var read = new MemoryStream();
        await result.Value.Content.CopyToAsync(read);
        read.ToArray().Should().Equal(bytes);
    }

    [Fact]
    public async Task Given_MissingListing_When_Getting_Then_ReturnsNotFound()
    {
        var result = await _handler.HandleAsync(
            new GetListingPhotoQuery(TestIds.UnknownId, TestIds.ListingId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {TestIds.UnknownId} was not found.");
    }

    [Fact]
    public async Task Given_PhotoOfAnotherListing_When_Getting_Then_ReturnsNotFound()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetListingPhotoQuery(listing.Id, TestIds.UnknownId), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Photo {TestIds.UnknownId} was not found on this listing.");
    }

    [Fact]
    public async Task Given_PhotoWithoutFile_When_Getting_Then_ReturnsNotFound()
    {
        var listing = Build.DraftListing();
        var photo = Build.AddPhoto(listing);
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new GetListingPhotoQuery(listing.Id, photo.Id), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }
}
