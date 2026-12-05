using RentalPlatform.Api.Endpoints;
using RentalPlatform.Api.Infrastructure;
using RentalPlatform.Identity.Infrastructure;
using RentalPlatform.Listings.Infrastructure;
using RentalPlatform.SharedKernel;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;
var connectionString = configuration.GetConnectionString("Default");

// Host services
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddAuthorization();
builder.Services.AddPlatformRateLimiting(configuration.GetSection("RateLimits").Get<RateLimitOptions>() ?? new RateLimitOptions());
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:3000"])
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

var smtp = configuration.GetSection("Email:Smtp").Get<SmtpOptions>() ?? new SmtpOptions();
if (string.IsNullOrWhiteSpace(smtp.Host))
{
    builder.Services.AddSingleton<IEmailTransport, LoggingEmailTransport>();
}
else
{
    builder.Services.AddSingleton(smtp);
    builder.Services.AddSingleton<IEmailTransport, SmtpEmailTransport>();
}

// Modules
var identityOptions = new IdentityModuleOptions();
configuration.GetSection("Identity").Bind(identityOptions);
builder.Services.AddIdentityModule(connectionString, identityOptions);
builder.Services.AddListingsModule(connectionString);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.MigrateModulesAsync();
}

app.MapOpenApi();
app.MapHealthChecks("/health");
app.MapIdentityEndpoints();

await app.RunAsync();

/// <summary>Exposed for WebApplicationFactory in integration tests.</summary>
public sealed partial class Program
{
}
