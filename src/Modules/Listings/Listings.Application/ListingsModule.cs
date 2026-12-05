using RentalPlatform.Listings.Contracts;

namespace RentalPlatform.Listings.Application;

public sealed class ListingsModule(IListingRepository repository) : IListingsModule
{
    public Task<bool> ListingExistsAsync(Guid listingId, CancellationToken cancellationToken) =>
        repository.ExistsAsync(listingId, cancellationToken);
}
