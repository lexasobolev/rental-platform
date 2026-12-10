using System.Globalization;
using RentalPlatform.Listings.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Listings.Application;

public enum SearchSort
{
    Newest,
    PriceAsc,
    PriceDesc,
}

/// <summary>Visible map area in WGS84 degrees.</summary>
public sealed record BoundingBox(double MinLongitude, double MinLatitude, double MaxLongitude, double MaxLatitude);

/// <summary>Raw query-string values as sent by clients; parsed and validated by <see cref="SearchCriteria.Parse"/>.</summary>
public sealed record SearchParameters(
    string? Island = null,
    string? Type = null,
    decimal? PriceMin = null,
    decimal? PriceMax = null,
    int? StayMonths = null,
    int? BedroomsMin = null,
    string? Amenities = null,
    string? Bbox = null,
    string? Sort = null,
    int? Page = null,
    int? PageSize = null,
    bool? Pets = null,
    DateOnly? MoveIn = null,
    int? WifiMin = null);

/// <summary>Validated search filters. Only active listings are ever searched.</summary>
public sealed record SearchCriteria(
    Island? Island,
    PropertyType? PropertyType,
    decimal? PriceMin,
    decimal? PriceMax,
    int? StayMonths,
    int? BedroomsMin,
    Amenities RequiredAmenities,
    BoundingBox? Area,
    SearchSort Sort,
    int Page,
    int PageSize,
    bool PetsWelcome = false,
    DateOnly? MoveIn = null,
    int? WifiMinMbps = null)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    public static Result<SearchCriteria> Parse(SearchParameters p)
    {
        Island? island = null;
        if (p.Island is not null)
        {
            if (!Enum.TryParse<Island>(p.Island, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
            {
                return AppError.Validation("Unknown island.");
            }

            island = parsed;
        }

        PropertyType? type = null;
        if (p.Type is not null)
        {
            if (!Enum.TryParse<PropertyType>(p.Type, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
            {
                return AppError.Validation("Unknown property type.");
            }

            type = parsed;
        }

        var amenities = Domain.Amenities.None;
        foreach (var name in (p.Amenities ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Enum.TryParse<Amenities>(name, ignoreCase: true, out var amenity) || !Enum.IsDefined(amenity))
            {
                return AppError.Validation($"Unknown amenity '{name}'.");
            }

            amenities |= amenity;
        }

        BoundingBox? area = null;
        if (p.Bbox is not null)
        {
            var parsedArea = ParseBox(p.Bbox);
            if (parsedArea is null)
            {
                return AppError.Validation("bbox must be 'minLon,minLat,maxLon,maxLat' with min < max.");
            }

            area = parsedArea;
        }

        var sort = SearchSort.Newest;
        if (p.Sort is not null && (!Enum.TryParse(p.Sort.Replace("_", string.Empty, StringComparison.Ordinal), ignoreCase: true, out sort) || !Enum.IsDefined(sort)))
        {
            return AppError.Validation("sort must be newest, price_asc or price_desc.");
        }

        var page = p.Page ?? 1;
        var pageSize = p.PageSize ?? DefaultPageSize;
        if (page < 1 || pageSize is < 1 or > MaxPageSize)
        {
            return AppError.Validation($"page must be ≥ 1 and pageSize 1–{MaxPageSize}.");
        }

        if (p.PriceMin < 0 || p.PriceMax < 0 || p.PriceMin > p.PriceMax)
        {
            return AppError.Validation("Price range is invalid.");
        }

        if (p.StayMonths is < 1 || p.BedroomsMin is < 0 || p.WifiMin is < 0)
        {
            return AppError.Validation("stayMonths must be ≥ 1, bedroomsMin and wifiMin ≥ 0.");
        }

        return Result.Success(new SearchCriteria(
            island, type, p.PriceMin, p.PriceMax, p.StayMonths, p.BedroomsMin, amenities, area, sort, page, pageSize, p.Pets == true, p.MoveIn, p.WifiMin is > 0 ? p.WifiMin : null));
    }

    private static BoundingBox? ParseBox(string value)
    {
        var parts = value.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != 4)
        {
            return null;
        }

        var numbers = new double[4];
        for (var i = 0; i < 4; i++)
        {
            if (!double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i]))
            {
                return null;
            }
        }

        var box = new BoundingBox(numbers[0], numbers[1], numbers[2], numbers[3]);
        var valid = box.MinLongitude < box.MaxLongitude && box.MinLatitude < box.MaxLatitude
            && box.MinLatitude >= -90 && box.MaxLatitude <= 90 && box.MinLongitude >= -180 && box.MaxLongitude <= 180;
        return valid ? AtLeastMinimumSize(box) : null;
    }

    /// <summary>
    /// Smallest area a search may cover (about 1 km). Without it, shrinking the box around one listing step by step
    /// would reveal its exact position, which the site only shows approximately (ApproximateLocation).
    /// </summary>
    public const double MinBoxDegrees = 0.01;

    private static BoundingBox AtLeastMinimumSize(BoundingBox b)
    {
        static (double Min, double Max) Widen(double min, double max) =>
            max - min >= MinBoxDegrees ? (min, max) : (((min + max) / 2) - (MinBoxDegrees / 2), ((min + max) / 2) + (MinBoxDegrees / 2));

        var (minLon, maxLon) = Widen(b.MinLongitude, b.MaxLongitude);
        var (minLat, maxLat) = Widen(b.MinLatitude, b.MaxLatitude);
        return new BoundingBox(minLon, minLat, maxLon, maxLat);
    }
}

/// <summary>A map marker; the client clusters markers when there are many.</summary>
public sealed record MapPin(Guid Id, double Latitude, double Longitude, decimal PriceMonthThb);

public sealed class SearchListingsHandler(IListingQueries queries)
{
    public async Task<Result<Page<ListingCard>>> HandleAsync(SearchParameters parameters, CancellationToken cancellationToken)
    {
        var criteria = SearchCriteria.Parse(parameters);
        return criteria.IsSuccess
            ? Result.Success(await queries.SearchAsync(criteria.Value!, cancellationToken))
            : criteria.Error!;
    }
}

public sealed class MapPinsHandler(IListingQueries queries)
{
    /// <summary>Most markers returned for one viewport; zoomed-out clients should rely on clustering.</summary>
    public const int MaxPins = 1000;

    public async Task<Result<IReadOnlyList<MapPin>>> HandleAsync(SearchParameters parameters, CancellationToken cancellationToken)
    {
        if (parameters.Bbox is null)
        {
            return AppError.Validation("bbox is required for map pins.");
        }

        var criteria = SearchCriteria.Parse(parameters with { Page = null, PageSize = null });
        return criteria.IsSuccess
            ? Result.Success(await queries.MapPinsAsync(criteria.Value!, MaxPins, cancellationToken))
            : criteria.Error!;
    }
}
