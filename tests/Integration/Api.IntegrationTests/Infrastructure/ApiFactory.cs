using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RentalPlatform.SharedKernel;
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
            _container = new PostgreSqlBuilder("postgres:16-alpine")
                .WithDatabase("rental_test")
                .Build();
        }
    }

    /// <summary>Every email the API sent during the test run.</summary>
    public TestEmailTransport Emails { get; } = new();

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
        builder.UseSetting("Listings:PhotoRoot", Path.Combine(Path.GetTempPath(), "rental-tests", Guid.NewGuid().ToString("N")));
        builder.UseSetting("Messaging:PhotoRoot", Path.Combine(Path.GetTempPath(), "rental-tests", Guid.NewGuid().ToString("N")));
        builder.UseSetting("RateLimits:AuthPerMinute", "10000");
        builder.UseSetting("RateLimits:WritesPerMinute", "10000");
        builder.UseSetting("RateLimits:SmartSearchPerMinute", "10000");
        builder.UseSetting("Listings:Ai:ApiKey", string.Empty);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailTransport>();
            services.AddSingleton<IEmailTransport>(Emails);
        });
    }
}

/// <summary>All integration tests share one database to keep the suite fast; tests create their own data.</summary>
[CollectionDefinition(Name)]
public sealed class ApiTestGroup : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
