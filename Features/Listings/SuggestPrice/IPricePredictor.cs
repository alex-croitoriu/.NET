using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Pricing;

namespace CampusMarket.Features.Listings.SuggestPrice;
public interface IPricePredictor
{
    bool IsAvailable { get; }
    PricePrediction Predict(PricingFeatures features);
    decimal Rmse { get; }
    IReadOnlyDictionary<ListingCategory, int> SalesPerCategory { get; }
    int MinSalesPerCategory { get; }
    string DataSource { get; }

    DateTimeOffset TrainedAt { get; }
}
