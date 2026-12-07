using RentalPlatform.Listings.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Listings.Application;

/// <summary>Owner input for creating or editing a listing (API request body).</summary>
public sealed record ListingInput(
    string? Title,
    string? Description,
    PropertyType PropertyType,
    decimal PriceMonthThb,
    decimal DepositThb,
    int MinStayMonths,
    int Bedrooms,
    int Bathrooms,
    int? AreaM2,
    IReadOnlyList<Amenities>? Amenities,
    int? WifiSpeedMbps,
    Island Island,
    double Latitude,
    double Longitude,
    PetPolicy PetPolicy = PetPolicy.Ask,
    bool Furnished = false,
    DateOnly? AvailableFrom = null,
    bool ElectricityIncluded = false,
    decimal? ElectricityRateThb = null,
    bool WaterIncluded = false,
    bool InternetIncluded = false)
{
    public Result<ListingDetails> ToDetails() => ListingDetails.Create(
        Title,
        Description,
        PropertyType,
        PriceMonthThb,
        DepositThb,
        MinStayMonths,
        Bedrooms,
        Bathrooms,
        AreaM2,
        AmenityList.ToFlags(Amenities),
        WifiSpeedMbps,
        Island,
        Latitude,
        Longitude,
        new ListingTerms(PetPolicy, Furnished, AvailableFrom, ElectricityIncluded, ElectricityRateThb, WaterIncluded, InternetIncluded));
}

/// <summary>Converts between the API's list of amenities and the stored bit flags.</summary>
public static class AmenityList
{
    public static Amenities ToFlags(IEnumerable<Amenities>? amenities) =>
        (amenities ?? []).Aggregate(Domain.Amenities.None, (all, a) => all | a);

    public static IReadOnlyList<Amenities> FromFlags(Amenities flags) =>
        Enum.GetValues<Amenities>().Where(a => a != Domain.Amenities.None && flags.HasFlag(a)).ToList();
}
