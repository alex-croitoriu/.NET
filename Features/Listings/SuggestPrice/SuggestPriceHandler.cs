using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Pricing;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.SuggestPrice;

public sealed class SuggestPriceHandler(IPricePredictor predictor) : IQueryHandler<SuggestPriceQuery, SuggestPriceResponse>
{
    public static readonly decimal MinimumPrice = 0.01m;
    public const string Disclaimer = "Suggestion only – the seller sets the price.";
    public Task<Result<SuggestPriceResponse>> HandleAsync(
        SuggestPriceQuery query,
        CancellationToken cancellationToken) =>
        Task.FromResult(Suggest(query));

    private Result<SuggestPriceResponse> Suggest(SuggestPriceQuery query)
    {
        var listPrice = Money.Create(query.ListPriceAmount, query.ListPriceCurrency ?? Money.DefaultCurrency);
        if (listPrice.IsFailure)
            return listPrice.Error;

        var features = PricingFeatures.Create(query.Category, query.Condition, query.AgeInMonths, listPrice.Value);
        if (features.IsFailure)
            return features.Error;

        if (!predictor.IsAvailable)
            return PricingErrors.ModelUnavailable;

        // A second-hand item is never suggested above what it cost new, whatever the model predicts.
        var newPrice = listPrice.Value.Amount;
        var suggested = Math.Min(AtLeastMinimum(predictor.Predict(features.Value).Price), newPrice);
        // The model's error is a share of the list price, so the range scales with the item.
        var spread = predictor.RmseShare * newPrice;

        var sales = predictor.SalesPerCategory.GetValueOrDefault(query.Category);
        var isColdStart = sales < predictor.MinSalesPerCategory;

        return new SuggestPriceResponse(
            suggested,
            AtLeastMinimum(suggested - spread),
            Math.Min(Round(suggested + spread), newPrice),
            listPrice.Value.Currency,
            isColdStart ? SuggestionBasis.ColdStart : SuggestionBasis.Model,
            isColdStart ? ColdStartWarning(query.Category, sales) : null,
            predictor.DataSource,
            predictor.TrainedAt,
            Disclaimer);
    }

    private string ColdStartWarning(ListingCategory category, int sales) =>
        $"The model was trained on only {sales} {category} sales (at least {predictor.MinSalesPerCategory} are needed), so this suggestion is a rough guess.";

    private static decimal Round(decimal amount) => decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

    private static decimal AtLeastMinimum(decimal amount) => Math.Max(MinimumPrice, Round(amount));
}
