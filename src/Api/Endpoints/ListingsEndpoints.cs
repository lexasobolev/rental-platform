using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using RentalPlatform.Api.Infrastructure;
using RentalPlatform.Identity.Contracts;
using RentalPlatform.Listings.Application;

namespace RentalPlatform.Api.Endpoints;

internal sealed record ReorderPhotosRequest(IReadOnlyList<Guid> PhotoIds);

internal static class ListingsEndpoints
{
    public static void MapListingsEndpoints(this IEndpointRouteBuilder app)
    {
        var listings = app.MapGroup("/api/listings").WithTags("Listings");

        // Public search: filters + paging; map pins for the visible area (client-side clustering).
        listings.MapGet("/", async ([AsParameters] SearchParameters query, SearchListingsHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(query, ct)).ToHttp());

        // Smart search: free text → filters for GET /api/listings (Claude when configured, keyword rules otherwise).
        listings.MapGet("/interpret", async (string? q, InterpretSearchHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(q, ct)).ToHttp())
            .RequireRateLimiting(RateLimiting.SmartSearchPolicy);

        listings.MapGet("/map", async ([AsParameters] SearchParameters query, MapPinsHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(query, ct)).ToHttp());

        listings.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal user, GetListingHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(id, user.ToViewer(), ct)).ToHttp());

        listings.MapGet("/{id:guid}/photos/{photoId:guid}", async (
            Guid id, Guid photoId, string? t, HttpContext http, GetPhotoHandler handler, CancellationToken ct) =>
        {
            var photo = await handler.HandleAsync(id, photoId, t, ct);
            if (!photo.IsSuccess)
            {
                return ResultHttp.Problem(photo.Error!);
            }

            // Photo files never change (a new upload gets a new id), so public ones can be cached for long. Photos of
            // listings visitors cannot see stay out of shared caches, so hiding a listing takes them offline.
            http.Response.Headers.CacheControl = photo.Value!.IsPublic ? "public, max-age=604800, immutable" : "private, no-store";
            http.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.Stream(photo.Value!.Content, photo.Value.ContentType);
        });

        var owner = listings.MapGroup("/").RequireAuthorization();

        var favorites = app.MapGroup("/api/favorites").WithTags("Favorites").RequireAuthorization();

        favorites.MapGet("/", async (ClaimsPrincipal user, MyFavoritesHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.HandleAsync(user.GetUserId(), ct)));

        favorites.MapPut("/{id:guid}", async (Guid id, ClaimsPrincipal user, AddFavoriteHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), id, ct)).ToHttp(_ => TypedResults.NoContent()));

        favorites.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, RemoveFavoriteHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), id, ct)).ToHttp(_ => TypedResults.NoContent()));

        owner.MapGet("/mine", async (ClaimsPrincipal user, MyListingsHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.HandleAsync(user.GetUserId(), ct)));

        owner.MapPost("/", async (ClaimsPrincipal user, ListingInput input, CreateListingHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(user.GetUserId(), input, ct))
                    .ToHttp(id => TypedResults.Created($"/api/listings/{id}", new { id })))
            .RequireRateLimiting(RateLimiting.WritesPolicy);

        owner.MapPut("/{id:guid}", async (Guid id, ClaimsPrincipal user, ListingInput input, UpdateListingHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), id, input, ct)).ToHttp(_ => TypedResults.NoContent()));

        owner.MapPost("/{id:guid}/{action:regex(^(publish|pause|resume|archive)$)}", async (
                Guid id, string action, ClaimsPrincipal user, ChangeListingStatusHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), id, Enum.Parse<ListingAction>(action, ignoreCase: true), ct))
                .ToHttp(status => TypedResults.Ok(new { status })));

        // Multipart upload with bearer-token auth only (see default policy in Program), so antiforgery is not needed.
        owner.MapPost("/{id:guid}/photos", async (
                Guid id, IFormFile file, ClaimsPrincipal user, UploadPhotoHandler handler, CancellationToken ct) =>
            {
                await using var stream = file.OpenReadStream();
                return (await handler.HandleAsync(user.GetUserId(), id, stream, file.Length, ct))
                    .ToHttp(photo => TypedResults.Created(photo.Url, photo));
            })
            .DisableAntiforgery()
            .RequireRateLimiting(RateLimiting.WritesPolicy);

        owner.MapDelete("/{id:guid}/photos/{photoId:guid}", async (
                Guid id, Guid photoId, ClaimsPrincipal user, DeletePhotoHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), id, photoId, ct)).ToHttp(_ => TypedResults.NoContent()));

        owner.MapPut("/{id:guid}/photos/order", async (
                Guid id, [FromBody] ReorderPhotosRequest request, ClaimsPrincipal user, ReorderPhotosHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.GetUserId(), id, request.PhotoIds, ct)).ToHttp());
    }

    /// <summary>Visibility context for listing reads: anonymous, a signed-in user, or a moderator.</summary>
    public static Viewer ToViewer(this ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true
            ? new Viewer(user.GetUserId(), user.IsInRole(Roles.Moderator))
            : Viewer.Anonymous;
}
