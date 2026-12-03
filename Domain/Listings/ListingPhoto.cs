namespace CampusMarket.Domain.Listings;

public sealed class ListingPhoto
{
    public const int MaxSizeBytes = 5 * 1024 * 1024;

    public static readonly IReadOnlySet<string> AllowedContentTypes =
        new HashSet<string>(StringComparer.Ordinal) { "image/jpeg", "image/png", "image/webp" };

    public Guid Id { get; private init; }
    public Guid ListingId { get; private init; }
    public string ContentType { get; private init; } = null!;
    public long SizeBytes { get; private init; }

    // Display order: the photo with the lowest position is the listing's cover.
    public int Position { get; private init; }

    public DateTimeOffset UploadedAt { get; private init; }

    private ListingPhoto() { }

    internal static ListingPhoto Create(Guid listingId, string contentType, long sizeBytes, int position, DateTimeOffset uploadedAt) =>
        new()
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            Position = position,
            UploadedAt = uploadedAt
        };
}
