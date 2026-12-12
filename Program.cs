using System.Text.Json.Serialization;
using Asp.Versioning;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Auth;
using CampusMarket.Features.Common;
using CampusMarket.Features.Listings;
using CampusMarket.Features.Listings.SuggestPrice;
using CampusMarket.Features.Members;
using CampusMarket.Infrastructure.Authentication;
using CampusMarket.Infrastructure.ErrorHandling;
using CampusMarket.Infrastructure.OpenApi;
using CampusMarket.Infrastructure.Persistence;
using CampusMarket.Infrastructure.Pricing;
using CampusMarket.Infrastructure.RateLimiting;
using CampusMarket.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using CampusMarket.Features.Reservations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
})
.AddApiExplorer(options =>
{
    // Substitute the version into the route so the OpenAPI paths read /api/v1/... instead of
    // carrying a {version} parameter on every operation.
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
})
.AddCampusMarketOpenApi();

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddPersistence(builder.Configuration.GetConnectionString("Default") ?? "Data Source=campusmarket.db");

builder.Services.AddPhotoStorage(builder.Configuration);

builder.Services.AddPricing(builder.Configuration);

builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddGoogleSignIn(builder.Configuration);

builder.Services.AddHandlers();

builder.Services.AddErrorHandling();

builder.Services.AddCampusMarketRateLimiting(builder.Configuration);

var app = builder.Build();

app.UseErrorHandling();
app.UseHttpsInProduction();

// Load the price model now rather than on the first price suggestion (it logs whether it was found).
app.Services.GetRequiredService<IPricePredictor>();

// Same for Google sign-in: it logs at startup whether Google:ClientId is set.
app.Services.GetRequiredService<IGoogleIdTokenValidator>();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CampusMarketDbContext>();
    await db.Database.MigrateAsync();

    if (app.Environment.IsDevelopment())
        await DevelopmentSeeder.SeedAsync(
            db,
            scope.ServiceProvider.GetRequiredService<IPasswordHasher>(),
            scope.ServiceProvider.GetRequiredService<TimeProvider>());
}

app.UseAuthentication();
app.UseAuthorization();

// After routing (implicit in WebApplication), so endpoint policies such as RequireRateLimiting("login") apply.
app.UseRateLimiter();

var apiVersionSet = app.NewApiVersionSet()
    .HasApiVersion(new ApiVersion(1, 0))
    .Build();

app.MapAuthEndpoints(apiVersionSet);
app.MapMembersEndpoints(apiVersionSet);
app.MapListingsEndpoints(apiVersionSet);
app.MapReservationsEndpoints(apiVersionSet);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().WithDocumentPerVersion(); // /openapi/v1.json
    app.UseCampusMarketSwaggerUi(); // /swagger
}

app.Run();