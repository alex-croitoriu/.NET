namespace CampusMarket.Infrastructure.Pricing;

public sealed class PricingOptions
{
    public const string SectionName = "Pricing";

    public string ModelPath { get; init; } = "Models/price-model.zip";
    public string MetadataPath { get; init; } = "Models/price-model.json";
    
    public int MinSalesPerCategory { get; init; } = 5;
}
