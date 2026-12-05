using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RentalPlatform.Identity.Contracts;
using RentalPlatform.Identity.Infrastructure.Persistence;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Identity.Infrastructure;

/// <summary>Migrates the identity schema and grants the Moderator role to the configured accounts.</summary>
public sealed class IdentityModuleDatabase(
    IdentityDbContext db,
    RoleManager<IdentityRole<Guid>> roles,
    UserManager<AppUser> users,
    IdentityModuleOptions options) : IModuleDatabase
{
    public string ModuleName => "Identity";

    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await db.Database.MigrateAsync(cancellationToken);

        if (!await roles.RoleExistsAsync(Roles.Moderator))
        {
            await roles.CreateAsync(new IdentityRole<Guid>(Roles.Moderator));
        }

        // Accounts must register first; the role is granted on the next start.
        foreach (var email in options.ModeratorEmails)
        {
            var user = await users.FindByEmailAsync(email);
            if (user is not null && !await users.IsInRoleAsync(user, Roles.Moderator))
            {
                await users.AddToRoleAsync(user, Roles.Moderator);
            }
        }
    }
}
