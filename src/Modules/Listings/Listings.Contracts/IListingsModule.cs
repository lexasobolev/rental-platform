namespace RentalPlatform.Listings.Contracts;

/// <summary>Minimal facts about a listing that other modules may rely on.</summary>
public sealed record ListingSummary(Guid Id, Guid OwnerId, string Title, bool IsActive);

/// <summary>The only entry point other modules may use to talk to Listings.</summary>
public interface IListingsModule
{
    Task<bool> ListingExistsAsync(Guid listingId, CancellationToken cancellationToken);

    Task<ListingSummary?> GetSummaryAsync(Guid listingId, CancellationToken cancellationToken);

    /// <summary>Moderator decision: removes the listing from search. Returns false when the listing cannot be hidden.</summary>
    Task<bool> HideAsync(Guid listingId, string reason, CancellationToken cancellationToken);

    /// <summary>Moderator decision: publishes a listing that waited for review (or was hidden).</summary>
    Task<bool> ApproveAsync(Guid listingId, CancellationToken cancellationToken);
}
