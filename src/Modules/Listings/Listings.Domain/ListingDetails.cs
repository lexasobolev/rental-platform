using RentalPlatform.SharedKernel;

namespace RentalPlatform.Listings.Domain;

/// <summary>Everything an owner fills in about a listing. Instances are always valid (see <see cref="Create"/>).</summary>
public sealed record ListingDetails
{
    public const int TitleMinLength = 5;
    public const int TitleMaxLength = 120;
    public const int DescriptionMaxLength = 4000;
    public const decimal MinPriceThb = 1_000m;
    public const decimal MaxPriceThb = 2_000_000m;
    public const int MaxDepositMonths = 12;
    public const int MaxMinStayMonths = 24;

    private ListingDetails()
    {
    }

    public string Title { get; private init; } = string.Empty;

    public string Description { get; private init; } = string.Empty;

    public PropertyType PropertyType { get; private init; }

    public decimal PriceMonthThb { get; private init; }

    public decimal DepositThb { get; private init; }

    public int MinStayMonths { get; private init; }

    public int Bedrooms { get; private init; }

    public int Bathrooms { get; private init; }

    public int? AreaM2 { get; private init; }

    public Amenities Amenities { get; private init; }

    /// <summary>Measured internet speed; only meaningful together with <see cref="Amenities.Wifi"/>.</summary>
    public int? WifiSpeedMbps { get; private init; }

    public Island Island { get; private init; }

    public double Latitude { get; private init; }

    public double Longitude { get; private init; }

    public PetPolicy PetPolicy { get; private init; } = PetPolicy.Ask;

    public bool Furnished { get; private init; }

    /// <summary>First day a tenant can move in; null means "available now".</summary>
    public DateOnly? AvailableFrom { get; private init; }

    public bool ElectricityIncluded { get; private init; }

    /// <summary>Price per kWh when electricity is paid separately (null: not stated).</summary>
    public decimal? ElectricityRateThb { get; private init; }

    public bool WaterIncluded { get; private init; }

    public bool InternetIncluded { get; private init; }

    /// <summary>Validates owner input. Coordinates must lie on the selected island.</summary>
    public static Result<ListingDetails> Create(
        string? title,
        string? description,
        PropertyType propertyType,
        decimal priceMonthThb,
        decimal depositThb,
        int minStayMonths,
        int bedrooms,
        int bathrooms,
        int? areaM2,
        Amenities amenities,
        int? wifiSpeedMbps,
        Island island,
        double latitude,
        double longitude,
        ListingTerms? terms = null)
    {
        terms ??= ListingTerms.Default;
        var cleanTitle = title?.Trim() ?? string.Empty;
        var cleanDescription = description?.Trim() ?? string.Empty;

        var error = cleanTitle.Length is < TitleMinLength or > TitleMaxLength
                ? $"Title must be {TitleMinLength}–{TitleMaxLength} characters."
            : cleanDescription.Length > DescriptionMaxLength
                ? $"Description must be at most {DescriptionMaxLength} characters."
            : !Enum.IsDefined(propertyType)
                ? "Unknown property type."
            : priceMonthThb is < MinPriceThb or > MaxPriceThb
                ? $"Monthly price must be between {MinPriceThb:N0} and {MaxPriceThb:N0} THB."
            : depositThb < 0 || depositThb > priceMonthThb * MaxDepositMonths
                ? $"Deposit must be between 0 and {MaxDepositMonths} months of rent."
            : minStayMonths is < 1 or > MaxMinStayMonths
                ? $"Minimum stay must be 1–{MaxMinStayMonths} months."
            : bedrooms is < 0 or > 20 || bathrooms is < 0 or > 20
                ? "Bedrooms and bathrooms must be 0–20."
            : areaM2 is < 5 or > 5000
                ? "Area must be 5–5000 m²."
            : (amenities & ~AllAmenities) != 0
                ? "Unknown amenity."
            : wifiSpeedMbps is not null && (!amenities.HasFlag(Amenities.Wifi) || wifiSpeedMbps is < 1 or > 10_000)
                ? "Wi-Fi speed needs the Wi-Fi amenity and must be 1–10000 Mbps."
            : latitude == 0 && longitude == 0
                ? "Please set the location on the map."
            : !IslandBounds.Contains(island, latitude, longitude)
                ? "The location must be on the selected island."
            : !Enum.IsDefined(terms.PetPolicy)
                ? "Unknown pet policy."
            : terms.ElectricityRateThb is not null && (terms.ElectricityIncluded || terms.ElectricityRateThb is <= 0 or > 50)
                ? "Electricity rate must be 0–50 THB per unit and only when electricity is not included."
            : null;

        if (error is not null)
        {
            return AppError.Validation(error);
        }

        return Result.Success(new ListingDetails
        {
            Title = cleanTitle,
            Description = cleanDescription,
            PropertyType = propertyType,
            PriceMonthThb = priceMonthThb,
            DepositThb = depositThb,
            MinStayMonths = minStayMonths,
            Bedrooms = bedrooms,
            Bathrooms = bathrooms,
            AreaM2 = areaM2,
            Amenities = amenities,
            WifiSpeedMbps = wifiSpeedMbps,
            Island = island,
            Latitude = latitude,
            Longitude = longitude,
            PetPolicy = terms.PetPolicy,
            Furnished = terms.Furnished,
            AvailableFrom = terms.AvailableFrom,
            ElectricityIncluded = terms.ElectricityIncluded,
            ElectricityRateThb = terms.ElectricityRateThb,
            WaterIncluded = terms.WaterIncluded,
            InternetIncluded = terms.InternetIncluded,
        });
    }

    private static Amenities AllAmenities => Enum.GetValues<Amenities>().Aggregate(Amenities.None, (all, a) => all | a);
}
