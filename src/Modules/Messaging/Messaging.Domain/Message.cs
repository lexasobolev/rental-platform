using RentalPlatform.SharedKernel;

namespace RentalPlatform.Messaging.Domain;

public sealed class Message
{
    internal Message(Guid id, Guid conversationId, Guid senderId, string text, DateTimeOffset sentAt)
    {
        Id = id;
        ConversationId = conversationId;
        SenderId = senderId;
        Text = text;
        SentAt = sentAt;
    }

    private Message()
    {
    }

    public Guid Id { get; private set; }

    public Guid ConversationId { get; private set; }

    public Guid SenderId { get; private set; }

    public string Text { get; private set; } = string.Empty;

    public DateTimeOffset SentAt { get; private set; }

    /// <summary>When the recipient read it; null while unread.</summary>
    public DateTimeOffset? ReadAt { get; private set; }

    public void MarkRead(DateTimeOffset now) => ReadAt ??= now;
}

public static class MessageText
{
    public const int MaxLength = 2000;

    public static Result<string> Normalize(string? text)
    {
        var clean = text?.Trim() ?? string.Empty;
        return clean.Length is 0 or > MaxLength
            ? AppError.Validation($"A message must be 1–{MaxLength} characters.")
            : Result.Success(clean);
    }
}
