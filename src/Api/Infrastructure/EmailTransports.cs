using System.Net;
using System.Net.Mail;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Api.Infrastructure;

/// <summary>Settings bound from "Email:Smtp". When Host is empty, emails are only logged.</summary>
public sealed class SmtpOptions
{
    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    public string? User { get; set; }

    public string? Password { get; set; }

    public string From { get; set; } = "no-reply@localhost";
}

/// <summary>Sends email through an SMTP relay (e.g. SES, Mailgun, Postmark SMTP).</summary>
public sealed class SmtpEmailTransport(SmtpOptions options) : IEmailTransport
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var client = new SmtpClient(options.Host, options.Port)
        {
            EnableSsl = true,
            Credentials = options.User is null ? null : new NetworkCredential(options.User, options.Password),
        };
        using var mail = new MailMessage(options.From, message.To, message.Subject, message.HtmlBody) { IsBodyHtml = true };
        await client.SendMailAsync(mail, cancellationToken);
    }
}

/// <summary>
/// Development transport: writes emails to the log instead of sending them.
/// The body (with confirmation links) is logged only in the Development environment.
/// </summary>
public sealed partial class LoggingEmailTransport(ILogger<LoggingEmailTransport> logger, IHostEnvironment environment) : IEmailTransport
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (environment.IsDevelopment())
        {
            LogEmailWithBody(logger, message.Subject, message.HtmlBody);
        }
        else
        {
            LogEmail(logger, message.Subject);
        }

        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Email (not sent, no SMTP configured): {Subject}")]
    private static partial void LogEmail(ILogger logger, string subject);

    [LoggerMessage(Level = LogLevel.Information, Message = "Email (not sent, no SMTP configured): {Subject}\n{Body}")]
    private static partial void LogEmailWithBody(ILogger logger, string subject, string body);
}
