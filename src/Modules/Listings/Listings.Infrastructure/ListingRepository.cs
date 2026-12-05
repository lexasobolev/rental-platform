using Microsoft.EntityFrameworkCore;
using RentalPlatform.Listings.Application;
using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Infrastructure;

internal sealed class ListingRepository(ListingsDbContext db) : IListingRepository
{
    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Listings.AnyAsync(x => x.Id == id, cancellationToken);

    public async Task AddAsync(Listing listing, CancellationToken cancellationToken)
    {
        db.Listings.Add(listing);
        await db.SaveChangesAsync(cancellationToken);
    }
}
