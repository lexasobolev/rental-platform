namespace RentalPlatform.Identity.Contracts;

/// <summary>An account as moderators see it.</summary>
public sealed record AccountView(
    Guid Id, string Email, string DisplayName, DateTimeOffset CreatedAt, bool IsModerator, DateTimeOffset? BannedAt, string? BanReason);

/// <summary>Account administration for the moderation module. Callers check permissions and log the action.</summary>
public interface IUserAdministration
{
    /// <summary>Newest first; <paramref name="query"/> matches email or display name (case-insensitive).</summary>
    Task<IReadOnlyList<AccountView>> SearchAsync(string? query, int take, CancellationToken cancellationToken);

    Task<AccountView?> GetAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Blocks sign-in, ends current sessions (refresh tokens stop working, access tokens are refused). False if not found.</summary>
    Task<bool> BanAsync(Guid userId, string reason, DateTimeOffset now, CancellationToken cancellationToken);

    Task<bool> UnbanAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Checked on every authenticated request; cached for a short time.</summary>
    Task<bool> IsBannedAsync(Guid userId, CancellationToken cancellationToken);
}
