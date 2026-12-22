using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using RentalPlatform.Api.Endpoints;
using RentalPlatform.Api.Infrastructure;
using RentalPlatform.Identity.Contracts;
using RentalPlatform.Identity.Infrastructure;
using RentalPlatform.Listings.Infrastructure;
using RentalPlatform.Messaging.Application;
using RentalPlatform.Messaging.Infrastructure;
using RentalPlatform.Moderation.Infrastructure;
using RentalPlatform.SharedKernel;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;
var connectionString = configuration.GetConnectionString("Default");

// Host services
builder.Services.AddProblemDetails();

// The browser reaches the API through the Next.js rewrite (and later a reverse proxy), so the TCP peer is the proxy.
// Trust X-Forwarded-For from loopback proxies (the defaults) plus any listed in "ForwardedHeaders:KnownProxies";
// otherwise every visitor shares one rate-limit bucket.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    foreach (var proxy in configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
    {
        options.KnownProxies.Add(System.Net.IPAddress.Parse(proxy));
    }

    // In Docker the proxy (Caddy) has no fixed address, only a known network, e.g. "172.30.0.0/24".
    foreach (var network in configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [])
    {
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
    }
});

// Bearer tokens and signed photo links are protected with Data Protection keys; in a container they must live on a
// volume, or every redeploy signs everyone out.
if (configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
{
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath));
}
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// The API authenticates with bearer tokens only; cookies are never accepted for protected endpoints,
// which is why form uploads do not need antiforgery tokens.
builder.Services.AddAuthorizationBuilder()
    .SetDefaultPolicy(new AuthorizationPolicyBuilder(IdentityConstants.BearerScheme).RequireAuthenticatedUser().Build())
    .AddPolicy(ModerationEndpoints.ModeratorPolicy, p => p
        .AddAuthenticationSchemes(IdentityConstants.BearerScheme)
        .RequireRole(Roles.Moderator));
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

builder.Services.AddMessagingModule(
    connectionString,
    configuration.GetSection("Messaging").Get<MessagingModuleOptions>() ?? new MessagingModuleOptions());

builder.Services.AddModerationModule(connectionString);

// Real-time: browsers cannot set headers on WebSocket requests, so the hub accepts the token in the query string.
builder.Services.AddSignalR();
builder.Services.AddSingleton<IRealtimePush, SignalRRealtimePush>();
builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, o => o.Events = new BearerTokenEvents
{
    OnMessageReceived = context =>
    {
        var token = context.Request.Query["access_token"];
        if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments(ChatHub.Path))
        {
            context.Token = token;
        }

        return Task.CompletedTask;
    },
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseMiddleware<BanGate>();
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
app.MapMessagingEndpoints();
app.MapModerationEndpoints();
app.MapHub<ChatHub>(ChatHub.Path);

await app.RunAsync();

/// <summary>Exposed for WebApplicationFactory in integration tests.</summary>
public sealed partial class Program
{
}
