using RentalPlatform.Listings.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddListingsModule(builder.Configuration.GetConnectionString("Default"));

var app = builder.Build();

app.MapHealthChecks("/health");

await app.RunAsync();

/// <summary>Exposed for WebApplicationFactory in integration tests.</summary>
public sealed partial class Program
{
}
