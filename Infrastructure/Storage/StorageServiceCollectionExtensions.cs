using CampusMarket.Features.Listings;
using Microsoft.Extensions.Options;

namespace CampusMarket.Infrastructure.Storage;

public static class StorageServiceCollectionExtensions
{
    public static IServiceCollection AddPhotoStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<PhotoStorageOptions>()
            .Bind(configuration.GetSection(PhotoStorageOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.RootPath), "PhotoStorage:RootPath is required.")
            .ValidateOnStart();

        services.AddSingleton<IListingPhotoStorage>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<PhotoStorageOptions>>().Value;
            var contentRoot = sp.GetRequiredService<IHostEnvironment>().ContentRootPath;
            return new FileSystemListingPhotoStorage(Path.GetFullPath(options.RootPath, contentRoot));
        });

        return services;
    }
}
