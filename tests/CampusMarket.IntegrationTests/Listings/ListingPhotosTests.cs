using System.Net;
using System.Net.Http.Headers;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Listings.AddListingPhoto;
using CampusMarket.Features.Listings.GetListingById;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Listings;

// AddListingPhoto, GetListingPhoto and RemoveListingPhoto through HTTP, against SQLite and a real photo folder.
public sealed class ListingPhotosTests : IntegrationTestBase
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];

    private static MultipartFormDataContent Form(byte[] content, string contentType = "image/jpeg", string fileName = "photo.jpg")
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { file, "file", fileName } };
    }

    private Task<HttpResponseMessage> UploadAsync(byte[] content, Guid? listingId = null, string contentType = "image/jpeg") =>
        Client.PostAsync($"/api/v1/listings/{listingId ?? TestIds.ListingId}/photos", Form(content, contentType));

    private string FileFor(Guid photoId) => Path.Combine(Factory.PhotoRoot, photoId.ToString("N"));

    [Fact]
    public async Task Given_SellerAndJpeg_When_Uploading_Then_Returns201AndStoresRowAndFile()
    {
        await SeedAsync(NewListing());
        AuthenticateAs(TestIds.SellerId);

        // The client says PNG, the bytes are JPEG: the bytes win.
        var response = await UploadAsync(Jpeg, contentType: "image/png");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadBodyAsync<AddListingPhotoResponse>(response);
        Assert.Equal($"/api/v1/listings/{TestIds.ListingId}/photos/{body.Id}", body.Url);
        Assert.Equal(body.Url, response.Headers.Location?.OriginalString);
        Assert.Equal("image/jpeg", body.ContentType);
        Assert.Equal(Jpeg.Length, body.SizeBytes);
        Assert.Equal(1, body.Position);

        var listing = await QueryDbAsync(db => db.Listings.SingleAsync());
        var photo = Assert.Single(listing.Photos);
        Assert.Equal(body.Id, photo.Id);
        Assert.Equal(2, listing.Version);
        Assert.Equal(Jpeg, await File.ReadAllBytesAsync(FileFor(photo.Id)));
    }

    [Fact]
    public async Task Given_UploadedPhoto_When_GettingItAnonymously_Then_Returns200WithBytesTypeAndCacheHeaders()
    {
        await SeedAsync(NewListing());
        AuthenticateAs(TestIds.SellerId);
        var uploaded = await ReadBodyAsync<AddListingPhotoResponse>(await UploadAsync(Png));
        Client.DefaultRequestHeaders.Authorization = null;

        var response = await Client.GetAsync(uploaded.Url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Png, await response.Content.ReadAsByteArrayAsync());
        Assert.Equal("public, max-age=31536000, immutable", response.Headers.CacheControl?.ToString());
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
    }

    [Fact]
    public async Task Given_UploadedPhotos_When_GettingListing_Then_PhotosAndCoverAreInTheResponses()
    {
        var listing = NewListing();
        listing.Publish();
        await SeedAsync(listing);
        AuthenticateAs(TestIds.SellerId);
        var first = await ReadBodyAsync<AddListingPhotoResponse>(await UploadAsync(Jpeg));
        var second = await ReadBodyAsync<AddListingPhotoResponse>(await UploadAsync(Png));

        var detail = await ReadBodyAsync<GetListingByIdResponse>(await Client.GetAsync($"/api/v1/listings/{listing.Id}"));
        var list = await Client.GetStringAsync("/api/v1/listings");

        Assert.Equal(
            [new ListingPhotoResponse(first.Id, first.Url, "image/jpeg", 1), new ListingPhotoResponse(second.Id, second.Url, "image/png", 2)],
            detail.Photos);
        Assert.Contains($"\"coverPhotoUrl\":\"{first.Url}\"", list);
    }

    [Fact]
    public async Task Given_TextFileNamedAsJpeg_When_Uploading_Then_Returns400AndStoresNothing()
    {
        await SeedAsync(NewListing());
        AuthenticateAs(TestIds.SellerId);

        var response = await UploadAsync("<script>alert(1)</script>"u8.ToArray());

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "A photo must be a JPEG, PNG or WebP image.");
        Assert.Equal(0, await QueryDbAsync(db => db.Set<ListingPhoto>().CountAsync()));
        Assert.False(Directory.Exists(Factory.PhotoRoot) && Directory.EnumerateFiles(Factory.PhotoRoot).Any());
    }

    [Fact]
    public async Task Given_FormWithoutFileField_When_Uploading_Then_Returns400()
    {
        await SeedAsync(NewListing());
        AuthenticateAs(TestIds.SellerId);
        var form = new MultipartFormDataContent { { new StringContent("hello"), "note" } };

        var response = await Client.PostAsync($"/api/v1/listings/{TestIds.ListingId}/photos", form);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "A photo file is required.");
    }

    [Fact]
    public async Task Given_FileOverTheLimit_When_Uploading_Then_Returns400()
    {
        await SeedAsync(NewListing());
        AuthenticateAs(TestIds.SellerId);
        var tooLarge = new byte[ListingPhoto.MaxSizeBytes + 1];
        Jpeg.CopyTo(tooLarge, 0);

        var response = await UploadAsync(tooLarge);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "A photo can be at most 5 MB.");
    }

    [Fact]
    public async Task Given_CallerIsNotSeller_When_Uploading_Then_Returns403()
    {
        await SeedAsync(NewListing());
        AuthenticateAs(TestIds.BuyerId);

        var response = await UploadAsync(Jpeg);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "Forbidden", "Only the seller can change this listing's photos.");
        Assert.Equal(0, await QueryDbAsync(db => db.Set<ListingPhoto>().CountAsync()));
    }

    [Fact]
    public async Task Given_ReservedListing_When_Uploading_Then_Returns409()
    {
        var listing = NewListing();
        listing.Publish();
        Reserve(listing, TestIds.BuyerId);
        await SeedAsync(listing);
        AuthenticateAs(TestIds.SellerId);

        var response = await UploadAsync(Jpeg);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict", "The photos of a Reserved listing cannot be changed.");
    }

    [Fact]
    public async Task Given_ReservationExpired_When_Uploading_Then_Returns201AndListingIsActiveAgain()
    {
        var listing = NewListing();
        listing.Publish();
        Reserve(listing, TestIds.BuyerId);
        await SeedAsync(listing);
        AuthenticateAs(TestIds.SellerId);
        Factory.Clock.Advance(TimeSpan.FromHours(48));
        AuthenticateAs(TestIds.SellerId); // a fresh token: the first one expired with the clock

        var response = await UploadAsync(Jpeg);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Active, saved.Status);
        Assert.Equal(ReservationStatus.Expired, Assert.Single(saved.Reservations).Status);
        Assert.Single(saved.Photos);
    }

    [Fact]
    public async Task Given_ListingWithMaxPhotos_When_Uploading_Then_Returns409()
    {
        await SeedAsync(NewListing());
        AuthenticateAs(TestIds.SellerId);
        for (var i = 0; i < Listing.MaxPhotos; i++)
            Assert.Equal(HttpStatusCode.Created, (await UploadAsync(Jpeg)).StatusCode);

        var response = await UploadAsync(Jpeg);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict", "A listing can have at most 5 photos.");
        Assert.Equal(Listing.MaxPhotos, await QueryDbAsync(db => db.Set<ListingPhoto>().CountAsync()));
    }

    [Fact]
    public async Task Given_MissingListing_When_Uploading_Then_Returns404()
    {
        AuthenticateAs(TestIds.SellerId);

        var response = await UploadAsync(Jpeg, TestIds.UnknownId);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Listing {TestIds.UnknownId} was not found.");
    }

    [Fact]
    public async Task Given_UploadedPhoto_When_SellerRemovesIt_Then_Returns204AndRowAndFileAreGone()
    {
        await SeedAsync(NewListing());
        AuthenticateAs(TestIds.SellerId);
        var uploaded = await ReadBodyAsync<AddListingPhotoResponse>(await UploadAsync(Jpeg));

        var response = await Client.DeleteAsync(uploaded.Url);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0, await QueryDbAsync(db => db.Set<ListingPhoto>().CountAsync()));
        Assert.False(File.Exists(FileFor(uploaded.Id)));
        await AssertProblemAsync(await Client.GetAsync(uploaded.Url), HttpStatusCode.NotFound, "Not found",
            $"Photo {uploaded.Id} was not found on this listing.");
    }

    [Fact]
    public async Task Given_UploadedPhoto_When_AnotherMemberRemovesIt_Then_Returns403AndPhotoStays()
    {
        await SeedAsync(NewListing());
        AuthenticateAs(TestIds.SellerId);
        var uploaded = await ReadBodyAsync<AddListingPhotoResponse>(await UploadAsync(Jpeg));
        AuthenticateAs(TestIds.BuyerId);

        var response = await Client.DeleteAsync(uploaded.Url);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "Forbidden", "Only the seller can change this listing's photos.");
        Assert.True(File.Exists(FileFor(uploaded.Id)));
    }

    [Fact]
    public async Task Given_UnknownPhoto_When_Removing_Then_Returns404()
    {
        await SeedAsync(NewListing());
        AuthenticateAs(TestIds.SellerId);

        var response = await Client.DeleteAsync($"/api/v1/listings/{TestIds.ListingId}/photos/{TestIds.UnknownId}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Not found", $"Photo {TestIds.UnknownId} was not found on this listing.");
    }

    [Fact]
    public async Task Given_ListingWithPhoto_When_DeletingListing_Then_PhotoRowAndFileAreGone()
    {
        await SeedAsync(NewListing());
        AuthenticateAs(TestIds.SellerId);
        var uploaded = await ReadBodyAsync<AddListingPhotoResponse>(await UploadAsync(Jpeg));

        var response = await Client.DeleteAsync($"/api/v1/listings/{TestIds.ListingId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0, await QueryDbAsync(db => db.Set<ListingPhoto>().CountAsync()));
        Assert.False(File.Exists(FileFor(uploaded.Id)));
    }
}
