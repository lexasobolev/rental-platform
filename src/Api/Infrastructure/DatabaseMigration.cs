using RentalPlatform.SharedKernel;

namespace RentalPlatform.Api.Infrastructure;

internal static partial class DatabaseMigration
{
    /// <summary>Applies pending EF Core migrations of every module that owns a schema.</summary>
    public static async Task MigrateModulesAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseMigration");
        foreach (var module in scope.ServiceProvider.GetServices<IModuleDatabase>())
        {
            LogMigrating(logger, module.ModuleName);
            await module.MigrateAsync(app.Lifetime.ApplicationStopping);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying migrations for module {Module}")]
    private static partial void LogMigrating(ILogger logger, string module);
}
