using System.Security.Claims;
using RentalPlatform.Api.Infrastructure;
using RentalPlatform.Messaging.Application;

namespace RentalPlatform.Api.Endpoints;

internal static class MessagingEndpoints
{
    public static void MapMessagingEndpoints(this IEndpointRouteBuilder app)
    {
        var conversations = app.MapGroup("/api/conversations").WithTags("Messages").RequireAuthorization();

        conversations.MapGet("/", async (ClaimsPrincipal user, InboxHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.HandleAsync(user.GetUserId(), ct)));

        conversations.MapPost("/", async (ClaimsPrincipal user, StartConversationRequest request, StartConversationHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(user.GetUserId(), request, ct))
                    .ToHttp(started => TypedResults.Created($"/api/conversations/{started.ConversationId}", started)))
            .RequireRateLimiting(RateLimiting.WritesPolicy);

        conversations.MapGet("/{id:guid}/messages", async (
                Guid id, DateTimeOffset? before, int? take, ClaimsPrincipal user, MessageHistoryHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), id, before, take, ct)).ToHttp());

        conversations.MapPost("/{id:guid}/messages", async (
                Guid id, SendMessageRequest request, ClaimsPrincipal user, SendMessageHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(user.GetUserId(), id, request, ct)).ToHttp(m => TypedResults.Created($"/api/conversations/{id}/messages", m)))
            .RequireRateLimiting(RateLimiting.WritesPolicy);

        conversations.MapPost("/{id:guid}/read", async (Guid id, ClaimsPrincipal user, MarkReadHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), id, ct)).ToHttp(count => TypedResults.Ok(new { marked = count })));

        var viewings = app.MapGroup("/api/viewings").WithTags("Viewings").RequireAuthorization();

        viewings.MapGet("/", async (ClaimsPrincipal user, MyViewingsHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.HandleAsync(user.GetUserId(), ct)));

        viewings.MapPost("/", async (ClaimsPrincipal user, RequestViewingRequest request, RequestViewingHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(user.GetUserId(), request, ct)).ToHttp(v => TypedResults.Created($"/api/viewings/{v.Id}", v)))
            .RequireRateLimiting(RateLimiting.WritesPolicy);

        viewings.MapPost("/{id:guid}/{decision:regex(^(confirm|decline|cancel)$)}", async (
                Guid id, string decision, DecideViewingRequest? request, ClaimsPrincipal user, DecideViewingHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(
                user.GetUserId(), id, Enum.Parse<ViewingDecision>(decision, ignoreCase: true), request?.Message, ct)).ToHttp());
    }
}
