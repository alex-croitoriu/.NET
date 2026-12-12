using CampusMarket.Features.Auth;
using CampusMarket.Features.Listings.SuggestPrice;
using CampusMarket.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CampusMarket.IntegrationTests;

// useRealPriceModel: keep the API's own IPricePredictor (the committed Models/ files, loaded through ML.NET)
// instead of the deterministic fake; priceModelPath and priceMetadataPath override Pricing:ModelPath and
// Pricing:MetadataPath. Only the price model loading tests use them, every other test gets the fake.
public sealed class CampusMarketApiFactory(
    bool useRealPriceModel = false, string? priceModelPath = null, string? priceMetadataPath = null)
    : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    // Each factory (one per test) stores photo files in its own folder, removed on dispose.
    public string PhotoRoot { get; } = Path.Combine(Path.GetTempPath(), "campusmarket-tests", Guid.NewGuid().ToString("N"));

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));

    public FakePricePredictor Pricing { get; } = new();

    public FakeGoogleIdTokenValidator Google { get; } = new();

    // Set by concurrency tests: runs once, just before the next SaveChanges, as if another request had saved
    // first (see RunBeforeNextSaveInterceptor). A field, so the interceptor can clear it atomically.
    public Func<Task>? BeforeNextSave;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        // Tests never edit appsettings.json, so don't watch it. Each watcher costs an inotify instance on Linux
        // (default limit 128 per user), and parallel test hosts would otherwise exhaust it and fail with IOException.
        builder.UseSetting("hostBuilder:reloadConfigOnChange", "false");
        // Not Development: Program.cs seeds sample data in Development, and every test needs an empty database.
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:SigningKey", "integration-tests-signing-key-not-a-secret");
        builder.UseSetting("PhotoStorage:RootPath", PhotoRoot);
        if (priceModelPath is not null)
            builder.UseSetting("Pricing:ModelPath", priceModelPath);
        if (priceMetadataPath is not null)
            builder.UseSetting("Pricing:MetadataPath", priceMetadataPath);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<CampusMarketDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<CampusMarketDbContext>>();
            services.AddDbContext<CampusMarketDbContext>(options =>
                options.UseSqlite(_connection).AddInterceptors(new RunBeforeNextSaveInterceptor(this)));

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);

            if (!useRealPriceModel)
            {
                services.RemoveAll<IPricePredictor>();
                services.AddSingleton<IPricePredictor>(Pricing);
            }

            services.RemoveAll<IGoogleIdTokenValidator>();
            services.AddSingleton<IGoogleIdTokenValidator>(Google);

            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                options.TokenValidationParameters.LifetimeValidator = (notBefore, expires, _, _) =>
                {
                    var now = Clock.GetUtcNow().UtcDateTime;
                    return (notBefore is null || notBefore <= now) && (expires is null || now < expires);
                });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
            return;

        _connection.Dispose();
        if (Directory.Exists(PhotoRoot))
            Directory.Delete(PhotoRoot, recursive: true);
    }
}
