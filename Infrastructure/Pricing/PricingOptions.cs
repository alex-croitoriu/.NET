namespace CampusMarket.Infrastructure.Pricing;

// Bound from the "Pricing" section of appsettings.json, which holds the only copy of the values:
// a missing setting fails validation at startup instead of silently using a default.
public sealed class PricingOptions
{
    public const string SectionName = "Pricing";

    // The trained model and its metadata; relative paths are resolved against the app's content root.
    public string ModelPath { get; init; } = string.Empty;
    public string MetadataPath { get; init; } = string.Empty;

    // Below this many training sales a category is a cold start: the suggestion comes with a warning.
    public int MinSalesPerCategory { get; init; }
}
