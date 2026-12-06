using System.Text.Json;
using CampusMarket.Features.Listings.SuggestPrice;
using Microsoft.Extensions.Options;
using Microsoft.ML;

namespace CampusMarket.Infrastructure.Pricing;

public static class PricingServiceCollectionExtensions
{
    public static IServiceCollection AddPricing(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<PricingOptions>()
            .Bind(configuration.GetSection(PricingOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.ModelPath), "Pricing:ModelPath is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.MetadataPath), "Pricing:MetadataPath is required.")
            .Validate(o => o.MinSalesPerCategory > 0, "Pricing:MinSalesPerCategory must be greater than zero.")
            .ValidateOnStart();

        // The paths are only known once the content root is, so the model is loaded here rather than through
        // PredictionEnginePool.FromFile, which needs the path at registration time.
        services.AddSingleton<IPricePredictor>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<PricingOptions>>().Value;
            var contentRoot = sp.GetRequiredService<IHostEnvironment>().ContentRootPath;
            var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(PricingServiceCollectionExtensions));

            return Load(
                Path.GetFullPath(options.ModelPath, contentRoot),
                Path.GetFullPath(options.MetadataPath, contentRoot),
                options.MinSalesPerCategory,
                logger);
        });

        return services;
    }

    // Missing files are expected (the model was never trained on this machine): the API still starts and
    // SuggestPrice answers 503. A file that exists but can't be read is a broken deployment and fails loudly.
    private static IPricePredictor Load(string modelPath, string metadataPath, int minSalesPerCategory, ILogger logger)
    {
        var missing = new[] { modelPath, metadataPath }.Where(path => !File.Exists(path)).ToList();
        if (missing.Count > 0)
        {
            logger.LogWarning(
                "Price model not loaded, missing {Files}. POST /api/v1/listings/price-suggestion will answer 503 " +
                "until the model is trained (tools/CampusMarket.PriceTrainer) and the API restarted.",
                string.Join(", ", missing));
            return new UnavailablePricePredictor();
        }

        var metadata = JsonSerializer.Deserialize<PriceModelMetadata>(File.ReadAllText(metadataPath))
                       ?? throw new InvalidOperationException($"The price model metadata {metadataPath} is empty.");

        // A model trained for another target (an older model predicted the sold price in RON) would give wrong
        // prices with this code, so treat it as missing: the API starts and SuggestPrice answers 503.
        if (metadata.Target != PriceModelMetadata.RetainedShareTarget)
        {
            logger.LogWarning(
                "Price model not loaded: {MetadataPath} has target {Target}, this API needs {ExpectedTarget}. " +
                "POST /api/v1/listings/price-suggestion will answer 503 until the model is retrained " +
                "(tools/CampusMarket.PriceTrainer) and the API restarted.",
                metadataPath, metadata.Target ?? "(none)", PriceModelMetadata.RetainedShareTarget);
            return new UnavailablePricePredictor();
        }

        var ml = new MLContext();
        var model = ml.Model.Load(modelPath, out _);

        logger.LogInformation(
            "Price model loaded from {ModelPath} ({DataSource} data, {RowCount} rows, trained {TrainedAt:O}, RMSE {Rmse} of the list price).",
            modelPath, metadata.DataSource, metadata.RowCount, metadata.TrainedAt, metadata.Rmse);

        return new MlNetPricePredictor(ml, model, metadata, minSalesPerCategory);
    }
}
