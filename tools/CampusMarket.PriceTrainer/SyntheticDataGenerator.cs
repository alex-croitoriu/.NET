using System.Globalization;
using System.Text;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Pricing;
using CampusMarket.Infrastructure.Pricing;

namespace CampusMarket.PriceTrainer;

public static class SyntheticDataGenerator
{
    public const string Header = "Category,Condition,AgeMonths,ListPrice,SoldPrice,Source";
    
    public const double MeanAgeInMonths = 24;

    public const double ResidualValue = 0.2;

    public const double NoiseLevel = 0.15;

    public const double MinSoldPrice = 1;

    public static IReadOnlyList<PriceModelInput> Generate(int rows, int seed)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);
        
        var random = new Random(seed);
        var categories = Enum.GetValues<ListingCategory>();
        var conditions = Enum.GetValues<ItemCondition>();
        var result = new List<PriceModelInput>(rows);

        for (var i = 0; i < rows; i++)
        {
            var category = categories[random.Next(categories.Length)];
            var condition = conditions[random.Next(conditions.Length)];
            var ageInMonths = SampleAgeInMonths(random);

            var (minListPrice, maxListPrice) = ListPriceRange(category);
            var listPrice = Math.Round(minListPrice + random.NextDouble() * (maxListPrice - minListPrice), 2);

            var noise = (random.NextDouble() * 2 - 1) * NoiseLevel;
            var soldPrice = ExpectedSoldPrice(category, condition, ageInMonths, listPrice) * (1 + noise);
            soldPrice = Math.Max(MinSoldPrice, Math.Round(soldPrice, 2));

            result.Add(new PriceModelInput
            {
                Category = category.ToString(),
                Condition = condition.ToString(),
                AgeMonths = ageInMonths,
                ListPrice = (float)listPrice,
                SoldPrice = (float)soldPrice
            });
        }

        return result;
    }
    
    public static double ExpectedSoldPrice(
        ListingCategory category,
        ItemCondition condition,
        int ageInMonths,
        double listPrice) =>
        listPrice
        * ConditionFactor(condition)
        * CategoryFactor(category)
        * AgeFactor(category, ageInMonths);

    public static double AgeFactor(ListingCategory category, int ageInMonths) =>
        ResidualValue + (1 - ResidualValue) * Math.Exp(-MonthlyDepreciation(category) * ageInMonths);

    public static int SampleAgeInMonths(Random random)
    {
        var age = -MeanAgeInMonths * Math.Log(1 - random.NextDouble());
        return (int)Math.Min(Math.Round(age), PricingFeatures.MaxAgeInMonths);
    }

    public static double MonthlyDepreciation(ListingCategory category) => category switch
    {
        ListingCategory.Laptop => 0.025,
        ListingCategory.ProblemSet => 0.015,
        ListingCategory.Other => 0.015,
        ListingCategory.Textbook => 0.012,
        ListingCategory.LabEquipment => 0.008,
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Add a depreciation rate for this category.")
    };

    public static void WriteCsv(string path, IEnumerable<PriceModelInput> rows)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        using var writer = new StreamWriter(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.NewLine = "\n";
        writer.WriteLine(Header);

        foreach (var row in rows)
        {
            writer.WriteLine(string.Join(',',
                row.Category,
                row.Condition,
                Format(row.AgeMonths),
                Format(row.ListPrice),
                Format(row.SoldPrice),
                PriceModelMetadata.Synthetic));
        }
    }

    
    public static (double Min, double Max) ListPriceRange(ListingCategory category) => category switch
    {
        ListingCategory.Textbook => (30, 200),
        ListingCategory.ProblemSet => (10, 50),
        ListingCategory.Laptop => (2000, 8000),
        ListingCategory.LabEquipment => (50, 800),
        ListingCategory.Other => (20, 500),
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Add a list price range for this category.")
    };

    
    public static double ConditionFactor(ItemCondition condition) => condition switch
    {
        ItemCondition.New => 0.9,
        ItemCondition.Good => 0.7,
        ItemCondition.Worn => 0.5,
        _ => throw new ArgumentOutOfRangeException(nameof(condition), condition, "Add a factor for this condition.")
    };

    
    public static double CategoryFactor(ListingCategory category) => category switch
    {
        ListingCategory.Laptop => 0.75,
        ListingCategory.LabEquipment => 0.7,
        ListingCategory.Textbook => 0.6,
        ListingCategory.ProblemSet => 0.6,
        ListingCategory.Other => 0.55,
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Add a factor for this category.")
    };
    
    private static string Format(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
