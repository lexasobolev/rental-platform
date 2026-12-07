using RentalPlatform.Identity.Contracts;
using RentalPlatform.Listings.Contracts;
using RentalPlatform.Messaging.Contracts;
using RentalPlatform.Messaging.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Messaging.Application;

public sealed record RequestViewingRequest(Guid ListingId, DateTimeOffset ProposedAt, string? Note);

/// <summary>
/// A viewing as one participant sees it: <see cref="OtherUserName"/> is the tenant for the owner and the owner for the tenant;
/// <see cref="ConversationId"/> is their thread about the listing, if there is one.
/// </summary>
public sealed record ViewingDto(
    Guid Id,
    Guid ListingId,
    Guid TenantId,
    Guid OwnerId,
    DateTimeOffset ProposedAt,
    string? Note,
    ViewingStatus Status,
    string ListingTitle = "",
    string OtherUserName = "",
    Guid? ConversationId = null);

/// <summary>Optional text posted to the tenant–owner conversation together with a decision, e.g. why a viewing was declined.</summary>
public sealed record DecideViewingRequest(string? Message);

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
        return Result.Success(ToDto(viewing.Value!, listing.Title));
    }

    internal static ViewingDto ToDto(Viewing v, string listingTitle) =>
        new(v.Id, v.ListingId, v.TenantId, v.OwnerId, v.ProposedAt, v.Note, v.Status, listingTitle);
}

public sealed class DecideViewingHandler(
    IViewingRepository viewings,
    IConversationRepository conversations,
    IListingsModule listings,
    MessagePoster poster,
    INotifications notifications,
    TimeProvider clock)
{
    /// <summary>
    /// Owner confirms, declines or calls off; tenant cancels. An optional message goes to their conversation
    /// (started if needed); otherwise the other side gets a plain notification.
    /// </summary>
    public async Task<Result<ViewingDto>> HandleAsync(
        Guid userId, Guid viewingId, ViewingDecision decision, string? message, CancellationToken ct)
    {
        var viewing = await viewings.GetAsync(viewingId, ct);
        if (viewing is null || !viewing.IsParticipant(userId))
        {
            return AppError.NotFound("Viewing not found.");
        }

        var hasMessage = !string.IsNullOrWhiteSpace(message);
        var text = hasMessage ? MessageText.Normalize(message) : null;
        if (text is { IsSuccess: false })
        {
            return text.Error!;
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
        var title = listing?.Title ?? "Removed listing";
        var recipient = userId == viewing.OwnerId ? viewing.TenantId : viewing.OwnerId;
        var status = viewing.Status.ToString().ToLowerInvariant();
        await notifications.NotifyAsync(
            recipient,
            $"Viewing {status}: \"{title}\"",
            hasMessage
                ? $"The viewing on {viewing.ProposedAt:yyyy-MM-dd HH:mm} UTC is now {status}: {message!.Trim()}"
                : $"The viewing on {viewing.ProposedAt:yyyy-MM-dd HH:mm} UTC is now {status}.",
            "/viewings",
            ct);

        var conversation = await conversations.FindAsync(viewing.ListingId, viewing.TenantId, ct);
        if (hasMessage)
        {
            if (conversation is null)
            {
                conversation = Conversation.Start(viewing.ListingId, viewing.TenantId, viewing.OwnerId, now).Value!;
                conversations.Add(conversation);
            }

            var posted = await poster.PostAsync(conversation, userId, message!, title, ct);
            if (!posted.IsSuccess)
            {
                return posted.Error!;
            }
        }

        return Result.Success(RequestViewingHandler.ToDto(viewing, title) with { ConversationId = conversation?.Id });
    }
}

public sealed class MyViewingsHandler(
    IViewingQueries queries, IListingsModule listings, IUserDirectory users, IConversationRepository conversations)
{
    /// <summary>Own viewings with the listing title, the other side's name and the related conversation.</summary>
    public async Task<IReadOnlyList<ViewingDto>> HandleAsync(Guid userId, CancellationToken ct)
    {
        var viewings = await queries.MineAsync(userId, ct);
        var others = viewings.Select(v => v.TenantId == userId ? v.OwnerId : v.TenantId).Distinct().ToList();
        var names = await users.GetDisplayNamesAsync(others, ct);
        var titles = new Dictionary<Guid, string>();
        var result = new List<ViewingDto>(viewings.Count);
        foreach (var v in viewings)
        {
            if (!titles.TryGetValue(v.ListingId, out var title))
            {
                title = (await listings.GetSummaryAsync(v.ListingId, ct))?.Title ?? "Removed listing";
                titles[v.ListingId] = title;
            }

            var other = v.TenantId == userId ? v.OwnerId : v.TenantId;
            var conversation = await conversations.FindAsync(v.ListingId, v.TenantId, ct);
            result.Add(v with
            {
                ListingTitle = title,
                OtherUserName = names.GetValueOrDefault(other, "User"),
                ConversationId = conversation?.Id,
            });
        }

        return result;
    }
}
