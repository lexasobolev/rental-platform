using RentalPlatform.Listings.Contracts;
using RentalPlatform.Messaging.Contracts;
using RentalPlatform.Messaging.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Messaging.Application;

public sealed record RequestViewingRequest(Guid ListingId, DateTimeOffset ProposedAt, string? Note);

public sealed record ViewingDto(
    Guid Id, Guid ListingId, Guid TenantId, Guid OwnerId, DateTimeOffset ProposedAt, string? Note, ViewingStatus Status);

public enum ViewingDecision
{
    Confirm,
    Decline,
    Cancel,
}

public interface IViewingQueries
{
    /// <summary>Viewings where the user is the tenant or the owner, upcoming first.</summary>
    Task<IReadOnlyList<ViewingDto>> MineAsync(Guid userId, CancellationToken cancellationToken);
}

public sealed class RequestViewingHandler(
    IViewingRepository viewings, IListingsModule listings, INotifications notifications, TimeProvider clock)
{
    public async Task<Result<ViewingDto>> HandleAsync(Guid tenantId, RequestViewingRequest request, CancellationToken ct)
    {
        var listing = await listings.GetSummaryAsync(request.ListingId, ct);
        if (listing is null || !listing.IsActive)
        {
            return AppError.NotFound("Listing not found.");
        }

        var viewing = Viewing.Request(listing.Id, tenantId, listing.OwnerId, request.ProposedAt, request.Note, clock.GetUtcNow());
        if (!viewing.IsSuccess)
        {
            return viewing.Error!;
        }

        viewings.Add(viewing.Value!);
        await viewings.SaveChangesAsync(ct);
        await notifications.NotifyAsync(
            listing.OwnerId,
            $"Viewing request for \"{listing.Title}\"",
            $"A tenant would like to see the property on {viewing.Value!.ProposedAt:yyyy-MM-dd HH:mm} UTC.",
            "/viewings",
            ct);
        return Result.Success(ToDto(viewing.Value!));
    }

    internal static ViewingDto ToDto(Viewing v) => new(v.Id, v.ListingId, v.TenantId, v.OwnerId, v.ProposedAt, v.Note, v.Status);
}

public sealed class DecideViewingHandler(
    IViewingRepository viewings, IListingsModule listings, INotifications notifications, TimeProvider clock)
{
    /// <summary>Owner confirms or declines; tenant cancels. Both sides get notified of the outcome.</summary>
    public async Task<Result<ViewingDto>> HandleAsync(Guid userId, Guid viewingId, ViewingDecision decision, CancellationToken ct)
    {
        var viewing = await viewings.GetAsync(viewingId, ct);
        if (viewing is null || !viewing.IsParticipant(userId))
        {
            return AppError.NotFound("Viewing not found.");
        }

        var now = clock.GetUtcNow();
        var result = decision switch
        {
            ViewingDecision.Confirm => viewing.Confirm(userId, now),
            ViewingDecision.Decline => viewing.Decline(userId, now),
            ViewingDecision.Cancel => viewing.Cancel(userId, now),
            _ => AppError.Validation("Unknown decision."),
        };
        if (!result.IsSuccess)
        {
            return result.Error!;
        }

        await viewings.SaveChangesAsync(ct);

        var listing = await listings.GetSummaryAsync(viewing.ListingId, ct);
        var recipient = userId == viewing.OwnerId ? viewing.TenantId : viewing.OwnerId;
        await notifications.NotifyAsync(
            recipient,
            $"Viewing {viewing.Status.ToString().ToLowerInvariant()}: \"{listing?.Title ?? "listing"}\"",
            $"The viewing on {viewing.ProposedAt:yyyy-MM-dd HH:mm} UTC is now {viewing.Status.ToString().ToLowerInvariant()}.",
            "/viewings",
            ct);
        return Result.Success(RequestViewingHandler.ToDto(viewing));
    }
}

public sealed class MyViewingsHandler(IViewingQueries queries)
{
    public Task<IReadOnlyList<ViewingDto>> HandleAsync(Guid userId, CancellationToken ct) => queries.MineAsync(userId, ct);
}
