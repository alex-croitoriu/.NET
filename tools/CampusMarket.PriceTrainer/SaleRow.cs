using Microsoft.ML.Data;

namespace CampusMarket.PriceTrainer;

// One sale in RON, from the synthetic CSV or a sold listing. The model doesn't train on it directly:
// PriceModelTrainer turns it into a PriceModelInput whose label is the share of the list price it sold for.
public sealed class SaleRow
{
    [LoadColumn(0)]
    public string Category { get; set; } = string.Empty;

    [LoadColumn(1)]
    public string Condition { get; set; } = string.Empty;

    [LoadColumn(2)]
    public float AgeMonths { get; set; }

    // Listing.OriginalPrice: what the item cost new.
    [LoadColumn(3)]
    public float ListPrice { get; set; }

    [LoadColumn(4)]
    public float SoldPrice { get; set; }
}
