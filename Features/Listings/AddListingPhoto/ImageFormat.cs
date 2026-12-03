namespace CampusMarket.Features.Listings.AddListingPhoto;

// Detects the image type from the file's first bytes. The Content-Type and file name sent by the client
// are never trusted: a renamed .exe must not be stored and served back as image/jpeg.
public static class ImageFormat
{
    private static ReadOnlySpan<byte> Jpeg => [0xFF, 0xD8, 0xFF];
    private static ReadOnlySpan<byte> Png => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static ReadOnlySpan<byte> Riff => "RIFF"u8;
    private static ReadOnlySpan<byte> Webp => "WEBP"u8;

    // The MIME type for a JPEG, PNG or WebP file, or null for anything else.
    public static string? DetectContentType(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith(Jpeg))
            return "image/jpeg";

        if (content.StartsWith(Png))
            return "image/png";

        // RIFF container: "RIFF" + 4-byte size + "WEBP".
        if (content.Length >= 12 && content.StartsWith(Riff) && content.Slice(8, 4).SequenceEqual(Webp))
            return "image/webp";

        return null;
    }
}
