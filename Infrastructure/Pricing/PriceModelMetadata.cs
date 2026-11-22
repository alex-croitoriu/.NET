namespace CampusMarket.Infrastructure.Pricing;

public sealed record PriceModelMetadata(
    DateTimeOffset TrainedAt,
    string DataSource,
    int RowCount,
    double Rmse,
    double Mae,
    double R2,
    double BaselineMae,
    double BaselineR2,
    IReadOnlyDictionary<string, int> SalesPerCategory)
{
    public const string Synthetic = "synthetic";
    public const string Real = "real";
    public const string Combined = "combined";
}
