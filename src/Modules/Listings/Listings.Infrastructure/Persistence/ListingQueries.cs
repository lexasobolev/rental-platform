using Microsoft.EntityFrameworkCore;
using RentalPlatform.Listings.Application;
using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Infrastructure.Persistence;

public sealed class ListingQueries(ListingsDbContext db) : IListingQueries
{
    public async Task<IReadOnlyList<ListingCard>> MineAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        // Order before projecting: members of a constructor projection cannot be translated to SQL.
        var rows = await Cards(db.Listings.AsNoTracking().Where(l => l.OwnerId == ownerId).OrderByDescending(l => l.UpdatedAt))
            .ToListAsync(cancellationToken);
        return rows.Select(r => r.ToCard()).ToList();
    }

    /// <summary>Projection shared by every list query; the cover photo is the first by sort order.</summary>
    internal static IQueryable<CardRow> Cards(IQueryable<Listing> listings) =>
        listings.Select(l => new CardRow(
            l.Id,
            l.Details.Title,
            l.Details.PropertyType,
            l.Details.Island,
            l.Details.PriceMonthThb,
            l.Details.MinStayMonths,
            l.Details.Bedrooms,
            l.Details.Amenities,
            l.Details.Latitude,
            l.Details.Longitude,
            l.Photos.OrderBy(p => p.SortOrder).Select(p => (Guid?)p.Id).FirstOrDefault(),
            l.Status,
            l.UpdatedAt,
            l.PublishedAt));

    internal sealed record CardRow(
        Guid Id,
        string Title,
        PropertyType PropertyType,
        Island Island,
        decimal PriceMonthThb,
        int MinStayMonths,
        int Bedrooms,
        Amenities Amenities,
        double Latitude,
        double Longitude,
        Guid? CoverPhotoId,
        ListingStatus Status,
        DateTimeOffset UpdatedAt,
        DateTimeOffset? PublishedAt)
    {
        public ListingCard ToCard() => new(
            Id,
            Title,
            PropertyType,
            Island,
            PriceMonthThb,
            MinStayMonths,
            Bedrooms,
            AmenityList.FromFlags(Amenities),
            Latitude,
            Longitude,
            CoverPhotoId is { } photoId ? PhotoUrls.For(Id, photoId) : null,
            Status);
    }
}
