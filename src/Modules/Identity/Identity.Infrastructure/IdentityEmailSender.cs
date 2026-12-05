using System.Net;
using Microsoft.AspNetCore.Identity;
using RentalPlatform.Identity.Infrastructure.Persistence;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Identity.Infrastructure;

/// <summary>Sends Identity emails (confirmation, password reset). Links and codes come from Identity and are already URL-safe.</summary>
public sealed class IdentityEmailSender(IEmailTransport transport) : IEmailSender<AppUser>
{
    public Task SendConfirmationLinkAsync(AppUser user, string email, string confirmationLink) =>
        transport.SendAsync(
            new EmailMessage(email, "Confirm your email", $"<p>Welcome! Please <a href=\"{confirmationLink}\">confirm your email</a>.</p>"),
            CancellationToken.None);

    public Task SendPasswordResetLinkAsync(AppUser user, string email, string resetLink) =>
        transport.SendAsync(
            new EmailMessage(email, "Reset your password", $"<p><a href=\"{resetLink}\">Reset your password</a>.</p>"),
            CancellationToken.None);

    public Task SendPasswordResetCodeAsync(AppUser user, string email, string resetCode) =>
        transport.SendAsync(
            new EmailMessage(email, "Your password reset code", $"<p>Your code: <b>{WebUtility.HtmlEncode(resetCode)}</b></p>"),
            CancellationToken.None);
}
