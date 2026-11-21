using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;

namespace CampusMarket.Domain.Pricing;

public static class PricingErrors
{
    public static readonly Error InvalidAge =
        Error.Validation($"Age must be between 0 and {PricingFeatures.MaxAgeInMonths} months.");

    public static readonly Error ListPriceNotPositive =
        Error.Validation("List price must be greater than zero.");

    public static readonly Error UnsupportedCurrency =
        Error.Validation($"Only {Money.DefaultCurrency} is supported for price suggestions.");

    public static readonly Error ModelUnavailable =
        Error.Unavailable("The price suggestion model is not available.");
}