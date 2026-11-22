using CampusMarket.Infrastructure.Pricing;

namespace CampusMarket.PriceTrainer;


public sealed class CategoryAverageBaseline
{
    private readonly Dictionary<string, double> _averages;

    private CategoryAverageBaseline(Dictionary<string, double> averages, double overallAverage)
    {
        _averages = averages;
        OverallAverage = overallAverage;
    }

    public IReadOnlyDictionary<string, double> Averages => _averages;
    
    public double OverallAverage { get; }

    public static CategoryAverageBaseline Fit(IReadOnlyCollection<PriceModelInput> trainRows)
    {
        if (trainRows.Count == 0)
            throw new ArgumentException("The baseline needs at least one training row.", nameof(trainRows));

        var averages = trainRows
            .GroupBy(row => row.Category)
            .ToDictionary(group => group.Key, group => group.Average(row => (double)row.SoldPrice));

        var overallAverage = trainRows.Average(row => (double)row.SoldPrice);

        return new CategoryAverageBaseline(averages, overallAverage);
    }

    public double Predict(PriceModelInput row) =>
        _averages.TryGetValue(row.Category, out var average) ? average : OverallAverage;

    public RegressionScores Evaluate(IEnumerable<PriceModelInput> testRows) =>
        RegressionScores.Compute(testRows
            .Select(row => ((double)row.SoldPrice, Predict(row)))
            .ToList());
}
