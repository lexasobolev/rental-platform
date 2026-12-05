using Microsoft.EntityFrameworkCore;
using RentalPlatform.Listings.Application;
using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Infrastructure.Persistence;

public sealed class FavoriteRepository(ListingsDbContext db) : IFavoriteRepository
{
    public Task<bool> ExistsAsync(Guid userId, Guid listingId, CancellationToken cancellationToken) =>
        db.Favorites.AnyAsync(f => f.UserId == userId && f.ListingId == listingId, cancellationToken);

    public void Add(Favorite favorite) => db.Favorites.Add(favorite);

    public async Task<bool> RemoveAsync(Guid userId, Guid listingId, CancellationToken cancellationToken) =>
        await db.Favorites.Where(f => f.UserId == userId && f.ListingId == listingId).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
