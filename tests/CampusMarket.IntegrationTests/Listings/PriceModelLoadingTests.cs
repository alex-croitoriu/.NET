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

    // The corner the first model got wrong: a new 50 RON problem set was suggested 323 RON. The handler caps
    // the suggestion at the list price, so "below 50", not "at most 50", is what shows the model itself is sane.
    [Fact]
    public async Task Given_NewProblemSetListedAt50_When_Suggesting_Then_AtMost50()
    {
        AuthenticateAs(TestIds.MemberId);

        var body = await SuggestAsync(Item(ListingCategory.ProblemSet, ItemCondition.New, 0, 50m));

        Assert.True(body.SuggestedPrice < 50m, $"A new 50 RON problem set was suggested {body.SuggestedPrice} RON.");
        Assert.True(body.MaxPrice <= 50m, $"The range reaches {body.MaxPrice} RON, above the 50 RON list price.");
    }

    [Theory]
    [MemberData(nameof(Categories))]
    public async Task Given_SameItemOlder_When_Suggesting_Then_NotMoreExpensive(ListingCategory category, decimal listPrice)
    {
        AuthenticateAs(TestIds.MemberId);

        var brandNew = await SuggestAsync(Item(category, ItemCondition.New, 0, listPrice));
        var yearOld = await SuggestAsync(Item(category, ItemCondition.New, 12, listPrice));

        Assert.True(yearOld.SuggestedPrice <= brandNew.SuggestedPrice,
            $"{category}: 12 months ({yearOld.SuggestedPrice}) should not cost more than 0 months ({brandNew.SuggestedPrice}).");
    }

    // The first model barely reacted to the list price (10 RON gave 301, 50 RON gave 323), and a price in RON can't go
    // past the prices it was trained on (a 10000 RON laptop got 3023 against 2452 at 5000). A share × list price can.
    [Theory]
    [MemberData(nameof(Categories))]
    public async Task Given_DoubleTheListPrice_When_Suggesting_Then_SuggestionRisesByAtLeastHalf(ListingCategory category, decimal listPrice)
    {
        AuthenticateAs(TestIds.MemberId);

        var cheaper = await SuggestAsync(Item(category, ItemCondition.Good, 6, listPrice));
        var dearer = await SuggestAsync(Item(category, ItemCondition.Good, 6, listPrice * 2));

        Assert.True(dearer.SuggestedPrice >= cheaper.SuggestedPrice * 1.5m,
            $"{category}: doubling the list price from {listPrice} to {listPrice * 2} moved the suggestion only from {cheaper.SuggestedPrice} to {dearer.SuggestedPrice}.");
    }

    // At 0 months, where the first model suggested 94 RON for a Good problem set and 323 RON for a New one.
    [Theory]
    [MemberData(nameof(Categories))]
    public async Task Given_WornInsteadOfNew_When_Suggesting_Then_NotMoreExpensive(ListingCategory category, decimal listPrice)
    {
        AuthenticateAs(TestIds.MemberId);

        var asNew = await SuggestAsync(Item(category, ItemCondition.New, 0, listPrice));
        var good = await SuggestAsync(Item(category, ItemCondition.Good, 0, listPrice));
        var worn = await SuggestAsync(Item(category, ItemCondition.Worn, 0, listPrice));

        Assert.True(worn.SuggestedPrice <= good.SuggestedPrice && good.SuggestedPrice <= asNew.SuggestedPrice,
            $"{category}: expected Worn ({worn.SuggestedPrice}) <= Good ({good.SuggestedPrice}) <= New ({asNew.SuggestedPrice}).");
    }

    // The first model added ± one RMSE in RON (about 100) to everything, so a problem set's range was as wide as a
    // laptop's. With the error as a share of the list price, 100 times the price gives about 100 times the range.
    [Fact]
    public async Task Given_ProblemSetAndLaptop_When_Suggesting_Then_RangeScalesWithListPrice()
    {
        AuthenticateAs(TestIds.MemberId);

        var problemSet = await SuggestAsync(Item(ListingCategory.ProblemSet, ItemCondition.Good, 12, 50m));
        var laptop = await SuggestAsync(Item(ListingCategory.Laptop, ItemCondition.Good, 12, LaptopListPrice));

        var problemSetWidth = problemSet.MaxPrice - problemSet.MinPrice;
        var laptopWidth = laptop.MaxPrice - laptop.MinPrice;
        Assert.True(problemSetWidth * 10 < laptopWidth,
            $"The problem set's range ({problemSetWidth} RON) should be far narrower than the laptop's ({laptopWidth} RON).");
    }

    // One typical list price per category, inside the range the model was trained on.
    public static TheoryData<ListingCategory, decimal> Categories => new()
    {
        { ListingCategory.Textbook, 100m },
        { ListingCategory.ProblemSet, 50m },
        { ListingCategory.Laptop, LaptopListPrice },
        { ListingCategory.LabEquipment, 400m },
        { ListingCategory.Other, 200m }
    };

    private static SuggestPriceRequest Item(ListingCategory category, ItemCondition condition, int ageInMonths, decimal listPrice) =>
        new(category, condition, ageInMonths, new ListPriceRequest(listPrice, "RON"));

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
