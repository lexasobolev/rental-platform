namespace RentalPlatform.Listings.Contracts;

/// <summary>Raised when fraud rules stop a listing at publication; it waits for a moderator.</summary>
public sealed record ListingFlagged(Guid ListingId, Guid OwnerId, string Title, IReadOnlyList<string> Reasons);

/// <summary>Implemented by other modules that react to listing events (in-process, after the change is saved).</summary>
public interface IListingEventsSubscriber
{
    Task OnListingFlaggedAsync(ListingFlagged flagged, CancellationToken cancellationToken);
}
