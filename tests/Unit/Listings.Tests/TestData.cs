using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    public static ListingDetails Details(decimal price = 25_000m, Island island = Island.KohPhangan) =>
        ListingDetails.Create(
            "Sea view studio in Srithanu",
            "Quiet studio, 5 minutes to the beach.",
            PropertyType.Studio,
            price,
            price,
            3,
            1,
            1,
            35,
            Amenities.Wifi | Amenities.AirConditioning,
            200,
            island,
            island == Island.KohPhangan ? 9.75 : 9.50,
            island == Island.KohPhangan ? 99.98 : 100.00).Value!;

    public static Listing DraftWithPhoto(Guid? owner = null)
    {
        var listing = Listing.CreateDraft(owner ?? Guid.NewGuid(), Details(), Now);
        listing.AddPhoto("key", "image/jpeg", 100, "hash", Now);
        return listing;
    }
}
