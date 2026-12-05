using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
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
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// The API authenticates with bearer tokens only; cookies are never accepted for protected endpoints,
// which is why form uploads do not need antiforgery tokens.
builder.Services.AddAuthorizationBuilder()
    .SetDefaultPolicy(new AuthorizationPolicyBuilder(IdentityConstants.BearerScheme).RequireAuthenticatedUser().Build());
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
builder.Services.AddListingsModule(
    connectionString,
    configuration.GetSection("Listings").Get<ListingsModuleOptions>() ?? new ListingsModuleOptions());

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
app.MapListingsEndpoints();

await app.RunAsync();

/// <summary>Exposed for WebApplicationFactory in integration tests.</summary>
public sealed partial class Program
{
}
