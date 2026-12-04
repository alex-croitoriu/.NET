namespace CampusMarket.UnitTests.TestData;

// Smallest byte sequences that ImageFormat recognises, padded to a given size.
public static class Images
{
    public static byte[] Jpeg(int size = 64) => Pad([0xFF, 0xD8, 0xFF, 0xE0], size);

    public static byte[] Png(int size = 64) => Pad([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], size);

    public static byte[] Webp(int size = 64) => Pad("RIFF\0\0\0\0WEBPVP8 "u8.ToArray(), size);

    public static byte[] Text(int size = 64) => Pad("not an image"u8.ToArray(), size);

    private static byte[] Pad(byte[] header, int size)
    {
        var content = new byte[Math.Max(size, header.Length)];
        header.CopyTo(content, 0);
        return content;
    }
}
