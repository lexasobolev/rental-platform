namespace RentalPlatform.Listings.Contracts;

/// <summary>Minimal facts about a listing that other modules may rely on. <c>IsActive</c> means visible to everyone.</summary>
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

    /// <summary>Owner banned (true) or unbanned (false): takes all their listings out of search or puts them back. Returns how many changed.</summary>
    Task<int> SetOwnerSuspendedAsync(Guid ownerId, bool suspended, CancellationToken cancellationToken);

    /// <summary>Moderator soft delete; false when the listing does not exist, is already deleted or the reason is empty.</summary>
    Task<bool> DeleteAsync(Guid listingId, string reason, CancellationToken cancellationToken);

    /// <summary>Undoes <see cref="DeleteAsync"/>; false when the listing does not exist or is not deleted.</summary>
    Task<bool> RestoreAsync(Guid listingId, CancellationToken cancellationToken);
}
