namespace RentalPlatform.SharedKernel;

/// <summary>Outgoing email. The body is HTML; callers are responsible for encoding user-provided text.</summary>
public sealed record EmailMessage(string To, string Subject, string HtmlBody);

/// <summary>Delivers email. Implemented by the host (SMTP in production, logging in development, capture in tests).</summary>
public interface IEmailTransport
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
