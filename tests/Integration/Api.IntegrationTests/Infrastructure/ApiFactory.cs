using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace RentalPlatform.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the API against a real PostgreSQL database.
/// Uses TEST_DB_CONNECTION when set (e.g. a local Postgres), otherwise starts a throwaway container.
/// All modules are migrated on startup, exactly like in production.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer? _container;
    private string _connectionString = Environment.GetEnvironmentVariable("TEST_DB_CONNECTION") ?? string.Empty;

    public ApiFactory()
    {
        if (string.IsNullOrEmpty(_connectionString))
        {
            _container = new PostgreSqlBuilder()
                .WithImage("postgres:16-alpine")
                .WithDatabase("rental_test")
                .Build();
        }
    }

    public async Task InitializeAsync()
    {
        if (_container is not null)
        {
            await _container.StartAsync();
            _connectionString = _container.GetConnectionString();
        }
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
    }
}

/// <summary>All integration tests share one database to keep the suite fast; tests create their own data.</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
