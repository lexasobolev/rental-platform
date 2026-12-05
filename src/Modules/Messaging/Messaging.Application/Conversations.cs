using RentalPlatform.Identity.Contracts;
using RentalPlatform.Listings.Contracts;
using RentalPlatform.Messaging.Contracts;
using RentalPlatform.Messaging.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Messaging.Application;

public sealed record MessageDto(Guid Id, Guid ConversationId, Guid SenderId, string Text, DateTimeOffset SentAt, DateTimeOffset? ReadAt);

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
public sealed class MessagePoster(IConversationRepository conversations, IRealtimePush push, INotifications notifications, TimeProvider clock)
{
    public async Task<Result<MessageDto>> PostAsync(Conversation conversation, Guid senderId, string text, string listingTitle, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var recent = await conversations.RecentTextsAsync(senderId, now - SpamRules.Window, ct);
        var spam = SpamRules.Check(text ?? string.Empty, recent);
        if (!spam.IsSuccess)
        {
            return spam.Error!;
        }

        var message = conversation.Post(senderId, text!, now);
        if (!message.IsSuccess)
        {
            return message.Error!;
        }

        conversations.Add(message.Value!);
        await conversations.SaveChangesAsync(ct);

        var dto = ToDto(message.Value!);
        var recipient = conversation.OtherParticipant(senderId);
        await push.MessageReceivedAsync(recipient, dto, ct);
        await notifications.NotifyAsync(
            recipient,
            $"New message about \"{listingTitle}\"",
            Excerpt(dto.Text),
            $"/messages/{conversation.Id}",
            ct);
        return Result.Success(dto);
    }

    public static MessageDto ToDto(Message m) => new(m.Id, m.ConversationId, m.SenderId, m.Text, m.SentAt, m.ReadAt);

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

public sealed class MarkReadHandler(IConversationRepository conversations, TimeProvider clock)
{
    public async Task<Result<int>> HandleAsync(Guid userId, Guid conversationId, CancellationToken ct)
    {
        var conversation = await conversations.GetAsync(conversationId, ct);
        if (conversation is null || !conversation.IsParticipant(userId))
        {
            return AppError.NotFound("Conversation not found.");
        }

        return Result.Success(await conversations.MarkReadAsync(conversationId, userId, clock.GetUtcNow(), ct));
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
