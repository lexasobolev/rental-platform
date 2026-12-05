namespace RentalPlatform.Messaging.Contracts;

/// <summary>
/// Sends a notification to a user through the channels they enabled (email, LINE).
/// Delivery is asynchronous: the call only queues the notification.
/// </summary>
public interface INotifications
{
    /// <param name="text">Plain text; channels encode it as needed.</param>
    /// <param name="link">Relative link into the web app, e.g. "/listings/{id}".</param>
    Task NotifyAsync(Guid userId, string subject, string text, string? link, CancellationToken cancellationToken);
}
