using System.Net;
using System.Net.Http.Json;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.SuggestPrice;
using CampusMarket.Infrastructure.Pricing;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMarket.IntegrationTests.Listings;

// The real model next to the metadata of a model trained before the RetainedShare target (it predicted the sold
// price in RON and its metadata has no Target): the API must refuse it rather than give wrong prices.
public sealed class OutdatedPriceModelTests()
    : IntegrationTestBase(new CampusMarketApiFactory(useRealPriceModel: true, priceMetadataPath: OutdatedMetadataPath))
{
    private static readonly string OutdatedMetadataPath =
        Path.Combine(AppContext.BaseDirectory, "Listings", "Fixtures", "price-model-before-retained-share.json");

    [Fact]
    public void Given_MetadataWithoutRetainedShareTarget_When_ApiStarts_Then_FallsBackToTheUnavailablePredictor()
    {
        var predictor = Factory.Services.GetRequiredService<IPricePredictor>();

        Assert.True(File.Exists(OutdatedMetadataPath));
        Assert.IsType<UnavailablePricePredictor>(predictor);
        Assert.False(predictor.IsAvailable);
    }

    [Fact]
    public async Task Given_MetadataWithoutRetainedShareTarget_When_SuggestingPrice_Then_Returns503()
    {
        AuthenticateAs(TestIds.MemberId);
        var request = new SuggestPriceRequest(
            ListingCategory.Laptop, ItemCondition.Good, 12, new ListPriceRequest(5000m, "RON"));

        var response = await Client.PostAsJsonAsync("/api/v1/listings/price-suggestion", request, Json);

        await AssertProblemAsync(response, HttpStatusCode.ServiceUnavailable, "Service unavailable",
            "The price suggestion model is not available.");
    }
}
