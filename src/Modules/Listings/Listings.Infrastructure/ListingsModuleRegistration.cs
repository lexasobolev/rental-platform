using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RentalPlatform.Listings.Application;
using RentalPlatform.Listings.Contracts;

namespace RentalPlatform.Listings.Infrastructure;

public static class ListingsModuleRegistration
{
    public static IServiceCollection AddListingsModule(this IServiceCollection services, string? connectionString)
    {
        services.AddDbContext<ListingsDbContext>(o =>
            o.UseNpgsql(connectionString, x =>
                x.MigrationsHistoryTable("__EFMigrationsHistory", "listings")));
        services.AddScoped<IListingRepository, ListingRepository>();
        services.AddScoped<IListingsModule, ListingsModule>();
        return services;
    }
}
