namespace CampusMarket.PriceTrainer;

public sealed record RegressionScores(double Mae, double Rmse, double R2)
{
    public static RegressionScores Compute(IReadOnlyList<(double Actual, double Predicted)> pairs)
    {
        if (pairs.Count == 0)
            throw new ArgumentException("At least one pair is needed to compute scores.", nameof(pairs));

        var mae = pairs.Average(p => Math.Abs(p.Actual - p.Predicted));

        var squaredErrors = pairs.Sum(p => Math.Pow(p.Actual - p.Predicted, 2));
        var rmse = Math.Sqrt(squaredErrors / pairs.Count);

        var mean = pairs.Average(p => p.Actual);
        var squaredDistancesFromMean = pairs.Sum(p => Math.Pow(p.Actual - mean, 2));
        
        var r2 = squaredDistancesFromMean == 0 ? 0 : 1 - squaredErrors / squaredDistancesFromMean;

        return new RegressionScores(mae, rmse, r2);
    }
}
