using CampusMarket.Infrastructure.Pricing;
using CampusMarket.PriceTrainer;
using Microsoft.ML;


const string DefaultCsv = "tools/CampusMarket.PriceTrainer/Data/synthetic-sales.csv";
const string DefaultDatabase = "campusmarket.db";
const string DefaultModelFolder = "Models";
const int DefaultRows = 1000;
const int DefaultSeed = 42;

try
{
    return args.FirstOrDefault() switch
    {
        "generate" => Generate(ParseOptions(args[1..], "rows", "seed", "out")),
        "train" => await TrainAsync(ParseOptions(args[1..], "source", "csv", "db", "out", "seed")),
        _ => Usage()
    };
}
catch (Exception ex) when (ex is ArgumentException or FileNotFoundException or InvalidOperationException)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}

static int Generate(Dictionary<string, string> options)
{
    var rows = IntOption(options, "rows", DefaultRows);
    var seed = IntOption(options, "seed", DefaultSeed);
    var path = options.GetValueOrDefault("out", DefaultCsv);

    SyntheticDataGenerator.WriteCsv(path, SyntheticDataGenerator.Generate(rows, seed));

    Console.WriteLine($"Wrote {rows} SYNTHETIC rows (seed {seed}) to {Path.GetFullPath(path)}");
    return 0;
}

static async Task<int> TrainAsync(Dictionary<string, string> options)
{
    var source = options.GetValueOrDefault("source", "synthetic");
    var csvPath = options.GetValueOrDefault("csv", DefaultCsv);
    var databasePath = options.GetValueOrDefault("db", DefaultDatabase);
    var outputFolder = options.GetValueOrDefault("out", DefaultModelFolder);
    var seed = IntOption(options, "seed", DefaultSeed);

    var ml = new MLContext(seed);

    (IReadOnlyList<SaleRow> Rows, string DataSource) loaded = source switch
    {
        "synthetic" => (LoadCsv(ml, csvPath), PriceModelMetadata.Synthetic),
        "db" => (await LoadDatabaseAsync(databasePath), PriceModelMetadata.Real),
        "combined" => (SalesDataLoader.Combine(LoadCsv(ml, csvPath), await LoadDatabaseAsync(databasePath)),
            PriceModelMetadata.Combined),
        _ => throw new ArgumentException($"Unknown --source '{source}'. Use synthetic, db or combined.")
    };

    Console.WriteLine();
    var report = PriceModelTrainer.TrainAndSave(
        loaded.Rows, loaded.DataSource, outputFolder, TimeProvider.System.GetUtcNow(), seed);

    report.WriteTo(Console.Out);
    Console.WriteLine();
    Console.WriteLine($"Saved {PriceModelTrainer.ModelFileName} and {PriceModelTrainer.MetadataFileName} to {Path.GetFullPath(outputFolder)}");
    return 0;
}

static IReadOnlyList<SaleRow> LoadCsv(MLContext ml, string path)
{
    var rows = SalesDataLoader.LoadCsv(ml, path);
    Console.WriteLine($"CSV {path}: {rows.Count} rows");
    return rows;
}

static async Task<IReadOnlyList<SaleRow>> LoadDatabaseAsync(string path)
{
    var sales = await SalesDataLoader.LoadDatabaseAsync(path);
    Console.WriteLine($"Database {path}: {sales.SoldListings} sold listings, {sales.Rows.Count} usable, " +
                      $"{sales.Skipped} skipped (missing original price, purchase date or sale data, non-RON, or too old)");
    return sales.Rows;
}

static Dictionary<string, string> ParseOptions(string[] args, params string[] allowed)
{
    var options = new Dictionary<string, string>();
    for (var i = 0; i < args.Length; i += 2)
    {
        var key = args[i].StartsWith("--") ? args[i][2..] : null;
        if (key is null || !allowed.Contains(key))
            throw new ArgumentException($"Unknown option '{args[i]}'. Allowed: {string.Join(", ", allowed.Select(a => "--" + a))}.");
        if (i + 1 >= args.Length)
            throw new ArgumentException($"Option '--{key}' needs a value.");

        options[key] = args[i + 1];
    }

    return options;
}

static int IntOption(Dictionary<string, string> options, string key, int defaultValue)
{
    if (!options.TryGetValue(key, out var text))
        return defaultValue;

    return int.TryParse(text, out var value) && value > 0
        ? value
        : throw new ArgumentException($"--{key} must be a positive whole number, got '{text}'.");
}

static int Usage()
{
    Console.WriteLine("""
        CampusMarket price model trainer (run from the repository root)

          generate [--rows 1000] [--seed 42] [--out tools/CampusMarket.PriceTrainer/Data/synthetic-sales.csv]
              Writes a SYNTHETIC sales CSV.

          train [--source synthetic|db|combined] [--csv <synthetic csv>] [--db campusmarket.db] [--out Models] [--seed 42]
              Trains the FastTree model (it predicts the share of the list price an item resells for),
              compares it with the category-average baseline in RON
              and writes price-model.zip and price-model.json to the output folder.
        """);
    return 1;
}
