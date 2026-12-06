using System.Text.Json;
using CampusMarket.Domain.Listings;
using CampusMarket.Infrastructure.Pricing;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace CampusMarket.PriceTrainer;

public sealed record CrossValidationScores(double MaeMean, double MaeStdDev, double R2Mean, double R2StdDev);

// Share*: scores on the predicted share of the list price (what the model learns).
// Ron*: the same predictions converted to RON (share × list price) against the real sold price,
// comparable with the baseline and with models trained before the share target.
// *NewItems: the test rows at most NewItemMaxAgeInMonths old, null when the test set has none. One overall score
// hid that the first model suggested several times the list price for brand-new items.
public sealed record TrainingReport(
    int TrainRows,
    int TestRows,
    int SkippedRows,
    RegressionScores ShareOnTest,
    RegressionScores ShareOnTrain,
    RegressionScores RonOnTest,
    RegressionScores RonOnTrain,
    RegressionScores Baseline,
    int TestNewItems,
    RegressionScores? RonOnTestNewItems,
    RegressionScores? BaselineNewItems,
    CrossValidationScores CrossValidation,
    PriceModelMetadata Metadata)
{
    public bool BeatsBaseline => RonOnTest.Mae < Baseline.Mae && RonOnTest.R2 > Baseline.R2;

    public void WriteTo(TextWriter output)
    {
        output.WriteLine($"Data source: {Metadata.DataSource}, {Metadata.RowCount} rows ({TrainRows} train / {TestRows} test)" +
                         (SkippedRows > 0 ? $", {SkippedRows} skipped (list price not above 0)" : ""));
        output.WriteLine($"Target: {Metadata.Target}, the share of the list price an item sold for; price = share × list price");
        output.WriteLine();
        output.WriteLine("In RON (share × list price against the sold price):");
        output.WriteLine($"{"",-18}{"MAE",10}{"RMSE",10}{"R²",10}");
        WriteRow(output, "Model (test)", RonOnTest, "0.00");
        WriteRow(output, "Baseline (test)", Baseline, "0.00");
        WriteRow(output, "Model (train)", RonOnTrain, "0.00");
        output.WriteLine();
        output.WriteLine($"Items 0–{PriceModelTrainer.NewItemMaxAgeInMonths} months old, in RON ({TestNewItems} test rows):");
        if (RonOnTestNewItems is not null && BaselineNewItems is not null)
        {
            output.WriteLine($"{"",-18}{"MAE",10}{"RMSE",10}{"R²",10}");
            WriteRow(output, "Model (test)", RonOnTestNewItems, "0.00");
            WriteRow(output, "Baseline (test)", BaselineNewItems, "0.00");
        }
        else
        {
            output.WriteLine("  none in the test set, so this corner is not measured.");
        }
        output.WriteLine();
        output.WriteLine("As a share of the list price (the API's range is ± test RMSE × list price):");
        output.WriteLine($"{"",-18}{"MAE",10}{"RMSE",10}{"R²",10}");
        WriteRow(output, "Model (test)", ShareOnTest, "0.0000");
        WriteRow(output, "Model (train)", ShareOnTrain, "0.0000");
        output.WriteLine();
        output.WriteLine($"Cross-validation ({PriceModelTrainer.CrossValidationFolds} folds, share): " +
                         $"MAE {CrossValidation.MaeMean:0.0000} ± {CrossValidation.MaeStdDev:0.0000}, " +
                         $"R² {CrossValidation.R2Mean:0.0000} ± {CrossValidation.R2StdDev:0.0000}");
        output.WriteLine();
        output.WriteLine(BeatsBaseline
            ? "-> The model beats the baseline (lower MAE and higher R² in RON on the test set)."
            : "-> The model does NOT beat the baseline (the average sold price per category).");
        output.WriteLine();
        output.WriteLine("Sales per category (train set): " +
                         string.Join(", ", Metadata.SalesPerCategory.Select(kv => $"{kv.Key} {kv.Value}")));
    }

    private static void WriteRow(TextWriter output, string name, RegressionScores scores, string format) =>
        output.WriteLine($"{name,-18}{scores.Mae.ToString(format),10}{scores.Rmse.ToString(format),10}{scores.R2,10:0.0000}");
}

