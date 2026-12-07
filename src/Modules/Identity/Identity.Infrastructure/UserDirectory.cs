using Microsoft.EntityFrameworkCore;
using RentalPlatform.Identity.Contracts;
using RentalPlatform.Identity.Domain;
using RentalPlatform.Identity.Infrastructure.Persistence;

namespace RentalPlatform.Identity.Infrastructure;

public sealed class UserDirectory(IdentityDbContext db) : IUserDirectory
{
    public async Task<UserInfo?> FindAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var email = user.Email ?? string.Empty;
        return new UserInfo(
            user.Id,
            user.DisplayName ?? Profile.DefaultDisplayName(email),
            email,
            user.PreferredLanguage,
            user.EmailNotifications,
            user.LineNotifications,
            user.LineUserId,
            user.CreatedAt);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetDisplayNamesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var rows = await db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName, u.Email })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.Id, r => r.DisplayName ?? Profile.DefaultDisplayName(r.Email ?? string.Empty));
    }
}
