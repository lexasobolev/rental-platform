using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using RentalPlatform.Messaging.Application;

namespace RentalPlatform.Api.Infrastructure;

/// <summary>
/// Live updates for signed-in users. Clients only listen; they post messages through the REST API.
/// SignalR addresses users by their NameIdentifier claim, i.e. the user id.
/// </summary>
[Authorize]
public sealed class ChatHub : Hub
{
    public const string Path = "/hubs/chat";
    public const string MessageReceived = "messageReceived";
}

public sealed class SignalRRealtimePush(IHubContext<ChatHub> hub) : IRealtimePush
{
    public Task MessageReceivedAsync(Guid recipientId, MessageDto message, CancellationToken cancellationToken) =>
        hub.Clients.User(recipientId.ToString()).SendAsync(ChatHub.MessageReceived, message, cancellationToken);
}
