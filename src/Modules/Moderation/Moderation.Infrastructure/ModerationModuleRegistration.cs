using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RentalPlatform.Listings.Contracts;
using RentalPlatform.Moderation.Application;
using RentalPlatform.Moderation.Contracts;
using RentalPlatform.Moderation.Infrastructure.Persistence;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Moderation.Infrastructure;

public sealed class ModerationModuleDatabase(ModerationDbContext db) : IModuleDatabase
{
    public string ModuleName => "Moderation";

    public Task MigrateAsync(CancellationToken cancellationToken) => db.Database.MigrateAsync(cancellationToken);
}

public static class ModerationModuleRegistration
{
    public static IServiceCollection AddModerationModule(this IServiceCollection services, string? connectionString)
    {
        services.AddDbContext<ModerationDbContext>(o =>
            o.UseNpgsql(connectionString, x => x.MigrationsHistoryTable("__EFMigrationsHistory", ModerationDbContext.Schema)));

        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IModerationModule, ModerationModule>();
        services.AddScoped<IListingEventsSubscriber, ListingFlaggedSubscriber>();
        services.AddScoped<IModuleDatabase, ModerationModuleDatabase>();
        services.AddScoped<SubmitReportHandler>();
        services.AddScoped<ModerationQueueHandler>();
        services.AddScoped<ResolveReportHandler>();
        services.AddScoped<IAdminLog, AdminLog>();
        services.AddScoped<SearchAccountsHandler>();
        services.AddScoped<BanUserHandler>();
        services.AddScoped<UnbanUserHandler>();
        services.AddScoped<DeleteListingHandler>();
        services.AddScoped<RestoreListingHandler>();
        services.AddScoped<AdminLogHandler>();
        services.AddScoped<IAdminNotes, AdminNotes>();
        services.AddScoped<ListingNotesHandler>();
        services.AddScoped<AddNoteHandler>();
        services.AddScoped<DeleteNoteHandler>();
        return services;
    }
}
