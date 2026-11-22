using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Pricing;

namespace CampusMarket.UnitTests.Domain.Pricing;

public sealed class PricingFeaturesTests
{
    private static Result<PricingFeatures> Create(
        ListingCategory category = ListingCategory.Laptop,
        ItemCondition condition = ItemCondition.Good,
        int ageInMonths = 24,
        Money? listPrice = null) =>
        PricingFeatures.Create(category, condition, ageInMonths, listPrice ?? Money.Create(3000m).Value);

    [Fact]
    public void Given_ValidInput_When_Creating_Then_ReturnsFeatures()
    {
        var result = Create();

        result.IsSuccess.Should().BeTrue();
        result.Value.Category.Should().Be(ListingCategory.Laptop);
        result.Value.Condition.Should().Be(ItemCondition.Good);
        result.Value.AgeInMonths.Should().Be(24);
        result.Value.ListPrice.Should().Be(Money.Create(3000m).Value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(PricingFeatures.MaxAgeInMonths)]
    public void Given_AgeOnTheBoundary_When_Creating_Then_Succeeds(int age)
    {
        Create(ageInMonths: age).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_UndefinedCategory_When_Creating_Then_ReturnsValidation()
    {
        var result = Create(category: (ListingCategory)99);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Category has an invalid value.");
    }

    [Fact]
    public void Given_UndefinedCondition_When_Creating_Then_ReturnsValidation()
    {
        var result = Create(condition: (ItemCondition)99);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Condition has an invalid value.");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(PricingFeatures.MaxAgeInMonths + 1)]
    public void Given_AgeOutOfRange_When_Creating_Then_ReturnsInvalidAge(int age)
    {
        var result = Create(ageInMonths: age);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(PricingErrors.InvalidAge);
        result.Error!.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_NonRonCurrency_When_Creating_Then_ReturnsUnsupportedCurrency()
    {
        var result = Create(listPrice: Money.Create(500m, "EUR").Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(PricingErrors.UnsupportedCurrency);
        result.Error!.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_ZeroListPrice_When_Creating_Then_ReturnsListPriceNotPositive()
    {
        var result = Create(listPrice: Money.Create(0m).Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(PricingErrors.ListPriceNotPositive);
        result.Error!.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_ModelUnavailableError_When_ReadingType_Then_TypeIsUnavailable()
    {
        PricingErrors.ModelUnavailable.Type.Should().Be(ErrorType.Unavailable);
    }
}
