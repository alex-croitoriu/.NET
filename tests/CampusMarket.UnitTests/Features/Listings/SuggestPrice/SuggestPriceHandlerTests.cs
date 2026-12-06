using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Pricing;
using CampusMarket.Features.Listings.SuggestPrice;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.SuggestPrice;

public sealed class SuggestPriceHandlerTests
{
    private readonly FakePricePredictor _predictor = new();
    private readonly SuggestPriceHandler _handler;

    public SuggestPriceHandlerTests() => _handler = new SuggestPriceHandler(_predictor);

    private static SuggestPriceQuery ValidQuery(
        ListingCategory category = ListingCategory.Laptop, decimal amount = 3000m, string? currency = "RON") =>
        new(category, ItemCondition.Good, 12, amount, currency);

    [Fact]
    public async Task Given_ValidInput_When_SuggestingPrice_Then_ReturnsRoundedSuggestionWithRange()
    {
        _predictor.PredictedPrice = 1234.567m;
        _predictor.RmseShare = 0.0325m;

        var result = await _handler.HandleAsync(ValidQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new SuggestPriceResponse(
            1234.57m, 1137.07m, 1332.07m, "RON", SuggestionBasis.Model, null,
            "synthetic", FakePricePredictor.DefaultTrainedAt, "Suggestion only – the seller sets the price."));
        result.Value.ModelDataSource.Should().Be("synthetic");
        result.Value.ModelTrainedAt.Should().Be(FakePricePredictor.DefaultTrainedAt);
    }

    [Fact]
    public async Task Given_ValidInput_When_SuggestingPrice_Then_PredictorReceivesTheFeatures()
    {
        var query = new SuggestPriceQuery(ListingCategory.Textbook, ItemCondition.Worn, 30, 120.456m, "ron");

        await _handler.HandleAsync(query, CancellationToken.None);

        var expected = PricingFeatures.Create(
            ListingCategory.Textbook, ItemCondition.Worn, 30, Money.Create(120.46m, "RON").Value).Value;
        _predictor.Calls.Should().ContainSingle().Which.Should().Be(expected);
    }

    [Fact]
    public async Task Given_NoCurrency_When_SuggestingPrice_Then_UsesRon()
    {
        var result = await _handler.HandleAsync(ValidQuery(currency: null), CancellationToken.None);

        result.Value.Currency.Should().Be("RON");
        _predictor.Calls.Single().ListPrice.Currency.Should().Be("RON");
    }

    [Fact]
    public async Task Given_SameRmseShare_When_SuggestingForCheaperItem_Then_RangeIsNarrowerInProportion()
    {
        _predictor.RmseShare = 0.1m;
        _predictor.PredictedPrice = 1500m;
        var laptop = await _handler.HandleAsync(ValidQuery(amount: 3000m), CancellationToken.None);
        _predictor.PredictedPrice = 25m;
        var problemSet = await _handler.HandleAsync(ValidQuery(ListingCategory.ProblemSet, amount: 50m), CancellationToken.None);

        laptop.Value.MinPrice.Should().Be(1200m);
        laptop.Value.MaxPrice.Should().Be(1800m);
        problemSet.Value.MinPrice.Should().Be(20m);
        problemSet.Value.MaxPrice.Should().Be(30m);
    }

    [Fact]
    public async Task Given_PredictionSmallerThanSpread_When_SuggestingPrice_Then_MinPriceIsClampedToOneCent()
    {
        _predictor.PredictedPrice = 50m;
        _predictor.RmseShare = 0.05m;

        var result = await _handler.HandleAsync(ValidQuery(), CancellationToken.None);

        result.Value.SuggestedPrice.Should().Be(50m);
        result.Value.MinPrice.Should().Be(0.01m);
        result.Value.MaxPrice.Should().Be(200m);
    }

    [Fact]
    public async Task Given_NegativePrediction_When_SuggestingPrice_Then_SuggestedAndMinPriceAreOneCent()
    {
        _predictor.PredictedPrice = -20m;
        _predictor.RmseShare = 0.05m;

        var result = await _handler.HandleAsync(ValidQuery(), CancellationToken.None);

        result.Value.SuggestedPrice.Should().Be(0.01m);
        result.Value.MinPrice.Should().Be(0.01m);
        result.Value.MaxPrice.Should().Be(150.01m);
    }

    [Fact]
    public async Task Given_PredictionAboveListPrice_When_Suggesting_Then_SuggestionIsCappedAtListPrice()
    {
        _predictor.PredictedPrice = 323m;
        _predictor.RmseShare = 0.1m;

        var result = await _handler.HandleAsync(ValidQuery(ListingCategory.ProblemSet, amount: 50m), CancellationToken.None);

        result.Value.SuggestedPrice.Should().Be(50m);
        result.Value.MinPrice.Should().Be(45m);
        result.Value.MaxPrice.Should().Be(50m);
    }

