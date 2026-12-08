using System.Security.Claims;
using RentalPlatform.Api.Infrastructure;
using RentalPlatform.Moderation.Application;
using RentalPlatform.Moderation.Domain;

namespace RentalPlatform.Api.Endpoints;

internal static class ModerationEndpoints
{
    public const string ModeratorPolicy = "moderator";

    public static void MapModerationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/listings/{id:guid}/reports", async (
                Guid id, SubmitReportRequest request, ClaimsPrincipal user, SubmitReportHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(user.GetUserId(), id, request, ct)).ToHttp(reportId => TypedResults.Ok(new { id = reportId })))
            .WithTags("Moderation")
            .RequireAuthorization()
            .RequireRateLimiting(RateLimiting.WritesPolicy);

        var moderation = app.MapGroup("/api/moderation").WithTags("Moderation").RequireAuthorization(ModeratorPolicy);

        moderation.MapGet("/reports", async (ReportStatus? status, ModerationQueueHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.HandleAsync(status ?? ReportStatus.Open, ct)));

        moderation.MapPost("/reports/{id:guid}/{action:regex(^(hide|approve|dismiss)$)}", async (
                Guid id, string action, ResolveReportRequest? request, ClaimsPrincipal user, ResolveReportHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(
                user.GetUserId(), id, Enum.Parse<ModerationAction>(action, ignoreCase: true), request ?? new ResolveReportRequest(null), ct))
                .ToHttp());

        moderation.MapGet("/users", async (string? query, SearchAccountsHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.HandleAsync(query, ct)));

        moderation.MapPost("/users/{id:guid}/ban", async (
                Guid id, ReasonRequest request, ClaimsPrincipal user, BanUserHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), id, request.Reason, ct)).ToHttp());

        moderation.MapPost("/users/{id:guid}/unban", async (Guid id, ClaimsPrincipal user, UnbanUserHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), id, ct)).ToHttp());

        moderation.MapPost("/listings/{id:guid}/delete", async (
                Guid id, ReasonRequest request, ClaimsPrincipal user, DeleteListingHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), id, request.Reason, ct)).ToHttp(_ => TypedResults.NoContent()));

        moderation.MapPost("/listings/{id:guid}/restore", async (Guid id, ClaimsPrincipal user, RestoreListingHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), id, ct)).ToHttp(_ => TypedResults.NoContent()));

        moderation.MapGet("/log", async (AdminLogHandler handler, CancellationToken ct) => TypedResults.Ok(await handler.HandleAsync(ct)));
    }
}
