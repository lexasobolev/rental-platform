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
    }
}