// Trains FastTree to predict the share of the list price an item resells for (sold price ÷ list price),
// not the price itself: a laptop and a problem set then live on the same 0–1 scale, so expensive items
// can't pull up the suggestions for cheap ones, and the error scales with the item.
public static class PriceModelTrainer
{
    public const int MinimumRows = 30;
    public const double TestFraction = 0.2;
    public const int CrossValidationFolds = 5;
    public const int NewItemMaxAgeInMonths = 1;

    public const string ModelFileName = "price-model.zip";
    public const string MetadataFileName = "price-model.json";

    private const string Label = nameof(PriceModelInput.RetainedShare);
    private const string Score = "Score";
    private const string CategoryEncoded = "CategoryEncoded";
    private const string ConditionEncoded = "ConditionEncoded";
    private const string Features = "Features";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static TrainingReport TrainAndSave(
        IReadOnlyList<SaleRow> rows,
        string dataSource,
        string outputDirectory,
        DateTimeOffset trainedAt,
        int seed)
    {
        // The share needs a list price to divide by.
        var usable = rows.Where(row => row.ListPrice > 0).ToList();
        if (usable.Count < MinimumRows)
            throw new InvalidOperationException(
                $"Only {usable.Count} usable rows; at least {MinimumRows} are needed for a meaningful test set. " +
                "Use --source synthetic or --source combined until there are more real sales.");

        var (trainRows, testRows) = Split(usable, seed);

        var ml = new MLContext(seed);
        var trainSet = ml.Data.LoadFromEnumerable(trainRows.Select(ToModelInput));
        var testSet = ml.Data.LoadFromEnumerable(testRows.Select(ToModelInput));

        var pipeline = BuildPipeline(ml);
        var model = pipeline.Fit(trainSet);

        var testPredictions = model.Transform(testSet);
        var trainPredictions = model.Transform(trainSet);
        var shareOnTest = ToScores(ml.Regression.Evaluate(testPredictions, Label));
        var shareOnTrain = ToScores(ml.Regression.Evaluate(trainPredictions, Label));
        var testPrices = PricesInRon(testRows, testPredictions);
        var ronOnTest = RegressionScores.Compute(testPrices);
        var ronOnTrain = RegressionScores.Compute(PricesInRon(trainRows, trainPredictions));
        var crossValidation = CrossValidate(ml, ml.Data.LoadFromEnumerable(usable.Select(ToModelInput)), pipeline, seed);

        var baselineModel = CategoryAverageBaseline.Fit(trainRows);
        var baseline = baselineModel.Evaluate(testRows);

        var newItems = Enumerable.Range(0, testRows.Count)
            .Where(i => testRows[i].AgeMonths <= NewItemMaxAgeInMonths)
            .ToList();
        var ronOnTestNewItems = newItems.Count == 0 ? null : RegressionScores.Compute([.. newItems.Select(i => testPrices[i])]);
        var baselineNewItems = newItems.Count == 0 ? null : baselineModel.Evaluate(newItems.Select(i => testRows[i]));

        var metadata = new PriceModelMetadata(
            trainedAt,
            dataSource,
            usable.Count,
            PriceModelMetadata.RetainedShareTarget,
            Math.Round(shareOnTest.Rmse, 4),
            Math.Round(shareOnTest.Mae, 4),
            Math.Round(shareOnTest.R2, 4),
            Math.Round(ronOnTest.Rmse, 2),
            Math.Round(ronOnTest.Mae, 2),
            Math.Round(ronOnTest.R2, 4),
            Math.Round(baseline.Mae, 2),
            Math.Round(baseline.R2, 4),
            SalesPerCategory(trainRows));

        Directory.CreateDirectory(outputDirectory);
        ml.Model.Save(model, trainSet.Schema, Path.Combine(outputDirectory, ModelFileName));
        File.WriteAllText(
            Path.Combine(outputDirectory, MetadataFileName),
            JsonSerializer.Serialize(metadata, JsonOptions));

        return new TrainingReport(
            trainRows.Count, testRows.Count, rows.Count - usable.Count,
            shareOnTest, shareOnTrain, ronOnTest, ronOnTrain, baseline,
            newItems.Count, ronOnTestNewItems, baselineNewItems, crossValidation, metadata);
    }

