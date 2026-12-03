namespace CampusMarket.Infrastructure.Storage;

public sealed class PhotoStorageOptions
{
    public const string SectionName = "PhotoStorage";

    // Folder for photo files; a relative path is resolved against the app's content root.
    public string RootPath { get; init; } = "uploads/photos";
}
