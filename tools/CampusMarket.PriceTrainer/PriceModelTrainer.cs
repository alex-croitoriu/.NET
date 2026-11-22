using System.Text.Json;
using CampusMarket.Domain.Listings;
using CampusMarket.Infrastructure.Pricing;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace CampusMarket.PriceTrainer;

public sealed record CrossValidationScores(double MaeMean, double MaeStdDev, double R2Mean, double R2StdDev);

public sealed record TrainingReport(
    int TrainRows,
    int TestRows,
    RegressionScores ModelOnTest,
    RegressionScores ModelOnTrain,
    RegressionScores Baseline,
    CrossValidationScores CrossValidation,
    PriceModelMetadata Metadata)
{
    public bool BeatsBaseline => ModelOnTest.Mae < Baseline.Mae && ModelOnTest.R2 > Baseline.R2;

    public void WriteTo(TextWriter output)
    {
        output.WriteLine($"Data source: {Metadata.DataSource}, {Metadata.RowCount} rows ({TrainRows} train / {TestRows} test)");
        output.WriteLine();
        output.WriteLine($"{"",-18}{"MAE",10}{"RMSE",10}{"R²",10}");
        output.WriteLine($"{"Model (test)",-18}{ModelOnTest.Mae,10:0.00}{ModelOnTest.Rmse,10:0.00}{ModelOnTest.R2,10:0.0000}");
        output.WriteLine($"{"Baseline (test)",-18}{Baseline.Mae,10:0.00}{Baseline.Rmse,10:0.00}{Baseline.R2,10:0.0000}");
        output.WriteLine($"{"Model (train)",-18}{ModelOnTrain.Mae,10:0.00}{ModelOnTrain.Rmse,10:0.00}{ModelOnTrain.R2,10:0.0000}");
        output.WriteLine();
        output.WriteLine($"Cross-validation ({PriceModelTrainer.CrossValidationFolds} folds): " +
                         $"MAE {CrossValidation.MaeMean:0.00} ± {CrossValidation.MaeStdDev:0.00}, " +
                         $"R² {CrossValidation.R2Mean:0.0000} ± {CrossValidation.R2StdDev:0.0000}");
        output.WriteLine();
        output.WriteLine(BeatsBaseline
            ? "-> The model beats the baseline (lower MAE and higher R² on the test set)."
            : "-> The model does NOT beat the baseline (the average price per category).");
        output.WriteLine();
        output.WriteLine("Sales per category (train set): " +
                         string.Join(", ", Metadata.SalesPerCategory.Select(kv => $"{kv.Key} {kv.Value}")));
    }
}

public static class PriceModelTrainer
{
    public const int MinimumRows = 30;
    public const double TestFraction = 0.2;
    public const int CrossValidationFolds = 5;

    public const string ModelFileName = "price-model.zip";
    public const string MetadataFileName = "price-model.json";

    private const string Label = nameof(PriceModelInput.SoldPrice);
    private const string CategoryEncoded = "CategoryEncoded";
    private const string ConditionEncoded = "ConditionEncoded";
    private const string Features = "Features";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static TrainingReport TrainAndSave(
        IReadOnlyList<PriceModelInput> rows,
        string dataSource,
        string outputDirectory,
        DateTimeOffset trainedAt,
        int seed)
    {
        if (rows.Count < MinimumRows)
            throw new InvalidOperationException(
                $"Only {rows.Count} usable rows; at least {MinimumRows} are needed for a meaningful test set. " +
                "Use --source synthetic or --source combined until there are more real sales.");

        var ml = new MLContext(seed);
        var data = ml.Data.LoadFromEnumerable(rows);
        var split = ml.Data.TrainTestSplit(data, TestFraction, seed: seed);

        var pipeline = BuildPipeline(ml);
        var model = pipeline.Fit(split.TrainSet);

        var onTest = Score(ml.Regression.Evaluate(model.Transform(split.TestSet), Label));
        var onTrain = Score(ml.Regression.Evaluate(model.Transform(split.TrainSet), Label));
        var crossValidation = CrossValidate(ml, data, pipeline, seed);

        var trainRows = ml.Data.CreateEnumerable<PriceModelInput>(split.TrainSet, reuseRowObject: false).ToList();
        var testRows = ml.Data.CreateEnumerable<PriceModelInput>(split.TestSet, reuseRowObject: false).ToList();
        var baseline = CategoryAverageBaseline.Fit(trainRows).Evaluate(testRows);

        var metadata = new PriceModelMetadata(
            trainedAt,
            dataSource,
            rows.Count,
            Math.Round(onTest.Rmse, 2),
            Math.Round(onTest.Mae, 2),
            Math.Round(onTest.R2, 4),
            Math.Round(baseline.Mae, 2),
            Math.Round(baseline.R2, 4),
            SalesPerCategory(trainRows));

        Directory.CreateDirectory(outputDirectory);
        ml.Model.Save(model, split.TrainSet.Schema, Path.Combine(outputDirectory, ModelFileName));
        File.WriteAllText(
            Path.Combine(outputDirectory, MetadataFileName),
            JsonSerializer.Serialize(metadata, JsonOptions));

        return new TrainingReport(trainRows.Count, testRows.Count, onTest, onTrain, baseline, crossValidation, metadata);
    }

    private static IEstimator<ITransformer> BuildPipeline(MLContext ml) =>
        ml.Transforms.Categorical.OneHotEncoding(CategoryEncoded, nameof(PriceModelInput.Category))
            .Append(ml.Transforms.Categorical.OneHotEncoding(ConditionEncoded, nameof(PriceModelInput.Condition)))
            .Append(ml.Transforms.Concatenate(Features,
                CategoryEncoded,
                ConditionEncoded,
                nameof(PriceModelInput.AgeMonths),
                nameof(PriceModelInput.ListPrice)))
            .Append(ml.Regression.Trainers.FastTree(
                labelColumnName: Label,
                featureColumnName: Features,
                numberOfLeaves: 8,
                numberOfTrees: 100,
                minimumExampleCountPerLeaf: 10));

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

    
    private static Dictionary<string, int> SalesPerCategory(IEnumerable<PriceModelInput> trainRows)
    {
        var counts = trainRows.GroupBy(r => r.Category).ToDictionary(g => g.Key, g => g.Count());
        return Enum.GetValues<ListingCategory>()
            .Select(c => c.ToString())
            .ToDictionary(name => name, name => counts.GetValueOrDefault(name));
    }

    private static RegressionScores Score(RegressionMetrics metrics) =>
        new(metrics.MeanAbsoluteError, metrics.RootMeanSquaredError, metrics.RSquared);

    private static double StdDev(IReadOnlyList<double> values)
    {
        var mean = values.Average();
        return Math.Sqrt(values.Sum(v => Math.Pow(v - mean, 2)) / values.Count);
    }
}
