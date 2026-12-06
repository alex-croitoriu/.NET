using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Pricing;

namespace CampusMarket.Features.Listings.SuggestPrice;
public interface IPricePredictor
{
    bool IsAvailable { get; }
    PricePrediction Predict(PricingFeatures features);
    // The model's test RMSE as a share of the list price: the range is ± RmseShare × list price,
    // so it scales with the item (a few RON for a problem set, hundreds for a laptop).
    decimal RmseShare { get; }
    IReadOnlyDictionary<ListingCategory, int> SalesPerCategory { get; }
    int MinSalesPerCategory { get; }
    string DataSource { get; }

    DateTimeOffset TrainedAt { get; }
}
