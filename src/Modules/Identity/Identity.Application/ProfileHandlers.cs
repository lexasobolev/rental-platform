using RentalPlatform.Identity.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Identity.Application;

/// <summary>Profile as returned to its owner. Never exposed for other users.</summary>
public sealed record ProfileDto(
    Guid Id,
    string Email,
    bool EmailConfirmed,
    string DisplayName,
    string? Phone,
    string PreferredLanguage,
    bool EmailNotifications,
    bool LineNotifications,
    string? LineUserId,
    bool IsModerator,
    string InterfaceStyle = InterfaceStyles.Lagoon);

public sealed record SetInterfaceStyleCommand(string? Style);

public sealed record UpdateProfileCommand(
    string? DisplayName,
    string? Phone,
    string? PreferredLanguage,
    bool EmailNotifications,
    bool LineNotifications,
    string? LineUserId);

/// <summary>Persistence port for profiles, implemented on top of ASP.NET Core Identity.</summary>
public interface IProfileStore
{
    Task<ProfileDto?> GetAsync(Guid userId, CancellationToken cancellationToken);

    Task<bool> SaveAsync(Guid userId, Profile profile, CancellationToken cancellationToken);

    Task<bool> SetInterfaceStyleAsync(Guid userId, string style, CancellationToken cancellationToken);
}

public sealed class SetInterfaceStyleHandler(IProfileStore store)
{
    /// <summary>Saves which of the site's looks the user prefers, so it follows them to other devices.</summary>
    public async Task<Result<ProfileDto>> HandleAsync(Guid userId, SetInterfaceStyleCommand command, CancellationToken cancellationToken)
    {
        var style = command.Style?.Trim().ToLowerInvariant();
        if (style is null || !InterfaceStyles.All.Contains(style))
        {
            return AppError.Validation("Interface style must be one of: lagoon, notes, nomad.");
        }

        if (!await store.SetInterfaceStyleAsync(userId, style, cancellationToken))
        {
            return AppError.NotFound("User not found.");
        }

        return Result.Success((await store.GetAsync(userId, cancellationToken))!);
    }
}

public sealed class GetProfileHandler(IProfileStore store)
{
    public async Task<Result<ProfileDto>> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await store.GetAsync(userId, cancellationToken);
        return profile is null ? AppError.NotFound("User not found.") : Result.Success(profile);
    }
}

public sealed class UpdateProfileHandler(IProfileStore store)
{
    public async Task<Result<ProfileDto>> HandleAsync(Guid userId, UpdateProfileCommand command, CancellationToken cancellationToken)
    {
        var profile = Profile.Create(
            command.DisplayName,
            command.Phone,
            command.PreferredLanguage,
            command.EmailNotifications,
            command.LineNotifications,
            command.LineUserId);
        if (!profile.IsSuccess)
        {
            return profile.Error!;
        }

        if (!await store.SaveAsync(userId, profile.Value!, cancellationToken))
        {
            return AppError.NotFound("User not found.");
        }

        var saved = await store.GetAsync(userId, cancellationToken);
        return Result.Success(saved!);
    }
}
