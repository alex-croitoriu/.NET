using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.SuggestPrice;
using CampusMarket.Infrastructure.Pricing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CampusMarket.IntegrationTests.Listings;

// The only tests that run ML.NET inside the API: they load the committed Models/ files instead of the fake.
// They check that the model loads and behaves sensibly, not exact prices, so they survive a retrain.
public sealed class PriceModelLoadingTests() : IntegrationTestBase(new CampusMarketApiFactory(useRealPriceModel: true))
{
    private const string Route = "/api/v1/listings/price-suggestion";
    private const decimal LaptopListPrice = 5000m;

    private static SuggestPriceRequest Laptop(ItemCondition condition, int ageInMonths = 12) =>
        new(ListingCategory.Laptop, condition, ageInMonths, new ListPriceRequest(LaptopListPrice, "RON"));

    [Fact]
    public void Given_CommittedModelFiles_When_ApiStarts_Then_LoadsTheModelWithItsMetadata()
    {
        var predictor = Factory.Services.GetRequiredService<IPricePredictor>();

        var metadata = ReadCommittedMetadata();
        var loaded = Assert.IsType<MlNetPricePredictor>(predictor);
        Assert.True(loaded.IsAvailable);
        Assert.Equal(PriceModelMetadata.RetainedShareTarget, metadata.Target);
        Assert.Equal((decimal)metadata.Rmse, loaded.RmseShare);
        Assert.Equal(metadata.DataSource, loaded.DataSource);
        Assert.Equal(metadata.TrainedAt, loaded.TrainedAt);
        Assert.Equal(5, loaded.MinSalesPerCategory); // appsettings.json
        Assert.Equal(metadata.SalesPerCategory["Laptop"], loaded.SalesPerCategory[ListingCategory.Laptop]);
    }

    [Fact]
    public async Task Given_SameLaptop_When_WornInsteadOfNew_Then_SuggestsALowerPrice()
    {
        AuthenticateAs(TestIds.MemberId);

        var asNew = await SuggestAsync(Laptop(ItemCondition.New));
        var worn = await SuggestAsync(Laptop(ItemCondition.Worn));

        Assert.True(worn.SuggestedPrice < asNew.SuggestedPrice,
            $"Worn {worn.SuggestedPrice} should be cheaper than New {asNew.SuggestedPrice}.");
    }

    [Fact]
    public async Task Given_SameLaptop_When_OlderInsteadOfNewer_Then_SuggestsALowerPrice()
    {
        AuthenticateAs(TestIds.MemberId);

        var newer = await SuggestAsync(Laptop(ItemCondition.Good, ageInMonths: 3));
        var older = await SuggestAsync(Laptop(ItemCondition.Good, ageInMonths: 48));

        Assert.True(older.SuggestedPrice < newer.SuggestedPrice,
            $"48 months ({older.SuggestedPrice}) should be cheaper than 3 months ({newer.SuggestedPrice}).");
    }

    [Fact]
    public async Task Given_ValidRequest_When_SuggestingWithTheRealModel_Then_ReturnsAPriceBelowListPriceWithRangeScaledToIt()
    {
        AuthenticateAs(TestIds.MemberId);
        var metadata = ReadCommittedMetadata();
        var spread = Math.Round((decimal)metadata.Rmse * LaptopListPrice, 2);

        var body = await SuggestAsync(Laptop(ItemCondition.Good));

        Assert.InRange(body.SuggestedPrice, 0.01m, LaptopListPrice);
        Assert.Equal(body.SuggestedPrice - spread, body.MinPrice);
        Assert.Equal(body.SuggestedPrice + spread, body.MaxPrice);
        Assert.Equal(SuggestionBasis.Model, body.Basis);
        Assert.Null(body.Warning);
        Assert.Equal(metadata.DataSource, body.ModelDataSource);
        Assert.Equal(metadata.TrainedAt, body.ModelTrainedAt);
    }

    private async Task<SuggestPriceResponse> SuggestAsync(SuggestPriceRequest request)
    {
        var response = await Client.PostAsJsonAsync(Route, request, Json);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadBodyAsync<SuggestPriceResponse>(response);
    }

    private PriceModelMetadata ReadCommittedMetadata()
    {
        var contentRoot = Factory.Services.GetRequiredService<IHostEnvironment>().ContentRootPath;
        var json = File.ReadAllText(Path.Combine(contentRoot, "Models", "price-model.json"));
        return JsonSerializer.Deserialize<PriceModelMetadata>(json)!;
    }
}
