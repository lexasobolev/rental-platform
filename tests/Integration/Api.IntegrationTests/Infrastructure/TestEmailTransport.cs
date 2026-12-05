using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Api.IntegrationTests.Infrastructure;

/// <summary>Captures outgoing emails so tests can follow confirmation links and check notifications.</summary>
public sealed partial class TestEmailTransport : IEmailTransport
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public IReadOnlyCollection<EmailMessage> Sent => _sent;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public IReadOnlyList<EmailMessage> To(string email) =>
        _sent.Where(m => string.Equals(m.To, email, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>Waits for a matching email; notifications are delivered by a background service.</summary>
    public async Task<EmailMessage> WaitForAsync(string email, Func<EmailMessage, bool> predicate, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(10));
        while (DateTime.UtcNow < deadline)
        {
            var match = To(email).FirstOrDefault(predicate);
            if (match is not null)
            {
                return match;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException($"No matching email to {email}.");
    }

    /// <summary>Relative URL (path + query) of the first link in the latest email to <paramref name="email"/>.</summary>
    public Uri LatestLinkTo(string email)
    {
        var messages = To(email);
        var message = messages.Count > 0 ? messages[^1] : throw new InvalidOperationException($"No email sent to {email}.");
        var href = Href().Match(message.HtmlBody).Groups[1].Value.Replace("&amp;", "&", StringComparison.Ordinal);
        var absolute = new Uri(href, UriKind.Absolute);
        return new Uri(absolute.PathAndQuery, UriKind.Relative);
    }

    [GeneratedRegex("href=\"([^\"]+)\"")]
    private static partial Regex Href();
}
