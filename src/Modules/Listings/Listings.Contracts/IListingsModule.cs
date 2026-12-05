namespace RentalPlatform.Listings.Contracts;

/// <summary>The only entry point other modules may use to talk to Listings.</summary>
public interface IListingsModule
{
    Task<bool> ListingExistsAsync(Guid listingId, CancellationToken cancellationToken);
}
