using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;

namespace CampusMarket.UnitTests.Domain.Listings;

public sealed class MoneyTests
{
    [Fact]
    public void Given_AmountWithThreeDecimalsAndPaddedLowercaseCurrency_When_Creating_Then_AmountIsRoundedAndCurrencyNormalized()
    {
        var money = Money.Create(12.345m, " eur ").Value;

        money.Amount.Should().Be(12.35m);
        money.Currency.Should().Be("EUR");
    }

    [Fact]
    public void Given_NoCurrency_When_Creating_Then_CurrencyIsRon()
    {
        var money = Money.Create(10m).Value;

        money.Currency.Should().Be("RON");
    }

    [Fact]
    public void Given_ZeroAmount_When_Creating_Then_AmountIsZero()
    {
        var money = Money.Create(0m).Value;

        money.Amount.Should().Be(0m);
    }

    [Fact]
    public void Given_NegativeAmount_When_Creating_Then_ReturnsValidation()
    {
        var result = Money.Create(-0.01m);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Amount cannot be negative.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("EU")]
    [InlineData("EURO")]
    [InlineData("R0N")]
    public void Given_InvalidCurrency_When_Creating_Then_ReturnsValidation(string? currency)
    {
        var result = Money.Create(10m, currency!);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Currency must be a 3-letter code such as RON or EUR.");
    }
}
