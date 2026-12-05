namespace RentalPlatform.SharedKernel;

/// <summary>Implemented by every module that owns a database schema, so the host can migrate all modules.</summary>
public interface IModuleDatabase
{
    string ModuleName { get; }

    Task MigrateAsync(CancellationToken cancellationToken);
}
