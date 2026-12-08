using RentalPlatform.Identity.Contracts;
using RentalPlatform.Listings.Contracts;
using RentalPlatform.Messaging.Contracts;
using RentalPlatform.Messaging.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Messaging.Application;

/// <summary>A message; <see cref="PhotoUrl"/> is set when it carries a photo (then <see cref="Text"/> is the caption, possibly empty).</summary>
public sealed record MessageDto(
    Guid Id, Guid ConversationId, Guid SenderId, string Text, DateTimeOffset SentAt, DateTimeOffset? ReadAt, string? PhotoUrl = null);

/// <summary>
/// Chat photo URLs. The key holds two random GUIDs, so the URL itself is the capability: &lt;img&gt; tags send no bearer token.
/// </summary>
public static class ChatPhotoUrls
{
    public const string Prefix = "/api/chat-photos/";

    public static string? For(string? key) => key is null ? null : Prefix + key;
}

public sealed record ConversationDto(
    Guid Id,
    Guid ListingId,
    string ListingTitle,
    Guid OtherUserId,
    string OtherUserName,
    bool IAmOwner,
    string? LastMessage,
    DateTimeOffset LastMessageAt,
    int UnreadCount);

public sealed record StartConversationRequest(Guid ListingId, string Text);

public sealed record SendMessageRequest(string Text);

public sealed record StartedConversation(Guid ConversationId, MessageDto Message);

/// <summary>Read side for inboxes and message history.</summary>
public interface IMessagingQueries
{
    Task<IReadOnlyList<ConversationRow>> ConversationsAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<MessageDto>> MessagesAsync(Guid conversationId, DateTimeOffset? before, int take, CancellationToken cancellationToken);
}

public sealed record ConversationRow(
    Guid Id, Guid ListingId, Guid TenantId, Guid OwnerId, string? LastMessage, DateTimeOffset LastMessageAt, int UnreadCount);

/// <summary>Posting a message: spam check, save, live push, then a notification through the recipient's channels.</summary>
public sealed class MessagePoster(
    IConversationRepository conversations, IChatPhotoStorage photos, IRealtimePush push, INotifications notifications, TimeProvider clock)
{
    public async Task<Result<MessageDto>> PostAsync(Conversation conversation, Guid senderId, string text, string listingTitle, CancellationToken ct)
    {
        var spam = await CheckSpamAsync(senderId, text ?? string.Empty, ct);
        if (!spam.IsSuccess)
        {
            return spam.Error!;
        }

        var message = conversation.Post(senderId, text!, clock.GetUtcNow());
        return message.IsSuccess ? await DeliverAsync(conversation, message.Value!, listingTitle, ct) : message.Error!;
    }

    /// <summary>Stores the photo first, so a message never points at a missing file.</summary>
    public async Task<Result<MessageDto>> PostPhotoAsync(
        Conversation conversation, Guid senderId, MemoryStream photo, string extension, string? caption, string listingTitle, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(caption))
        {
            var spam = await CheckSpamAsync(senderId, caption, ct);
            if (!spam.IsSuccess)
            {
                return spam.Error!;
            }
        }

        var message = conversation.PostPhoto(senderId, extension, caption, clock.GetUtcNow());
        if (!message.IsSuccess)
        {
            return message.Error!;
        }

        photo.Position = 0;
        await photos.SaveAsync(message.Value!.PhotoKey!, photo, ct);
        return await DeliverAsync(conversation, message.Value!, listingTitle, ct);
    }

    private async Task<Result<Unit>> CheckSpamAsync(Guid senderId, string text, CancellationToken ct)
    {
        var recent = await conversations.RecentTextsAsync(senderId, clock.GetUtcNow() - SpamRules.Window, ct);
        return SpamRules.Check(text, recent);
    }

    private async Task<Result<MessageDto>> DeliverAsync(Conversation conversation, Message message, string listingTitle, CancellationToken ct)
    {
        conversations.Add(message);
        await conversations.SaveChangesAsync(ct);

        var dto = ToDto(message);
        var recipient = conversation.OtherParticipant(message.SenderId);
        await push.MessageReceivedAsync(recipient, dto, ct);
        await notifications.NotifyAsync(
            recipient,
            $"New message about \"{listingTitle}\"",
            dto.PhotoUrl is null ? Excerpt(dto.Text) : "📷 Photo" + (dto.Text.Length > 0 ? ": " + Excerpt(dto.Text) : string.Empty),
            $"/messages/{conversation.Id}",
            ct);
        return Result.Success(dto);
    }

    public static MessageDto ToDto(Message m) =>
        new(m.Id, m.ConversationId, m.SenderId, m.Text, m.SentAt, m.ReadAt, ChatPhotoUrls.For(m.PhotoKey));

    private static string Excerpt(string text) => text.Length <= 200 ? text : text[..200] + "…";
}

