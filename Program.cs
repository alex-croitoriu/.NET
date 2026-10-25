using System.Text.Json.Serialization;
using Asp.Versioning;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Listings;
using CampusMarket.Features.Members;
using CampusMarket.Infrastructure;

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

builder.Services.AddSingleton<IListingRepository, InMemoryListingRepository>();
builder.Services.AddSingleton<IMemberRepository, InMemoryMemberRepository>();

builder.Services.AddMembersHandlers();
builder.Services.AddListingsHandlers();

var app = builder.Build();

var apiVersionSet = app.NewApiVersionSet()
    .HasApiVersion(new ApiVersion(1, 0))
    .Build();

app.MapMembersEndpoints(apiVersionSet);
app.MapListingsEndpoints(apiVersionSet);

app.Run();