using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Application;

/// <summary>Write-side persistence of the Listing aggregate.</summary>
public interface IListingRepository
{
    Task<Listing?> GetAsync(Guid id, CancellationToken cancellationToken);

    void Add(Listing listing);

    /// <summary>All of an owner's listings, tracked (for bulk moderator actions).</summary>
    Task<IReadOnlyList<Listing>> ByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>Collects what <see cref="FraudRules"/> needs to know about other owners' listings.</summary>
    Task<FraudContext> GetFraudContextAsync(Listing listing, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>Binary storage for photos (local disk in the MVP, S3-compatible later; see ADR-005).</summary>
public interface IPhotoStorage
{
    Task SaveAsync(string key, Stream content, CancellationToken cancellationToken);

    /// <summary>Returns null when the file does not exist.</summary>
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken);

    Task DeleteAsync(string key, CancellationToken cancellationToken);
}