public sealed class StartConversationHandler(
    IConversationRepository conversations, IListingsModule listings, MessagePoster poster, TimeProvider clock)
{
    /// <summary>Opens (or reuses) the tenant's thread about an active listing and posts the first message.</summary>
    public async Task<Result<StartedConversation>> HandleAsync(Guid tenantId, StartConversationRequest request, CancellationToken ct)
    {
        var listing = await listings.GetSummaryAsync(request.ListingId, ct);
        if (listing is null || !listing.IsActive)
        {
            return AppError.NotFound("Listing not found.");
        }

        var conversation = await conversations.FindAsync(listing.Id, tenantId, ct);
        if (conversation is null)
        {
            var started = Conversation.Start(listing.Id, tenantId, listing.OwnerId, clock.GetUtcNow());
            if (!started.IsSuccess)
            {
                return started.Error!;
            }

            conversation = started.Value!;
            conversations.Add(conversation);
        }

        var message = await poster.PostAsync(conversation, tenantId, request.Text, listing.Title, ct);
        return message.IsSuccess ? Result.Success(new StartedConversation(conversation.Id, message.Value!)) : message.Error!;
    }
}

public sealed class SendMessageHandler(IConversationRepository conversations, IListingsModule listings, MessagePoster poster)
{
    public async Task<Result<MessageDto>> HandleAsync(Guid userId, Guid conversationId, SendMessageRequest request, CancellationToken ct)
    {
        var conversation = await conversations.GetAsync(conversationId, ct);
        if (conversation is null || !conversation.IsParticipant(userId))
        {
            return AppError.NotFound("Conversation not found.");
        }

        var listing = await listings.GetSummaryAsync(conversation.ListingId, ct);
        return await poster.PostAsync(conversation, userId, request.Text, listing?.Title ?? "your listing", ct);
    }
}

public sealed class MarkReadHandler(IConversationRepository conversations, IRealtimePush push, TimeProvider clock)
{
    /// <summary>Marks the other side's messages as read and, if anything changed, tells them (read receipts).</summary>
    public async Task<Result<int>> HandleAsync(Guid userId, Guid conversationId, CancellationToken ct)
    {
        var conversation = await conversations.GetAsync(conversationId, ct);
        if (conversation is null || !conversation.IsParticipant(userId))
        {
            return AppError.NotFound("Conversation not found.");
        }

        var now = clock.GetUtcNow();
        var changed = await conversations.MarkReadAsync(conversationId, userId, now, ct);
        if (changed > 0)
        {
            await push.MessagesReadAsync(conversation.OtherParticipant(userId), conversationId, now, ct);
        }

        return Result.Success(changed);
    }
}

