using Microsoft.AspNetCore.Identity;

namespace RentalPlatform.Identity.Infrastructure.Persistence;

/// <summary>ASP.NET Core Identity user with the profile fields of the rental platform.</summary>
public sealed class AppUser : IdentityUser<Guid>
{
    public string? DisplayName { get; set; }

    public string PreferredLanguage { get; set; } = "en";

    /// <summary>One of <see cref="Domain.InterfaceStyles"/>.</summary>
    public string InterfaceStyle { get; set; } = Domain.InterfaceStyles.Lagoon;

    public bool EmailNotifications { get; set; } = true;

    public bool LineNotifications { get; set; }

    public string? LineUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Set by a moderator; a banned user cannot sign in and every request with an old token is refused.</summary>
    public DateTimeOffset? BannedAt { get; set; }

    public string? BanReason { get; set; }
}
