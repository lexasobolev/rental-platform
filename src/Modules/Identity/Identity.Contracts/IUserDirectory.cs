namespace RentalPlatform.Identity.Contracts;

/// <summary>Public, read-only view of a user for other modules (display names, notification routing).</summary>
public sealed record UserInfo(
    Guid Id,
    string DisplayName,
    string Email,
    string PreferredLanguage,
    bool EmailNotifications,
    bool LineNotifications,
    string? LineUserId,
    DateTimeOffset CreatedAt);

/// <summary>The only way other modules may read user data.</summary>
public interface IUserDirectory
{
    Task<UserInfo?> FindAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, string>> GetDisplayNamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);
}
