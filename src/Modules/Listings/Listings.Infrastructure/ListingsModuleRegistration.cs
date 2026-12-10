using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RentalPlatform.Listings.Application;
using RentalPlatform.Listings.Contracts;
using RentalPlatform.Listings.Infrastructure.Persistence;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Listings.Infrastructure;

/// <summary>Settings bound from the "Listings" configuration section.</summary>
public sealed class ListingsModuleOptions
{
    /// <summary>Folder for uploaded photos (local storage, ADR-005).</summary>
    public string PhotoRoot { get; set; } = Path.Combine("data", "photos");

    /// <summary>"Listings:Ai": the language model behind smart search (optional).</summary>
    public SmartSearchOptions Ai { get; set; } = new();
}

public sealed class ListingsModuleDatabase(ListingsDbContext db) : IModuleDatabase
{
    public string ModuleName => "Listings";

    public Task MigrateAsync(CancellationToken cancellationToken) => db.Database.MigrateAsync(cancellationToken);
}

public static class ListingsModuleRegistration
{
    public static IServiceCollection AddListingsModule(
        this IServiceCollection services,
        string? connectionString,
        ListingsModuleOptions options)
    {
        services.AddSingleton(options);
        services.AddDbContext<ListingsDbContext>(o =>
            o.UseNpgsql(connectionString, x => x.MigrationsHistoryTable("__EFMigrationsHistory", ListingsDbContext.Schema)));

        services.AddScoped<IListingRepository, ListingRepository>();
        services.AddScoped<IListingQueries, ListingQueries>();
        services.AddScoped<IFavoriteRepository, FavoriteRepository>();
        services.AddSingleton<IPhotoStorage, LocalPhotoStorage>();
        services.AddDataProtection();
        services.AddSingleton<IPhotoLinks, DataProtectionPhotoLinks>();
        services.AddScoped<IListingsModule, ListingsModule>();
        services.AddScoped<IModuleDatabase, ListingsModuleDatabase>();

        services.AddScoped<CreateListingHandler>();
        services.AddScoped<UpdateListingHandler>();
        services.AddScoped<ChangeListingStatusHandler>();
        services.AddScoped<UploadPhotoHandler>();
        services.AddScoped<DeletePhotoHandler>();
        services.AddScoped<ReorderPhotosHandler>();
        services.AddScoped<GetPhotoHandler>();
        services.AddScoped<GetListingHandler>();
        services.AddScoped<MyListingsHandler>();
        services.AddScoped<SearchListingsHandler>();
        services.AddScoped<MapPinsHandler>();
        services.AddScoped<AddFavoriteHandler>();
        services.AddScoped<RemoveFavoriteHandler>();
        services.AddScoped<MyFavoritesHandler>();

        services.AddSingleton(options.Ai);
        services.AddHttpClient<IQueryInterpreter, ClaudeQueryInterpreter>(c => c.Timeout = TimeSpan.FromSeconds(8));
        services.AddScoped<InterpretSearchHandler>();
        return services;
    }
}
