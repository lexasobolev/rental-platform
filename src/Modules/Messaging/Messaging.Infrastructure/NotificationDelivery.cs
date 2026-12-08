using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RentalPlatform.Messaging.Application;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Messaging.Infrastructure;

/// <summary>In-memory outbox. Notifications queued before a crash are lost; acceptable for the MVP (see module CLAUDE.md).</summary>
public sealed class InMemoryNotificationOutbox : INotificationOutbox
{
    private readonly Channel<OutgoingNotification> _channel = Channel.CreateBounded<OutgoingNotification>(
        new BoundedChannelOptions(10_000) { FullMode = BoundedChannelFullMode.DropOldest });

    public ChannelReader<OutgoingNotification> Reader => _channel.Reader;

    public ValueTask EnqueueAsync(OutgoingNotification notification, CancellationToken cancellationToken) =>
        _channel.Writer.WriteAsync(notification, cancellationToken);
}

/// <summary>Delivers queued notifications one by one; a failed delivery is logged and skipped.</summary>
public sealed partial class NotificationDispatcher(
    InMemoryNotificationOutbox outbox,
    IServiceScopeFactory scopes,
    ILogger<NotificationDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var notification in outbox.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var sender = scope.ServiceProvider.GetRequiredService<NotificationSender>();
                await sender.SendAsync(notification, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogDeliveryFailed(logger, ex, notification.Channel);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notification delivery over {Channel} failed")]
    private static partial void LogDeliveryFailed(ILogger logger, Exception exception, NotificationChannel channel);
}

/// <summary>Settings bound from the "Messaging" configuration section.</summary>
public sealed class MessagingModuleOptions
{
    /// <summary>Base URL of the web app, used to turn relative links into absolute ones in emails.</summary>
    public Uri WebBaseUrl { get; set; } = new("http://localhost:3000");

    /// <summary>LINE Messaging API channel access token; LINE delivery is disabled when empty.</summary>
    public string? LineChannelAccessToken { get; set; }

    /// <summary>Folder for photos sent in conversations (local storage, ADR-005).</summary>
    public string PhotoRoot { get; set; } = Path.Combine("data", "chat-photos");
}

/// <summary>Formats a notification for its channel and sends it.</summary>
public sealed partial class NotificationSender(
    IEmailTransport email,
    IHttpClientFactory http,
    MessagingModuleOptions options,
    ILogger<NotificationSender> logger)
{
    public const string LineClient = "line";

    public async Task SendAsync(OutgoingNotification n, CancellationToken cancellationToken)
    {
        var link = n.Link is null ? null : new Uri(options.WebBaseUrl, n.Link).ToString();
        switch (n.Channel)
        {
            case NotificationChannel.Email:
                var body = $"<p>{WebUtility.HtmlEncode(n.Text)}</p>"
                    + (link is null ? string.Empty : $"<p><a href=\"{WebUtility.HtmlEncode(link)}\">Open</a></p>");
                await email.SendAsync(new EmailMessage(n.Address, n.Subject, body), cancellationToken);
                break;

            case NotificationChannel.Line when !string.IsNullOrEmpty(options.LineChannelAccessToken):
                using (var client = http.CreateClient(LineClient))
                {
                    using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("https://api.line.me/v2/bot/message/push"))
                    {
                        Content = JsonContent.Create(new
                        {
                            to = n.Address,
                            messages = new[] { new { type = "text", text = $"{n.Subject}\n{n.Text}" + (link is null ? string.Empty : $"\n{link}") } },
                        }),
                    };
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.LineChannelAccessToken);
                    using var response = await client.SendAsync(request, cancellationToken);
                    response.EnsureSuccessStatusCode();
                }

                break;

            case NotificationChannel.Line:
                LogLineDisabled(logger);
                break;
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "LINE notification skipped: no channel access token configured")]
    private static partial void LogLineDisabled(ILogger logger);
}
