using System.Text.RegularExpressions;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Messaging.Domain;

public sealed class Message
{
    internal Message(Guid id, Guid conversationId, Guid senderId, string text, DateTimeOffset sentAt, string? photoKey = null)
    {
        Id = id;
        ConversationId = conversationId;
        SenderId = senderId;
        Text = text;
        SentAt = sentAt;
        PhotoKey = photoKey;
    }

    private Message()
    {
    }

    public Guid Id { get; private set; }

    public Guid ConversationId { get; private set; }

    public Guid SenderId { get; private set; }

    public string Text { get; private set; } = string.Empty;

    public DateTimeOffset SentAt { get; private set; }

    /// <summary>Storage key of an attached photo ("&lt;conversation&gt;/&lt;random&gt;.&lt;ext&gt;"); null for text-only messages.</summary>
    public string? PhotoKey { get; private set; }

    /// <summary>When the recipient read it; null while unread.</summary>
    public DateTimeOffset? ReadAt { get; private set; }

    public void MarkRead(DateTimeOffset now) => ReadAt ??= now;
}

public static class MessageText
{
    public const int MaxLength = 2000;

    /// <summary>A photo caption may be empty; otherwise the same limit as a message applies.</summary>
    public static Result<string> NormalizeCaption(string? text)
    {
        var clean = text?.Trim() ?? string.Empty;
        return clean.Length > MaxLength
            ? AppError.Validation($"A caption must be at most {MaxLength} characters.")
            : Result.Success(clean);
    }

    public static Result<string> Normalize(string? text)
    {
        var clean = text?.Trim() ?? string.Empty;
        return clean.Length is 0 or > MaxLength
            ? AppError.Validation($"A message must be 1–{MaxLength} characters.")
            : Result.Success(clean);
    }
}

/// <summary>Format of chat photo storage keys, checked again before any file access (defence against path traversal).</summary>
public static partial class ChatPhotoKeys
{
    public static bool IsValid(string? key) => key is not null && Format().IsMatch(key);

    [GeneratedRegex("^[0-9a-f]{32}/[0-9a-f]{32}\\.(jpg|png|webp)$")]
    private static partial Regex Format();
}
