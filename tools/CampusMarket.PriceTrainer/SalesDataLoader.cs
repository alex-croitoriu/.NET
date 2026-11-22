using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Pricing;
using CampusMarket.Infrastructure.Persistence;
using CampusMarket.Infrastructure.Pricing;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;

namespace CampusMarket.PriceTrainer;

public sealed record LoadedSales(IReadOnlyList<PriceModelInput> Rows, int SoldListings)
{
    public int Skipped => SoldListings - Rows.Count;
}

public static class SalesDataLoader
{
    public static IReadOnlyList<PriceModelInput> LoadCsv(MLContext ml, string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"CSV file not found: {path}", path);

        var data = ml.Data.LoadFromTextFile<PriceModelInput>(path, hasHeader: true, separatorChar: ',');
        return ml.Data.CreateEnumerable<PriceModelInput>(data, reuseRowObject: false).ToList();
    }

    public static async Task<LoadedSales> LoadDatabaseAsync(string databasePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(databasePath))
            throw new FileNotFoundException($"Database file not found: {databasePath}", databasePath);

        var options = new DbContextOptionsBuilder<CampusMarketDbContext>()
            .UseSqlite($"Data Source={databasePath};Mode=ReadOnly")
            .Options;

        await using var db = new CampusMarketDbContext(options);

        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count > 0)
            throw new InvalidOperationException(
                $"Database {databasePath} is missing migrations ({string.Join(", ", pending)}). " +
                "Run the API once so it applies them, or delete the file if it was created before migrations existed.");

        var sold = await db.Listings
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(l => l.Status == ListingStatus.Sold)
            .ToListAsync(cancellationToken);

        var rows = sold
            .Select(ToRow)
            .OfType<PriceModelInput>()
            .ToList();

        return new LoadedSales(rows, sold.Count);
    }

    
    public static PriceModelInput? ToRow(Listing listing)
    {
        if (listing.Status != ListingStatus.Sold
            || listing.SoldPrice is null
            || listing.SoldAt is null
            || listing.OriginalPrice is null
            || listing.PurchasedOn is null)
            return null;

        if (listing.SoldPrice.Currency != Money.DefaultCurrency
            || listing.OriginalPrice.Currency != Money.DefaultCurrency)
            return null;

        var ageInMonths = listing.AgeInMonthsAt(listing.SoldAt.Value)!.Value;
        if (ageInMonths > PricingFeatures.MaxAgeInMonths)
            return null;

        return new PriceModelInput
        {
            Category = listing.Category.ToString(),
            Condition = listing.Condition.ToString(),
            AgeMonths = ageInMonths,
            ListPrice = (float)listing.OriginalPrice.Amount,
            SoldPrice = (float)listing.SoldPrice.Amount
        };
    }

    public static IReadOnlyList<PriceModelInput> Combine(params IReadOnlyList<PriceModelInput>[] sources) =>
        sources.SelectMany(source => source).ToList();
}
