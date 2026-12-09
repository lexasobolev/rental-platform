using System.Security.Claims;
using RentalPlatform.Api.Infrastructure;
using RentalPlatform.Identity.Application;
using RentalPlatform.Identity.Infrastructure.Persistence;

namespace RentalPlatform.Api.Endpoints;

internal static class IdentityEndpoints
{
    public static void MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        // Register, login (bearer tokens), refresh, email confirmation, password reset.
        app.MapGroup("/api/auth")
            .WithTags("Auth")
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .MapIdentityApi<AppUser>();

        var me = app.MapGroup("/api/me").WithTags("Profile").RequireAuthorization();

        me.MapGet("/", async (ClaimsPrincipal user, GetProfileHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), ct)).ToHttp());

        me.MapPut("/", async (ClaimsPrincipal user, UpdateProfileCommand command, UpdateProfileHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), command, ct)).ToHttp());

        me.MapPut("/interface-style", async (
                ClaimsPrincipal user, SetInterfaceStyleCommand command, SetInterfaceStyleHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), command, ct)).ToHttp());
    }
}
