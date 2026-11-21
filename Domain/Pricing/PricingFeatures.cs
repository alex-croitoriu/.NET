using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;

namespace CampusMarket.Domain.Pricing;

public sealed record PricingFeatures
{
    public const int MaxAgeInMonths = 240;

    public ListingCategory Category { get; }
    public ItemCondition Condition { get; }
    public int AgeInMonths { get; }
    public Money ListPrice { get; }

    private PricingFeatures(ListingCategory category, ItemCondition condition, int ageInMonths, Money listPrice)
    {
        Category = category;
        Condition = condition;
        AgeInMonths = ageInMonths;
        ListPrice = listPrice;
    }

    public static Result<PricingFeatures> Create(
        ListingCategory category,
        ItemCondition condition,
        int ageInMonths,
        Money listPrice)
    {
        var validCategory = Guard.DefinedEnum(category, nameof(Category));
        if (validCategory.IsFailure)
            return validCategory.Error;

        var validCondition = Guard.DefinedEnum(condition, nameof(Condition));
        if (validCondition.IsFailure)
            return validCondition.Error;

        if (ageInMonths is < 0 or > MaxAgeInMonths)
            return PricingErrors.InvalidAge;
        
        if (listPrice.Currency != Money.DefaultCurrency)
            return PricingErrors.UnsupportedCurrency;

        if (listPrice.Amount <= 0)
            return PricingErrors.ListPriceNotPositive;

        return new PricingFeatures(validCategory.Value, validCondition.Value, ageInMonths, listPrice);
    }
}