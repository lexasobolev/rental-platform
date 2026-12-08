using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RentalPlatform.Identity.Contracts;
using RentalPlatform.Identity.Domain;
using RentalPlatform.Identity.Infrastructure.Persistence;

namespace RentalPlatform.Identity.Infrastructure;

public sealed class UserAdministration(IdentityDbContext db, UserManager<AppUser> users, IMemoryCache cache) : IUserAdministration
{
    /// <summary>How long a "not banned" answer may be reused; a ban on this instance clears it at once.</summary>
    public static readonly TimeSpan BanCheckCache = TimeSpan.FromSeconds(30);

    public async Task<IReadOnlyList<AccountView>> SearchAsync(string? query, int take, CancellationToken cancellationToken)
    {
        var accounts = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var pattern = $"%{query.Trim().Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal)}%";
            accounts = accounts.Where(u => EF.Functions.ILike(u.Email!, pattern) || EF.Functions.ILike(u.DisplayName!, pattern));
        }

        var rows = await accounts.OrderByDescending(u => u.CreatedAt).Take(take).ToListAsync(cancellationToken);
        var moderators = await ModeratorIdsAsync(rows.Select(r => r.Id).ToList(), cancellationToken);
        return rows.Select(u => ToView(u, moderators.Contains(u.Id))).ToList();
    }

    public async Task<AccountView?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return user is null ? null : ToView(user, (await ModeratorIdsAsync([userId], cancellationToken)).Count > 0);
    }

    public async Task<bool> BanAsync(Guid userId, string reason, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return false;
        }

        user.BannedAt = now;
        user.BanReason = reason.Trim();
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;
        await users.UpdateAsync(user);

        // A new security stamp makes existing refresh tokens fail; access tokens are caught by IsBannedAsync.
        await users.UpdateSecurityStampAsync(user);
        cache.Remove(CacheKey(userId));
        return true;
    }

    public async Task<bool> UnbanAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return false;
        }

        user.BannedAt = null;
        user.BanReason = null;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        await users.UpdateAsync(user);
        cache.Remove(CacheKey(userId));
        return true;
    }

    public async Task<bool> IsBannedAsync(Guid userId, CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(CacheKey(userId), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = BanCheckCache;
            return await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.BannedAt != null, cancellationToken);
        });

    private static string CacheKey(Guid userId) => $"banned:{userId:N}";

    private async Task<HashSet<Guid>> ModeratorIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        var moderatorIds = await db.UserRoles
            .Where(ur => ids.Contains(ur.UserId))
            .Join(db.Roles.Where(r => r.Name == Roles.Moderator), ur => ur.RoleId, r => r.Id, (ur, _) => ur.UserId)
            .ToListAsync(cancellationToken);
        return moderatorIds.ToHashSet();
    }

    private static AccountView ToView(AppUser u, bool isModerator)
    {
        var email = u.Email ?? string.Empty;
        return new AccountView(u.Id, email, u.DisplayName ?? Profile.DefaultDisplayName(email), u.CreatedAt, isModerator, u.BannedAt, u.BanReason);
    }
}