    // The same features as the API (PriceModelInput.ForItem), plus the label: the share of the list price
    // the item sold for, clamped to [0, 1] (a second-hand item is never worth more than new).
    public static PriceModelInput ToModelInput(SaleRow row)
    {
        var input = PriceModelInput.ForItem(row.Category, row.Condition, row.AgeMonths, row.ListPrice);
        input.RetainedShare = Math.Clamp(row.SoldPrice / row.ListPrice, 0f, 1f);
        return input;
    }

    // The API's conversion back to RON (MlNetPricePredictor): clamp the share to [0, 1], then × list price.
    public static double ToPrice(float share, float listPrice) => Math.Clamp(share, 0f, 1f) * (double)listPrice;

    // A seeded shuffle, so the test rows are the same on every run with the same data and seed.
    public static (List<SaleRow> Train, List<SaleRow> Test) Split(IReadOnlyList<SaleRow> rows, int seed)
    {
        var shuffled = rows.ToArray();
        new Random(seed).Shuffle(shuffled);

        var testCount = (int)Math.Round(rows.Count * TestFraction);
        return ([.. shuffled[testCount..]], [.. shuffled[..testCount]]);
    }

    private static IEstimator<ITransformer> BuildPipeline(MLContext ml) =>
        ml.Transforms.Categorical.OneHotEncoding(CategoryEncoded, nameof(PriceModelInput.Category))
            .Append(ml.Transforms.Categorical.OneHotEncoding(ConditionEncoded, nameof(PriceModelInput.Condition)))
            .Append(ml.Transforms.Concatenate(Features,
                CategoryEncoded,
                ConditionEncoded,
                nameof(PriceModelInput.AgeMonths),
                nameof(PriceModelInput.LogListPrice)))
            .Append(ml.Regression.Trainers.FastTree(
                labelColumnName: Label,
                featureColumnName: Features,
                numberOfLeaves: 8,
                numberOfTrees: 100,
                minimumExampleCountPerLeaf: 10));

    // (sold price, predicted price) per row, in RON. Rows and predictions are in the same order: Transform keeps
    // the order of the rows it was given.
    private static List<(double Actual, double Predicted)> PricesInRon(IReadOnlyList<SaleRow> rows, IDataView predictions) =>
        rows.Zip(predictions.GetColumn<float>(Score), (row, share) => ((double)row.SoldPrice, ToPrice(share, row.ListPrice)))
            .ToList();

    private static CrossValidationScores CrossValidate(
        MLContext ml,
        IDataView data,
        IEstimator<ITransformer> pipeline,
        int seed)
    {
        var folds = ml.Regression.CrossValidate(data, pipeline, CrossValidationFolds, Label, seed: seed);
        var mae = folds.Select(f => f.Metrics.MeanAbsoluteError).ToList();
        var r2 = folds.Select(f => f.Metrics.RSquared).ToList();
        return new CrossValidationScores(mae.Average(), StdDev(mae), r2.Average(), StdDev(r2));
    }

    private static Dictionary<string, int> SalesPerCategory(IEnumerable<SaleRow> trainRows)
    {
        var counts = trainRows.GroupBy(r => r.Category).ToDictionary(g => g.Key, g => g.Count());
        return Enum.GetValues<ListingCategory>()
            .Select(c => c.ToString())
            .ToDictionary(name => name, name => counts.GetValueOrDefault(name));
    }

    private static RegressionScores ToScores(RegressionMetrics metrics) =>
        new(metrics.MeanAbsoluteError, metrics.RootMeanSquaredError, metrics.RSquared);

    private static double StdDev(IReadOnlyList<double> values)
    {
        var mean = values.Average();
        return Math.Sqrt(values.Sum(v => Math.Pow(v - mean, 2)) / values.Count);
    }
}
