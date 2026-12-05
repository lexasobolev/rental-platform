using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Application;

public interface IListingRepository
{
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Listing listing, CancellationToken cancellationToken);
}
