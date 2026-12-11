using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Pricing;
using CampusMarket.Features.Listings.SuggestPrice;

namespace CampusMarket.IntegrationTests;

// Deterministic stand-in for the trained model: integration tests never load the real model files.
public sealed class FakePricePredictor : IPricePredictor
{
    public const int ColdStartSales = 2;

    public static readonly DateTimeOffset ModelTrainedAt = new(2026, 1, 10, 8, 0, 0, TimeSpan.Zero);

    public bool IsAvailable { get; set; } = true;

    // Set to make Predict throw, as a stand-in for any unexpected failure inside a handler.
    public Exception? ThrowOnPredict { get; set; }

    // Half of what the item cost new.
    public PricePrediction Predict(PricingFeatures features) =>
        ThrowOnPredict is { } exception ? throw exception : new(features.ListPrice.Amount / 2);

    // A range of ± 5% of the list price unless a test sets another share.
    public decimal RmseShare { get; set; } = 0.05m;

    // Plenty of sales for every category except Other, which is therefore a cold start.
    public IReadOnlyDictionary<ListingCategory, int> SalesPerCategory { get; } =
        Enum.GetValues<ListingCategory>().ToDictionary(
            category => category, category => category == ListingCategory.Other ? ColdStartSales : 1000);

    public int MinSalesPerCategory => 5;

    public string DataSource => "synthetic";

    public DateTimeOffset TrainedAt => ModelTrainedAt;
}
