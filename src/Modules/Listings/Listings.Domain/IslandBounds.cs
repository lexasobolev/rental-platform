namespace RentalPlatform.Listings.Domain;

/// <summary>Approximate bounding boxes of the supported islands (WGS84), used to catch misplaced map pins.</summary>
public static class IslandBounds
{
    private static readonly Dictionary<Island, (double MinLat, double MaxLat, double MinLon, double MaxLon)> Boxes = new()
    {
        [Island.KohPhangan] = (9.65, 9.83, 99.94, 100.11),
        [Island.KohSamui] = (9.40, 9.61, 99.90, 100.11),
        [Island.KohTao] = (10.05, 10.14, 99.80, 99.87),
    };

    public static bool Contains(Island island, double latitude, double longitude) =>
        Boxes.TryGetValue(island, out var box)
        && latitude >= box.MinLat && latitude <= box.MaxLat
        && longitude >= box.MinLon && longitude <= box.MaxLon;
}
