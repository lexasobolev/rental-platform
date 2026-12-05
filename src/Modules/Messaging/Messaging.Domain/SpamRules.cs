using System.Text.RegularExpressions;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Messaging.Domain;

/// <summary>
/// Cheap checks against message spam: link flooding, repeating the same text and sending too fast.
/// <paramref name="recentTexts"/> are the sender's messages from the last <see cref="Window"/>.
/// </summary>
public static partial class SpamRules
{
    public const int MaxLinks = 3;
    public const int MaxMessagesPerWindow = 10;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static Result<Unit> Check(string text, IReadOnlyCollection<string> recentTexts)
    {
        if (Links().Count(text) > MaxLinks)
        {
            return AppError.Validation($"A message may contain at most {MaxLinks} links.");
        }

        if (recentTexts.Count >= MaxMessagesPerWindow)
        {
            return AppError.Validation("You are sending messages too fast. Please wait a minute.");
        }

        var normalized = text.Trim();
        if (recentTexts.Any(t => string.Equals(t.Trim(), normalized, StringComparison.OrdinalIgnoreCase)))
        {
            return AppError.Validation("The same message was just sent.");
        }

        return Result.Ok();
    }

    [GeneratedRegex(@"(https?://|www\.)\S+", RegexOptions.IgnoreCase)]
    private static partial Regex Links();
}
