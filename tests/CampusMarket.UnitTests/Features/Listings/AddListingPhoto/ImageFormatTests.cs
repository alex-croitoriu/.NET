using CampusMarket.Features.Listings.AddListingPhoto;
using CampusMarket.UnitTests.TestData;

namespace CampusMarket.UnitTests.Features.Listings.AddListingPhoto;

public sealed class ImageFormatTests
{
    [Fact]
    public void Given_JpegBytes_When_Detecting_Then_ReturnsImageJpeg() =>
        ImageFormat.DetectContentType(Images.Jpeg()).Should().Be("image/jpeg");

    [Fact]
    public void Given_PngBytes_When_Detecting_Then_ReturnsImagePng() =>
        ImageFormat.DetectContentType(Images.Png()).Should().Be("image/png");

    [Fact]
    public void Given_WebpBytes_When_Detecting_Then_ReturnsImageWebp() =>
        ImageFormat.DetectContentType(Images.Webp()).Should().Be("image/webp");

    [Fact]
    public void Given_RiffThatIsNotWebp_When_Detecting_Then_ReturnsNull() =>
        ImageFormat.DetectContentType("RIFF\0\0\0\0WAVEfmt "u8).Should().BeNull();

    [Fact]
    public void Given_TruncatedRiffHeader_When_Detecting_Then_ReturnsNull() =>
        ImageFormat.DetectContentType("RIFF\0\0\0\0WEB"u8).Should().BeNull();

    [Fact]
    public void Given_TextBytes_When_Detecting_Then_ReturnsNull() =>
        ImageFormat.DetectContentType(Images.Text()).Should().BeNull();

    [Fact]
    public void Given_NoBytes_When_Detecting_Then_ReturnsNull() =>
        ImageFormat.DetectContentType([]).Should().BeNull();
}
