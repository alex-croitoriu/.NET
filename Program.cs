using System.Text.Json.Serialization;
using Asp.Versioning;
using CampusMarket.Features.Auth;
using CampusMarket.Features.Listings;
using CampusMarket.Features.Members;
using CampusMarket.Infrastructure.Authentication;
using CampusMarket.Infrastructure.Persistence;
using CampusMarket.Features.Reservations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
});

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddPersistence(builder.Configuration.GetConnectionString("Default") ?? "Data Source=campusmarket.db");

builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddAuthHandlers();
builder.Services.AddMembersHandlers();
builder.Services.AddListingsHandlers();
builder.Services.AddReservationsHandlers();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CampusMarketDbContext>();
    db.Database.EnsureCreated();
}

app.UseAuthentication();
app.UseAuthorization();

var apiVersionSet = app.NewApiVersionSet()
    .HasApiVersion(new ApiVersion(1, 0))
    .Build();

app.MapAuthEndpoints(apiVersionSet);
app.MapMembersEndpoints(apiVersionSet);
app.MapListingsEndpoints(apiVersionSet);
app.MapReservationsEndpoints(apiVersionSet);

app.Run();