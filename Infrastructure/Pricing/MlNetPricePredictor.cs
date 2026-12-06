using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Pricing;
using CampusMarket.Features.Listings.SuggestPrice;
using Microsoft.Extensions.ObjectPool;
using Microsoft.ML;

namespace CampusMarket.Infrastructure.Pricing;

// The trained FastTree model (Models/price-model.zip) and its metrics (Models/price-model.json).
// The model predicts the share of the list price an item resells for; the price is that share × list price.
// Registered as a Singleton, so the model is loaded once. A PredictionEngine is not thread-safe,
// so every prediction rents one from a pool instead of sharing a single engine across requests.
public sealed class MlNetPricePredictor : IPricePredictor
{
    private readonly ObjectPool<PredictionEngine<PriceModelInput, PriceModelOutput>> _engines;

    public MlNetPricePredictor(MLContext ml, ITransformer model, PriceModelMetadata metadata, int minSalesPerCategory)
    {
        _engines = new DefaultObjectPoolProvider().Create(new PredictionEnginePolicy(ml, model));
        RmseShare = (decimal)metadata.Rmse;
        SalesPerCategory = ToCategories(metadata.SalesPerCategory);
        MinSalesPerCategory = minSalesPerCategory;
        DataSource = metadata.DataSource;
        TrainedAt = metadata.TrainedAt;
    }

    public bool IsAvailable => true;

    public decimal RmseShare { get; }

    public IReadOnlyDictionary<ListingCategory, int> SalesPerCategory { get; }

    public int MinSalesPerCategory { get; }

    public string DataSource { get; }

    public DateTimeOffset TrainedAt { get; }

    public PricePrediction Predict(PricingFeatures features)
    {
        var engine = _engines.Get();
        try
        {
            var output = engine.Predict(ToModelInput(features));
            var share = (decimal)Math.Clamp(output.Score, 0f, 1f);
            return new PricePrediction(share * features.ListPrice.Amount);
        }
        finally
        {
            _engines.Return(engine);
        }
    }

    // The model was trained on strings and floats (see PriceModelInput); the enum names are the category values.
    private static PriceModelInput ToModelInput(PricingFeatures features) => PriceModelInput.ForItem(
        features.Category.ToString(),
        features.Condition.ToString(),
        features.AgeInMonths,
        (float)features.ListPrice.Amount);

    // A category missing from the metadata counts as 0 sales (cold start); unknown names are ignored.
    private static Dictionary<ListingCategory, int> ToCategories(IReadOnlyDictionary<string, int> salesPerCategory) =>
        Enum.GetValues<ListingCategory>().ToDictionary(
            category => category,
            category => salesPerCategory.GetValueOrDefault(category.ToString()));

    private sealed class PredictionEnginePolicy(MLContext ml, ITransformer model)
        : PooledObjectPolicy<PredictionEngine<PriceModelInput, PriceModelOutput>>
    {
        public override PredictionEngine<PriceModelInput, PriceModelOutput> Create() =>
            ml.Model.CreatePredictionEngine<PriceModelInput, PriceModelOutput>(model);

        public override bool Return(PredictionEngine<PriceModelInput, PriceModelOutput> engine) => true;
    }
}
