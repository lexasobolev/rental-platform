using RentalPlatform.Messaging.Domain;

namespace RentalPlatform.Messaging.Application;

public interface IConversationRepository
{
    Task<Conversation?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<Conversation?> FindAsync(Guid listingId, Guid tenantId, CancellationToken cancellationToken);

    void Add(Conversation conversation);

    void Add(Message message);

    /// <summary>Texts the user sent since <paramref name="since"/>, for <see cref="SpamRules"/>.</summary>
    Task<IReadOnlyList<string>> RecentTextsAsync(Guid senderId, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>Marks every message the other participant sent as read; returns how many changed.</summary>
    Task<int> MarkReadAsync(Guid conversationId, Guid readerId, DateTimeOffset now, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IViewingRepository
{
    Task<Viewing?> GetAsync(Guid id, CancellationToken cancellationToken);

    void Add(Viewing viewing);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>Pushes events to the user's open browser tabs (SignalR in the API host).</summary>
public interface IRealtimePush
{
    Task MessageReceivedAsync(Guid recipientId, MessageDto message, CancellationToken cancellationToken);

    /// <summary>The other participant read everything up to <paramref name="readAt"/> (read receipts).</summary>
    Task MessagesReadAsync(Guid recipientId, Guid conversationId, DateTimeOffset readAt, CancellationToken cancellationToken);

    /// <summary>The other participant is typing; clients show it for a few seconds.</summary>
    Task TypingAsync(Guid recipientId, Guid conversationId, CancellationToken cancellationToken);
}

/// <summary>Binary storage for photos sent in conversations (local disk in the MVP, see ADR-005).</summary>
public interface IChatPhotoStorage
{
    Task SaveAsync(string key, Stream content, CancellationToken cancellationToken);

    /// <summary>Returns null when the file does not exist.</summary>
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken);
}
