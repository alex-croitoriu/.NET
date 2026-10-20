using CampusMarket.Domain.Common;

namespace CampusMarket.Domain.Listings;

public sealed record Money
{
    public const string DefaultCurrency = "RON";

    public decimal Amount { get; }
    public string Currency { get; }

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static Money Create (decimal amount, string currency = DefaultCurrency)
    {
        if (amount < 0)
            throw new DomainException("Amount cannot be negative.");

        var code = currency?.Trim() ?? string.Empty;
        if (code.Length != 3 || !code.All(char.IsLetter))
            throw new DomainException("Currency must be a 3-letter code such as RON or EUR.");

        return new Money(
            decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            code.ToUpperInvariant());
    }
}