    [Fact]
    public async Task Given_PredictionBelowListPrice_When_Suggesting_Then_SuggestionIsUnchanged()
    {
        _predictor.PredictedPrice = 30m;
        _predictor.RmseShare = 0.1m;

        var result = await _handler.HandleAsync(ValidQuery(ListingCategory.ProblemSet, amount: 50m), CancellationToken.None);

        result.Value.SuggestedPrice.Should().Be(30m);
        result.Value.MinPrice.Should().Be(25m);
        result.Value.MaxPrice.Should().Be(35m);
    }

    [Fact]
    public async Task Given_PredictionPlusRmseAboveListPrice_When_Suggesting_Then_MaxPriceIsCappedAtListPrice()
    {
        _predictor.PredictedPrice = 48m;
        _predictor.RmseShare = 0.1m;

        var result = await _handler.HandleAsync(ValidQuery(ListingCategory.ProblemSet, amount: 50m), CancellationToken.None);

        result.Value.SuggestedPrice.Should().Be(48m);
        result.Value.MinPrice.Should().Be(43m);
        result.Value.MaxPrice.Should().Be(50m);
    }

    [Fact]
    public async Task Given_UnavailableModel_When_SuggestingPrice_Then_ReturnsModelUnavailable()
    {
        _predictor.IsAvailable = false;

        var result = await _handler.HandleAsync(ValidQuery(), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(PricingErrors.ModelUnavailable);
        result.Error!.Type.Should().Be(ErrorType.Unavailable);
        result.Error.Message.Should().Be("The price suggestion model is not available.");
        _predictor.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_FewSalesOfCategory_When_SuggestingPrice_Then_ReturnsColdStartWithWarning()
    {
        _predictor.Sales[ListingCategory.Laptop] = 2;

        var result = await _handler.HandleAsync(ValidQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.SuggestedPrice.Should().Be(1500m);
        result.Value.Basis.Should().Be(SuggestionBasis.ColdStart);
        result.Value.Warning.Should().Be(
            "The model was trained on only 2 Laptop sales (at least 5 are needed), so this suggestion is a rough guess.");
    }

    [Fact]
    public async Task Given_CategoryMissingFromTrainingSales_When_SuggestingPrice_Then_ReturnsColdStart()
    {
        _predictor.Sales.Remove(ListingCategory.Laptop);

        var result = await _handler.HandleAsync(ValidQuery(), CancellationToken.None);

        result.Value.Basis.Should().Be(SuggestionBasis.ColdStart);
        result.Value.Warning.Should().Be(
            "The model was trained on only 0 Laptop sales (at least 5 are needed), so this suggestion is a rough guess.");
    }

    [Fact]
    public async Task Given_ExactlyMinSalesOfCategory_When_SuggestingPrice_Then_ReturnsModelBasis()
    {
        _predictor.Sales[ListingCategory.Laptop] = 5;

        var result = await _handler.HandleAsync(ValidQuery(), CancellationToken.None);

        result.Value.Basis.Should().Be(SuggestionBasis.Model);
        result.Value.Warning.Should().BeNull();
    }

    [Theory]
    [InlineData(99, 1, 12, 3000.0, "RON", "Category has an invalid value.")]
    [InlineData(2, 99, 12, 3000.0, "RON", "Condition has an invalid value.")]
    [InlineData(2, 1, -1, 3000.0, "RON", "Age must be between 0 and 240 months.")]
    [InlineData(2, 1, 241, 3000.0, "RON", "Age must be between 0 and 240 months.")]
    [InlineData(2, 1, 12, 0.0, "RON", "List price must be greater than zero.")]
    [InlineData(2, 1, 12, -5.0, "RON", "Amount cannot be negative.")]
    [InlineData(2, 1, 12, 3000.0, "EUR", "Only RON is supported for price suggestions.")]
    [InlineData(2, 1, 12, 3000.0, "EURO", "Currency must be a 3-letter code such as RON or EUR.")]
    public async Task Given_InvalidInput_When_SuggestingPrice_Then_ReturnsValidationErrorWithoutPredicting(
        int category, int condition, int ageInMonths, double amount, string currency, string message)
    {
        var query = new SuggestPriceQuery(
            (ListingCategory)category, (ItemCondition)condition, ageInMonths, (decimal)amount, currency);

        var result = await _handler.HandleAsync(query, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be(message);
        _predictor.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_InvalidInputAndUnavailableModel_When_SuggestingPrice_Then_ReturnsValidationError()
    {
        _predictor.IsAvailable = false;
        var query = new SuggestPriceQuery(ListingCategory.Laptop, ItemCondition.Good, 241, 3000m, "RON");

        var result = await _handler.HandleAsync(query, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Age must be between 0 and 240 months.");
    }
}
