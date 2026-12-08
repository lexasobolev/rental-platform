using Microsoft.EntityFrameworkCore;
using RentalPlatform.Listings.Application;
using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Infrastructure.Persistence;

public sealed class ListingRepository(ListingsDbContext db) : IListingRepository
{
    /// <summary>Upper bound of comparable prices loaded for the median (enough for a stable estimate).</summary>
    private const int MaxComparables = 1000;

    /// <summary>~100 m in degrees at the islands' latitude.</summary>
    private const double NearbyDegrees = 0.001;

    public Task<Listing?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.Listings.Include(x => x.Photos).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public void Add(Listing listing) => db.Listings.Add(listing);

    public async Task<IReadOnlyList<Listing>> ByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await db.Listings.Where(l => l.OwnerId == ownerId).ToListAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public async Task<FraudContext> GetFraudContextAsync(Listing listing, CancellationToken cancellationToken)
    {
        var d = listing.Details;

        var prices = await db.Listings.AsNoTracking()
            .Where(l => l.Id != listing.Id
                && l.Status == ListingStatus.Active
                && l.Details.Island == d.Island
                && l.Details.Bedrooms == d.Bedrooms)
            .OrderByDescending(l => l.PublishedAt)
            .Select(l => l.Details.PriceMonthThb)
            .Take(MaxComparables)
            .ToListAsync(cancellationToken);

        var hashes = listing.Photos.Select(p => p.Sha256).ToList();
        var photoReused = hashes.Count > 0 && await db.Photos.AsNoTracking()
            .Where(p => hashes.Contains(p.Sha256) && p.ListingId != listing.Id)
            .Join(db.Listings, p => p.ListingId, l => l.Id, (p, l) => l)
            .AnyAsync(l => l.OwnerId != listing.OwnerId && l.Status != ListingStatus.Archived, cancellationToken);

        var titlePattern = EscapeLike(d.Title);
        var sameNearby = await db.Listings.AsNoTracking().AnyAsync(
            l => l.OwnerId != listing.OwnerId
                && l.Status == ListingStatus.Active
                && EF.Functions.ILike(l.Details.Title, titlePattern)
                && Math.Abs(l.Details.Latitude - d.Latitude) < NearbyDegrees
                && Math.Abs(l.Details.Longitude - d.Longitude) < NearbyDegrees,
            cancellationToken);

        return new FraudContext(prices, photoReused, sameNearby);
    }

    /// <summary>Makes user text safe for ILIKE: %, _ and \ match literally.</summary>
    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
