using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Pricing;
using CampusMarket.Features.Listings.SuggestPrice;

namespace CampusMarket.UnitTests.TestDoubles;

public sealed class FakePricePredictor : IPricePredictor
{
    public static readonly DateTimeOffset DefaultTrainedAt = new(2026, 1, 10, 8, 0, 0, TimeSpan.Zero);

    private readonly List<PricingFeatures> _calls = [];

    public bool IsAvailable { get; set; } = true;

    public decimal PredictedPrice { get; set; } = 1500m;

    public decimal RmseShare { get; set; } = 0.05m;

    public int MinSalesPerCategory { get; set; } = 5;

    public string DataSource { get; set; } = "synthetic";

    public DateTimeOffset TrainedAt { get; set; } = DefaultTrainedAt;

    public Dictionary<ListingCategory, int> Sales { get; } =
        Enum.GetValues<ListingCategory>().ToDictionary(category => category, _ => 100);

    public IReadOnlyDictionary<ListingCategory, int> SalesPerCategory => Sales;

    public IReadOnlyList<PricingFeatures> Calls => _calls;

    public PricePrediction Predict(PricingFeatures features)
    {
        _calls.Add(features);
        return new PricePrediction(PredictedPrice);
    }
}
