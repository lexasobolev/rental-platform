using RentalPlatform.Identity.Contracts;

namespace RentalPlatform.Api.Infrastructure;

/// <summary>
/// Refuses every request made with a still-valid token of a banned user (bearer tokens cannot be revoked).
/// Sign-in itself is blocked by the Identity lockout set at ban time.
/// </summary>
public sealed class BanGate(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IUserAdministration accounts)
    {
        if (context.User.Identity?.IsAuthenticated == true
            && await accounts.IsBannedAsync(context.User.GetUserId(), context.RequestAborted))
        {
            await Results.Problem(
                    title: "Your account has been blocked by a moderator.",
                    statusCode: StatusCodes.Status403Forbidden)
                .ExecuteAsync(context);
            return;
        }

        await next(context);
    }
}
