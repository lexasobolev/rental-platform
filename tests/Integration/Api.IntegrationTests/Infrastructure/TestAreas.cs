using System.Globalization;

namespace RentalPlatform.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Hands out non-overlapping map cells on Koh Phangan, north of where <see cref="TestListings"/> and other tests place listings by
/// default (all below 9.78° N), so a test searching its own cell never sees another test's listings. Cells are 0.012° apart, wider than
/// the 0.01° minimum search box the API widens small boxes to.
/// </summary>
public static class TestAreas
{
    private const double Step = 0.012;
    private const int Columns = 12;
    private static int next = -1;

    public static (double Lat, double Lon, string Bbox) Next()
    {
        var index = Interlocked.Increment(ref next);
        if (index >= Columns * 4)
        {
            throw new InvalidOperationException("Out of private test areas; add rows or reuse cells.");
        }

        var lat = 9.785 + ((index / Columns) * Step);
        var lon = 99.955 + ((index % Columns) * Step);
        var bbox = string.Create(CultureInfo.InvariantCulture, $"{lon - 0.0005},{lat - 0.0005},{lon + 0.0005},{lat + 0.0005}");
        return (lat, lon, bbox);
    }
}
