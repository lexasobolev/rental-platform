using System.Text.RegularExpressions;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Identity.Domain;

/// <summary>Editable part of a user account. Validation rules live here, persistence in Infrastructure.</summary>
public sealed partial record Profile(
    string DisplayName,
    string? Phone,
    string PreferredLanguage,
    bool EmailNotifications,
    bool LineNotifications,
    string? LineUserId)
{
    public const int DisplayNameMinLength = 2;
    public const int DisplayNameMaxLength = 50;

    /// <summary>Languages the product is translated into.</summary>
    public static readonly IReadOnlySet<string> SupportedLanguages = new HashSet<string>(StringComparer.Ordinal) { "en", "ru", "th" };

    /// <summary>Validates and normalizes user input. Phone numbers must be in international format (+66...).</summary>
    public static Result<Profile> Create(
        string? displayName,
        string? phone,
        string? preferredLanguage,
        bool emailNotifications,
        bool lineNotifications,
        string? lineUserId)
    {
        var name = displayName?.Trim() ?? string.Empty;
        if (name.Length is < DisplayNameMinLength or > DisplayNameMaxLength)
        {
            return AppError.Validation($"Display name must be {DisplayNameMinLength}–{DisplayNameMaxLength} characters.");
        }

        var normalizedPhone = string.IsNullOrWhiteSpace(phone) ? null : NonDigits().Replace(phone, string.Empty);
        if (normalizedPhone is not null)
        {
            if (!phone!.TrimStart().StartsWith('+') || normalizedPhone.Length is < 8 or > 15)
            {
                return AppError.Validation("Phone must be in international format, e.g. +66812345678.");
            }

            normalizedPhone = "+" + normalizedPhone;
        }

        var language = (preferredLanguage ?? "en").Trim().ToLowerInvariant();
        if (!SupportedLanguages.Contains(language))
        {
            return AppError.Validation("Preferred language must be one of: en, ru, th.");
        }

        var line = string.IsNullOrWhiteSpace(lineUserId) ? null : lineUserId.Trim();
        if (lineNotifications && line is null)
        {
            return AppError.Validation("LINE notifications need a LINE user id.");
        }

        return Result.Success(new Profile(name, normalizedPhone, language, emailNotifications, lineNotifications, line));
    }

    /// <summary>
    /// Display name for accounts that have not set one yet: the part of the email before '@' (and before any
    /// "+tag", which people use for private filtering and should not be shown to others).
    /// </summary>
    public static string DefaultDisplayName(string email)
    {
        var at = email.IndexOf('@', StringComparison.Ordinal);
        var local = at > 0 ? email[..at] : email;
        var plus = local.IndexOf('+', StringComparison.Ordinal);
        local = plus > 0 ? local[..plus] : local;
        return local.Length > DisplayNameMaxLength ? local[..DisplayNameMaxLength] : local;
    }

    [GeneratedRegex(@"\D")]
    private static partial Regex NonDigits();
}
