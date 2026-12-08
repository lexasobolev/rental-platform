using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using RentalPlatform.Messaging.Application;

namespace RentalPlatform.Api.Infrastructure;

/// <summary>
/// Live updates for signed-in users. Clients post messages through the REST API; the only client-to-server
/// call is <see cref="Typing"/>. SignalR addresses users by their NameIdentifier claim, i.e. the user id.
/// </summary>
[Authorize]
public sealed class ChatHub(TypingHandler typing) : Hub
{
    public const string Path = "/hubs/chat";
    public const string MessageReceived = "messageReceived";
    public const string MessagesRead = "messagesRead";
    public const string TypingEvent = "typing";

    /// <summary>Called by the client (throttled there) while the user types in a conversation.</summary>
    public Task Typing(Guid conversationId) =>
        typing.HandleAsync(Context.User!.GetUserId(), conversationId, Context.ConnectionAborted);
}

public sealed class SignalRRealtimePush(IHubContext<ChatHub> hub) : IRealtimePush
{
    public Task MessageReceivedAsync(Guid recipientId, MessageDto message, CancellationToken cancellationToken) =>
        hub.Clients.User(recipientId.ToString()).SendAsync(ChatHub.MessageReceived, message, cancellationToken);

    public Task MessagesReadAsync(Guid recipientId, Guid conversationId, DateTimeOffset readAt, CancellationToken cancellationToken) =>
        hub.Clients.User(recipientId.ToString()).SendAsync(ChatHub.MessagesRead, new { conversationId, readAt }, cancellationToken);

    public Task TypingAsync(Guid recipientId, Guid conversationId, CancellationToken cancellationToken) =>
        hub.Clients.User(recipientId.ToString()).SendAsync(ChatHub.TypingEvent, new { conversationId }, cancellationToken);
}
