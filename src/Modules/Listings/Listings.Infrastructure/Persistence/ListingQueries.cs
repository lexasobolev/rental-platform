using Microsoft.EntityFrameworkCore;
using RentalPlatform.Listings.Application;
using RentalPlatform.Listings.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Listings.Infrastructure.Persistence;

public sealed class ListingQueries(ListingsDbContext db) : IListingQueries
{
    public async Task<IReadOnlyList<ListingCard>> MineAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        // Order before projecting: members of a constructor projection cannot be translated to SQL.
        var rows = await Cards(db.Listings.AsNoTracking().Where(l => l.OwnerId == ownerId && l.DeletedAt == null).OrderByDescending(l => l.UpdatedAt))
            .ToListAsync(cancellationToken);
        return rows.Select(r => r.ToCard()).ToList();
    }

    public async Task<Page<ListingCard>> SearchAsync(SearchCriteria criteria, CancellationToken cancellationToken)
    {
        var filtered = Filter(db.Listings.AsNoTracking(), criteria);
        var total = await filtered.CountAsync(cancellationToken);

        var ordered = criteria.Sort switch
        {
            SearchSort.PriceAsc => filtered.OrderBy(l => l.Details.PriceMonthThb).ThenBy(l => l.Id),
            SearchSort.PriceDesc => filtered.OrderByDescending(l => l.Details.PriceMonthThb).ThenBy(l => l.Id),
            _ => filtered.OrderByDescending(l => l.PublishedAt).ThenBy(l => l.Id),
        };

        var rows = await Cards(ordered.Skip((criteria.Page - 1) * criteria.PageSize).Take(criteria.PageSize))
            .ToListAsync(cancellationToken);
        return new Page<ListingCard>(rows.Select(r => r.ToCard()).ToList(), criteria.Page, criteria.PageSize, total);
    }

    /// <summary>Pins use approximate coordinates (see <see cref="ApproximateLocation"/>), like the public listing page.</summary>
    public async Task<IReadOnlyList<MapPin>> MapPinsAsync(SearchCriteria criteria, int limit, CancellationToken cancellationToken)
    {
        var pins = await Filter(db.Listings.AsNoTracking(), criteria)
            .OrderByDescending(l => l.PublishedAt)
            .Take(limit)
            .Select(l => new MapPin(l.Id, l.Details.Latitude, l.Details.Longitude, l.Details.PriceMonthThb))
            .ToListAsync(cancellationToken);
        return pins.Select(p => p with
        {
            Latitude = ApproximateLocation.Round(p.Latitude),
            Longitude = ApproximateLocation.Round(p.Longitude),
        }).ToList();
    }

    public Task<int> ActiveCountAsync(Guid ownerId, CancellationToken cancellationToken) =>
        db.Listings.Where(Listing.Public).CountAsync(l => l.OwnerId == ownerId, cancellationToken);

    public async Task<IReadOnlyList<ListingCard>> FavoritesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var saved = db.Favorites.Where(f => f.UserId == userId);
        var listings = db.Listings.AsNoTracking()
            .Where(Listing.Public)
            .Join(saved, l => l.Id, f => f.ListingId, (l, f) => new { Listing = l, f.CreatedAt })
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => x.Listing);
        var rows = await Cards(listings).ToListAsync(cancellationToken);
        return rows.Select(r => r.ToCard()).ToList();
    }

    /// <summary>Search filters. Uses the (Status, Island, PriceMonthThb) and (Latitude, Longitude) indexes.</summary>
    internal static IQueryable<Listing> Filter(IQueryable<Listing> listings, SearchCriteria c)
    {
        var query = listings.Where(Listing.Public);
        if (c.Island is { } island)
        {
            query = query.Where(l => l.Details.Island == island);
        }

        if (c.PropertyType is { } type)
        {
            query = query.Where(l => l.Details.PropertyType == type);
        }

        if (c.PriceMin is { } min)
        {
            query = query.Where(l => l.Details.PriceMonthThb >= min);
        }

        if (c.PriceMax is { } max)
        {
            query = query.Where(l => l.Details.PriceMonthThb <= max);
        }

        if (c.StayMonths is { } stay)
        {
            query = query.Where(l => l.Details.MinStayMonths <= stay);
        }

        if (c.BedroomsMin is { } bedrooms)
        {
            query = query.Where(l => l.Details.Bedrooms >= bedrooms);
        }

        if (c.RequiredAmenities != Amenities.None)
        {
            var required = c.RequiredAmenities;
            query = query.Where(l => (l.Details.Amenities & required) == required);
        }

        if (c.WifiMinMbps is { } wifi)
        {
            query = query.Where(l => l.Details.WifiSpeedMbps >= wifi);
        }

        if (c.PetsWelcome)
        {
            query = query.Where(l => l.Details.PetPolicy != PetPolicy.NotAllowed);
        }

        if (c.MoveIn is { } moveIn)
        {
            query = query.Where(l => l.Details.AvailableFrom == null || l.Details.AvailableFrom <= moveIn);
        }

        if (c.Area is { } box)
        {
            query = query.Where(l =>
                l.Details.Latitude >= box.MinLatitude && l.Details.Latitude <= box.MaxLatitude
                && l.Details.Longitude >= box.MinLongitude && l.Details.Longitude <= box.MaxLongitude);
        }

        return query;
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
            l.PublishedAt,
            l.Details.PetPolicy,
            l.Details.AvailableFrom,
            l.PreviousPriceMonthThb,
            l.Details.WifiSpeedMbps));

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
        DateTimeOffset? PublishedAt,
        PetPolicy PetPolicy,
        DateOnly? AvailableFrom,
        decimal? PreviousPriceMonthThb,
        int? WifiSpeedMbps)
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
            ApproximateLocation.Round(Latitude),
            ApproximateLocation.Round(Longitude),
            CoverPhotoId is { } photoId ? PhotoUrls.For(Id, photoId) : null,
            Status,
            PetPolicy,
            AvailableFrom,
            PreviousPriceMonthThb,
            WifiSpeedMbps);
    }
}
