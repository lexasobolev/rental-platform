using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using RentalPlatform.Identity.Contracts;
using RentalPlatform.Messaging.Application;

namespace RentalPlatform.Api.Infrastructure;

/// <summary>
/// Live updates for signed-in users. Clients post messages through the REST API; the only client-to-server
/// call is <see cref="Typing"/>. SignalR addresses users by their NameIdentifier claim, i.e. the user id.
/// </summary>
[Authorize]
public sealed class ChatHub(TypingHandler typing, IUserAdministration accounts) : Hub
{
    public const string Path = "/hubs/chat";
    public const string MessageReceived = "messageReceived";
    public const string MessagesRead = "messagesRead";
    public const string TypingEvent = "typing";

    /// <summary>Called by the client (throttled there) while the user types in a conversation.</summary>
    public async Task Typing(Guid conversationId)
    {
        // BanGate stops new connections of banned users; this covers a connection opened before the ban.
        var userId = Context.User!.GetUserId();
        if (await accounts.IsBannedAsync(userId, Context.ConnectionAborted))
        {
            Context.Abort();
            return;
        }

        await typing.HandleAsync(userId, conversationId, Context.ConnectionAborted);
    }
}

/// <summary>Pushes events to a user's open connections; a banned user's connections (opened before the ban) get nothing.</summary>
public sealed class SignalRRealtimePush(IHubContext<ChatHub> hub, IServiceScopeFactory scopes) : IRealtimePush
{
    public Task MessageReceivedAsync(Guid recipientId, MessageDto message, CancellationToken cancellationToken) =>
        SendAsync(recipientId, ChatHub.MessageReceived, message, cancellationToken);

    public Task MessagesReadAsync(Guid recipientId, Guid conversationId, DateTimeOffset readAt, CancellationToken cancellationToken) =>
        SendAsync(recipientId, ChatHub.MessagesRead, new { conversationId, readAt }, cancellationToken);

    public Task TypingAsync(Guid recipientId, Guid conversationId, CancellationToken cancellationToken) =>
        SendAsync(recipientId, ChatHub.TypingEvent, new { conversationId }, cancellationToken);

    private async Task SendAsync(Guid recipientId, string method, object payload, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        if (await scope.ServiceProvider.GetRequiredService<IUserAdministration>().IsBannedAsync(recipientId, cancellationToken))
        {
            return;
        }

        await hub.Clients.User(recipientId.ToString()).SendAsync(method, payload, cancellationToken);
    }
}
