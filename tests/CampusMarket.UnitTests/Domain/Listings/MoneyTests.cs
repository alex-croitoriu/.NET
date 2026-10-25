using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;

namespace CampusMarket.UnitTests.Domain.Listings;

public sealed class MoneyTests
{
    [Fact]
    public void Given_AmountWithThreeDecimalsAndPaddedLowercaseCurrency_When_Creating_Then_AmountIsRoundedAndCurrencyNormalized()
    {
        var money = Money.Create(12.345m, " eur ");

        money.Amount.Should().Be(12.35m);
        money.Currency.Should().Be("EUR");
    }

    [Fact]
    public void Given_NoCurrency_When_Creating_Then_CurrencyIsRon()
    {
        var money = Money.Create(10m);

        money.Currency.Should().Be("RON");
    }

    [Fact]
    public void Given_ZeroAmount_When_Creating_Then_AmountIsZero()
    {
        var money = Money.Create(0m);

        money.Amount.Should().Be(0m);
    }

    [Fact]
    public void Given_NegativeAmount_When_Creating_Then_ThrowsDomainException()
    {
        var act = () => Money.Create(-0.01m);

        act.Should().Throw<DomainException>().WithMessage("Amount cannot be negative.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("EU")]
    [InlineData("EURO")]
    [InlineData("R0N")]
    public void Given_InvalidCurrency_When_Creating_Then_ThrowsDomainException(string? currency)
    {
        var act = () => Money.Create(10m, currency!);

        act.Should().Throw<DomainException>().WithMessage("Currency must be a 3-letter code such as RON or EUR.");
    }
}
