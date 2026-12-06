namespace CampusMarket.Infrastructure.Pricing;

// Written by tools/CampusMarket.PriceTrainer next to the model (price-model.json).
// Target: what the model predicts. The API only loads a model whose Target is RetainedShareTarget; a model
// trained before it (no Target, it predicted the sold price in RON) would give wrong prices with this code.
// Rmse, Mae, R2: test scores on the predicted share of the list price (the API's range is ± Rmse × list price).
// RmseRon, MaeRon, R2Ron: the same predictions converted to RON (share × list price), comparable with the
// baseline (BaselineMae, BaselineR2: the average sold price per category) and with older models.
public sealed record PriceModelMetadata(
    DateTimeOffset TrainedAt,
    string DataSource,
    int RowCount,
    string? Target,
    double Rmse,
    double Mae,
    double R2,
    double RmseRon,
    double MaeRon,
    double R2Ron,
    double BaselineMae,
    double BaselineR2,
    IReadOnlyDictionary<string, int> SalesPerCategory)
{
    public const string Synthetic = "synthetic";
    public const string Real = "real";
    public const string Combined = "combined";

    public const string RetainedShareTarget = nameof(PriceModelInput.RetainedShare);
}
