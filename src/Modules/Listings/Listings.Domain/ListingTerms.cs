namespace RentalPlatform.Listings.Domain;

/// <summary>Rental terms tenants ask about first: pets, furniture, move-in date and what the rent includes.</summary>
public sealed record ListingTerms(
    PetPolicy PetPolicy = PetPolicy.Ask,
    bool Furnished = false,
    DateOnly? AvailableFrom = null,
    bool ElectricityIncluded = false,
    decimal? ElectricityRateThb = null,
    bool WaterIncluded = false,
    bool InternetIncluded = false)
{
    public static readonly ListingTerms Default = new();
}
