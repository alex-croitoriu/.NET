namespace CampusMarket.Infrastructure.Pricing;

// What the price model reads. The trainer and the API both build it through ForItem, so the features are
// computed the same way when training and when predicting.
public sealed class PriceModelInput
{
    public string Category { get; set; } = string.Empty;

    public string Condition { get; set; } = string.Empty;

    public float AgeMonths { get; set; }

    // log(list price): one feature for cheap and expensive items, in case they lose value at different rates.
    public float LogListPrice { get; set; }

    // Label: the share of the list price the item sold for (sold price ÷ list price, 0 to 1).
    // Set by the trainer only; the API predicts it, so it leaves it at 0.
    public float RetainedShare { get; set; }

    public static PriceModelInput ForItem(string category, string condition, float ageMonths, float listPrice)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(listPrice);

        return new PriceModelInput
        {
            Category = category,
            Condition = condition,
            AgeMonths = ageMonths,
            LogListPrice = MathF.Log(listPrice)
        };
    }
}
