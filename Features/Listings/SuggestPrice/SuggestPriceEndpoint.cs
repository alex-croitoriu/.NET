using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Pricing;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Features.Listings.SuggestPrice;

public static class SuggestPriceEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/price-suggestion", Handle)
        .WithName("SuggestPrice")
        .WithSummary("Suggest a price for an item")
        .WithDescription($"Suggests a selling price and a range from the item's category, condition, age in months (0 to {PricingFeatures.MaxAgeInMonths}) and list price, i.e. what it cost new. Only {Money.DefaultCurrency} is supported; `listPrice.currency` defaults to it. The suggestion and the top of the range are never above the list price. Nothing is saved: the seller still sets the price. `basis` is `ColdStart`, with a `warning`, when the model saw few sales of that category. 503 when the price model is not loaded.")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<Results<Ok<SuggestPriceResponse>, ProblemHttpResult>> Handle(
        SuggestPriceRequest request,
        IQueryHandler<SuggestPriceQuery, SuggestPriceResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new SuggestPriceQuery(
            request.Category, request.Condition, request.AgeInMonths,
            request.ListPrice?.Amount ?? 0m, request.ListPrice?.Currency), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        return TypedResults.Ok(result.Value);
    }
}
