using Microsoft.AspNetCore.Identity;
using RentalPlatform.Identity.Application;
using RentalPlatform.Identity.Contracts;
using RentalPlatform.Identity.Domain;
using RentalPlatform.Identity.Infrastructure.Persistence;

namespace RentalPlatform.Identity.Infrastructure;

public sealed class ProfileStore(UserManager<AppUser> users) : IProfileStore
{
    public async Task<ProfileDto?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return null;
        }

        var email = user.Email ?? string.Empty;
        return new ProfileDto(
            user.Id,
            email,
            user.EmailConfirmed,
            user.DisplayName ?? Profile.DefaultDisplayName(email),
            user.PhoneNumber,
            user.PreferredLanguage,
            user.EmailNotifications,
            user.LineNotifications,
            user.LineUserId,
            await users.IsInRoleAsync(user, Roles.Moderator),
            user.InterfaceStyle);
    }

    public async Task<bool> SetInterfaceStyleAsync(Guid userId, string style, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return false;
        }

        user.InterfaceStyle = style;
        return (await users.UpdateAsync(user)).Succeeded;
    }

    public async Task<bool> SaveAsync(Guid userId, Profile profile, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return false;
        }

        user.DisplayName = profile.DisplayName;
        user.PhoneNumber = profile.Phone;
        user.PreferredLanguage = profile.PreferredLanguage;
        user.EmailNotifications = profile.EmailNotifications;
        user.LineNotifications = profile.LineNotifications;
        user.LineUserId = profile.LineUserId;
        var result = await users.UpdateAsync(user);
        return result.Succeeded;
    }
}
