using RentalPlatform.Identity.Contracts;
using RentalPlatform.Messaging.Contracts;

namespace RentalPlatform.Messaging.Application;

public enum NotificationChannel
{
    Email,
    Line,
}

/// <summary>A notification addressed to one channel of one user, ready for delivery.</summary>
public sealed record OutgoingNotification(NotificationChannel Channel, string Address, string Subject, string Text, string? Link);

/// <summary>Background delivery outbox (in-memory channel in the MVP).</summary>
public interface INotificationOutbox
{
    ValueTask EnqueueAsync(OutgoingNotification notification, CancellationToken cancellationToken);
}

/// <summary>Resolves the user's enabled channels and queues one delivery per channel.</summary>
public sealed class NotificationService(IUserDirectory users, INotificationOutbox outbox) : INotifications
{
    public async Task NotifyAsync(Guid userId, string subject, string text, string? link, CancellationToken cancellationToken)
    {
        var user = await users.FindAsync(userId, cancellationToken);
        if (user is null)
        {
            return;
        }

        if (user.EmailNotifications && !string.IsNullOrEmpty(user.Email))
        {
            await outbox.EnqueueAsync(new OutgoingNotification(NotificationChannel.Email, user.Email, subject, text, link), cancellationToken);
        }

        if (user.LineNotifications && user.LineUserId is { } lineId)
        {
            await outbox.EnqueueAsync(new OutgoingNotification(NotificationChannel.Line, lineId, subject, text, link), cancellationToken);
        }
    }
}