public sealed class SendPhotoHandler(IConversationRepository conversations, IListingsModule listings, MessagePoster poster)
{
    /// <summary>Validates size and file signature (never the client's name or MIME type), then posts the photo.</summary>
    public async Task<Result<MessageDto>> HandleAsync(
        Guid userId, Guid conversationId, Stream content, long length, string? caption, CancellationToken ct)
    {
        var tooBig = AppError.Validation($"A photo must be at most {PhotoFormat.MaxBytes / 1024 / 1024} MB.");
        if (length is <= 0 or > PhotoFormat.MaxBytes)
        {
            return tooBig;
        }

        var conversation = await conversations.GetAsync(conversationId, ct);
        if (conversation is null || !conversation.IsParticipant(userId))
        {
            return AppError.NotFound("Conversation not found.");
        }

        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        if (buffer.Length > PhotoFormat.MaxBytes)
        {
            return tooBig;
        }

        var format = PhotoFormat.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, PhotoFormat.HeaderLength)));
        if (format is null)
        {
            return AppError.Validation("Only JPEG, PNG and WebP photos are accepted.");
        }

        var listing = await listings.GetSummaryAsync(conversation.ListingId, ct);
        return await poster.PostPhotoAsync(conversation, userId, buffer, format.Value.Extension, caption, listing?.Title ?? "your listing", ct);
    }
}

public sealed class TypingHandler(IConversationRepository conversations, IRealtimePush push)
{
    /// <summary>Relays "is typing" to the other participant; silently ignores conversations the user is not in.</summary>
    public async Task HandleAsync(Guid userId, Guid conversationId, CancellationToken ct)
    {
        var conversation = await conversations.GetAsync(conversationId, ct);
        if (conversation is not null && conversation.IsParticipant(userId))
        {
            await push.TypingAsync(conversation.OtherParticipant(userId), conversationId, ct);
        }
    }
}

public sealed class GetChatPhotoHandler(IChatPhotoStorage photos)
{
    /// <summary>Opens a chat photo by its capability key; content type follows the extension the server chose.</summary>
    public async Task<(Stream Content, string ContentType)?> HandleAsync(string key, CancellationToken ct)
    {
        var contentType = Path.GetExtension(key) switch
        {
            ".jpg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null,
        };
        if (contentType is null || !ChatPhotoKeys.IsValid(key))
        {
            return null;
        }

        var stream = await photos.OpenReadAsync(key, ct);
        return stream is null ? null : (stream, contentType);
    }
}

public sealed class InboxHandler(IMessagingQueries queries, IListingsModule listings, IUserDirectory users)
{
    public async Task<IReadOnlyList<ConversationDto>> HandleAsync(Guid userId, CancellationToken ct)
    {
        var rows = await queries.ConversationsAsync(userId, ct);
        var others = rows.Select(r => r.TenantId == userId ? r.OwnerId : r.TenantId).Distinct().ToList();
        var names = await users.GetDisplayNamesAsync(others, ct);

        var result = new List<ConversationDto>(rows.Count);
        foreach (var r in rows)
        {
            var other = r.TenantId == userId ? r.OwnerId : r.TenantId;
            var listing = await listings.GetSummaryAsync(r.ListingId, ct);
            result.Add(new ConversationDto(
                r.Id,
                r.ListingId,
                listing?.Title ?? "Removed listing",
                other,
                names.GetValueOrDefault(other, "User"),
                r.OwnerId == userId,
                r.LastMessage,
                r.LastMessageAt,
                r.UnreadCount));
        }

        return result;
    }
}

public sealed class MessageHistoryHandler(IConversationRepository conversations, IMessagingQueries queries)
{
    public const int MaxPage = 100;

    /// <summary>Newest first; pass the oldest SentAt you have as <paramref name="before"/> to load earlier messages.</summary>
    public async Task<Result<IReadOnlyList<MessageDto>>> HandleAsync(
        Guid userId, Guid conversationId, DateTimeOffset? before, int? take, CancellationToken ct)
    {
        var conversation = await conversations.GetAsync(conversationId, ct);
        if (conversation is null || !conversation.IsParticipant(userId))
        {
            return AppError.NotFound("Conversation not found.");
        }

        var size = Math.Clamp(take ?? 50, 1, MaxPage);
        return Result.Success(await queries.MessagesAsync(conversationId, before, size, ct));
    }
}
