using System.Net;
using System.Net.Http.Json;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.SuggestPrice;
using CampusMarket.Infrastructure.Pricing;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMarket.IntegrationTests.Listings;

// The real pricing registration pointed at a model file that doesn't exist: the API must still start.
public sealed class MissingPriceModelTests()
    : IntegrationTestBase(new CampusMarketApiFactory(useRealPriceModel: true, priceModelPath: "Models/missing-model.zip"))
{
    [Fact]
    public void Given_MissingModelFile_When_ApiStarts_Then_FallsBackToTheUnavailablePredictor()
    {
        var predictor = Factory.Services.GetRequiredService<IPricePredictor>();

        Assert.IsType<UnavailablePricePredictor>(predictor);
        Assert.False(predictor.IsAvailable);
    }

    [Fact]
    public async Task Given_MissingModelFile_When_SuggestingPrice_Then_Returns503()
    {
        AuthenticateAs(TestIds.MemberId);
        var request = new SuggestPriceRequest(
            ListingCategory.Laptop, ItemCondition.Good, 12, new ListPriceRequest(5000m, "RON"));

        var response = await Client.PostAsJsonAsync("/api/v1/listings/price-suggestion", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.ServiceUnavailable, "Service unavailable",
            "The price suggestion model is not available.");
    }
}
