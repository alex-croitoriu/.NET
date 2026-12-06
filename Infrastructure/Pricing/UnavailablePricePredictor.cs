using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Pricing;
using CampusMarket.Features.Listings.SuggestPrice;

namespace CampusMarket.Infrastructure.Pricing;

// Used when the model files are missing or were trained for another target: the API still starts and SuggestPrice answers 503.
public sealed class UnavailablePricePredictor : IPricePredictor
{
    public bool IsAvailable => false;

    public PricePrediction Predict(PricingFeatures features) =>
        throw new InvalidOperationException("The price model is not loaded; check IsAvailable first.");

    public decimal RmseShare => 0m;

    public IReadOnlyDictionary<ListingCategory, int> SalesPerCategory { get; } = new Dictionary<ListingCategory, int>();

    public int MinSalesPerCategory => 0;

    public string DataSource => string.Empty;

    public DateTimeOffset TrainedAt => DateTimeOffset.MinValue;
}
