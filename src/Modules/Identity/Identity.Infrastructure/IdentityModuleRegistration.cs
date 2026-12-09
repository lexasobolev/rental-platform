using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RentalPlatform.Identity.Application;
using RentalPlatform.Identity.Contracts;
using RentalPlatform.Identity.Infrastructure.Persistence;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Identity.Infrastructure;

/// <summary>Settings bound from the "Identity" configuration section.</summary>
public sealed class IdentityModuleOptions
{
    /// <summary>Users must confirm their email before they can sign in.</summary>
    public bool RequireConfirmedEmail { get; set; } = true;

    /// <summary>Emails of accounts that get the Moderator role on startup.</summary>
    public IList<string> ModeratorEmails { get; } = [];
}

public static class IdentityModuleRegistration
{
    public const int MaxFailedSignInAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public static IServiceCollection AddIdentityModule(
        this IServiceCollection services,
        string? connectionString,
        IdentityModuleOptions options)
    {
        services.AddSingleton(options);
        services.AddDbContext<IdentityDbContext>(o =>
            o.UseNpgsql(connectionString, x => x.MigrationsHistoryTable("__EFMigrationsHistory", IdentityDbContext.Schema)));

        services.AddIdentityApiEndpoints<AppUser>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.SignIn.RequireConfirmedEmail = options.RequireConfirmedEmail;
                o.Password.RequiredLength = 8;
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequireUppercase = false;
                o.Lockout.AllowedForNewUsers = true;
                o.Lockout.MaxFailedAccessAttempts = MaxFailedSignInAttempts;
                o.Lockout.DefaultLockoutTimeSpan = LockoutDuration;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<IdentityDbContext>();

        services.AddTransient<IEmailSender<AppUser>, IdentityEmailSender>();
        services.AddScoped<IProfileStore, ProfileStore>();
        services.AddScoped<IUserDirectory, UserDirectory>();
        services.AddMemoryCache();
        services.AddScoped<IUserAdministration, UserAdministration>();
        services.AddScoped<IModuleDatabase, IdentityModuleDatabase>();
        services.AddScoped<GetProfileHandler>();
        services.AddScoped<UpdateProfileHandler>();
        services.AddScoped<SetInterfaceStyleHandler>();
        return services;
    }
}
