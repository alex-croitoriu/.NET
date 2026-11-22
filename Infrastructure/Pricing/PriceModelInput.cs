using Microsoft.ML.Data;

namespace CampusMarket.Infrastructure.Pricing;

public sealed class PriceModelInput
{
    [LoadColumn(0)]
    public string Category { get; set; } = string.Empty;

    [LoadColumn(1)]
    public string Condition { get; set; } = string.Empty;

    [LoadColumn(2)]
    public float AgeMonths { get; set; }

    // Listing.OriginalPrice
    [LoadColumn(3)]
    public float ListPrice { get; set; }

    // label
    [LoadColumn(4)]
    public float SoldPrice { get; set; }
}
