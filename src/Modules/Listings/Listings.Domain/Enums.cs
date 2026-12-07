namespace RentalPlatform.Listings.Domain;

public enum PropertyType
{
    Room,
    Studio,
    Apartment,
    House,
    Villa,
    Bungalow,
}

public enum Island
{
    KohPhangan,
    KohSamui,
    KohTao,
}

/// <summary>
/// Lifecycle: Draft → Active (or PendingReview when fraud rules fire) → Paused ⇄ Active → Archived.
/// Hidden is set by a moderator and only a moderator can lift it.
/// </summary>
public enum ListingStatus
{
    Draft,
    PendingReview,
    Active,
    Paused,
    Archived,
    Hidden,
}

/// <summary>Amenities are stored as bit flags so a search can require several at once with one comparison.</summary>
[Flags]
public enum Amenities
{
    None = 0,
    Wifi = 1,
    AirConditioning = 2,
    Pool = 4,
    PetsAllowed = 8,
    Kitchen = 16,
    WashingMachine = 32,
    Parking = 64,
    SeaView = 128,
    Workspace = 256,
}

/// <summary>Stated explicitly so tenants with pets do not have to guess from a missing amenity.</summary>
public enum PetPolicy
{
    Ask,
    Allowed,
    NotAllowed,
}
