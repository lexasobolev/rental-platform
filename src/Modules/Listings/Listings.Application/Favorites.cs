using RentalPlatform.Listings.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Listings.Application;

/// <summary>Persistence of saved listings.</summary>
public interface IFavoriteRepository
{
    Task<bool> ExistsAsync(Guid userId, Guid listingId, CancellationToken cancellationToken);

    void Add(Favorite favorite);

    Task<bool> RemoveAsync(Guid userId, Guid listingId, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed class AddFavoriteHandler(IFavoriteRepository favorites, IListingRepository listings, TimeProvider clock)
{
    /// <summary>Saves an active listing; saving it twice is not an error.</summary>
    public async Task<Result<Unit>> HandleAsync(Guid userId, Guid listingId, CancellationToken cancellationToken)
    {
        var listing = await listings.GetAsync(listingId, cancellationToken);
        if (listing is null || listing.Status != ListingStatus.Active)
        {
            return AppError.NotFound("Listing not found.");
        }

        if (!await favorites.ExistsAsync(userId, listingId, cancellationToken))
        {
            favorites.Add(new Favorite(userId, listingId, clock.GetUtcNow()));
            await favorites.SaveChangesAsync(cancellationToken);
        }

        return Result.Ok();
    }
}

public sealed class RemoveFavoriteHandler(IFavoriteRepository favorites)
{
    public async Task<Result<Unit>> HandleAsync(Guid userId, Guid listingId, CancellationToken cancellationToken)
    {
        await favorites.RemoveAsync(userId, listingId, cancellationToken);
        return Result.Ok();
    }
}

public sealed class MyFavoritesHandler(IListingQueries queries)
{
    /// <summary>Saved listings that are still active, most recently saved first.</summary>
    public Task<IReadOnlyList<ListingCard>> HandleAsync(Guid userId, CancellationToken cancellationToken) =>
        queries.FavoritesAsync(userId, cancellationToken);
}
