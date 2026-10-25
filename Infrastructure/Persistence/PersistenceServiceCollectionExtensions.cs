using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Infrastructure.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<CampusMarketDbContext>(o => o.UseSqlite(connectionString));
        services.AddScoped<IListingRepository, EfListingRepository>();
        services.AddScoped<IMemberRepository, EfMemberRepository>();
        return services;
    }
}
