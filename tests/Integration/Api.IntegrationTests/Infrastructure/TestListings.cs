using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace RentalPlatform.Api.IntegrationTests.Infrastructure;

internal sealed record CreatedResponse(Guid Id);

internal sealed record PhotoResponse(Guid Id, string Url, int SortOrder);

internal sealed record StatusResponse(string Status);

/// <summary>Builds listings through the public API. Titles and photos are unique so fraud rules do not fire by accident.</summary>
internal static class TestListings
{
    public static object Input(
        decimal price = 25_000m,
        string island = "KohPhangan",
        int bedrooms = 1,
        string? title = null,
        double? latitude = null,
        double? longitude = null,
        string[]? amenities = null,
        string propertyType = "Studio",
        int minStay = 3) => new
        {
            title = title ?? $"Studio {Guid.NewGuid():N}"[..30],
            description = "Quiet studio close to the beach.",
            propertyType,
            priceMonthThb = price,
            depositThb = price,
            minStayMonths = minStay,
            bedrooms,
            bathrooms = 1,
            areaM2 = 35,
            amenities = amenities ?? ["Wifi", "AirConditioning"],
            wifiSpeedMbps = (amenities ?? ["Wifi"]).Contains("Wifi") ? 200 : (int?)null,
            island,
            latitude = latitude ?? Coordinates(island).Lat + (Random.Shared.NextDouble() * 0.04),
            longitude = longitude ?? Coordinates(island).Lon + (Random.Shared.NextDouble() * 0.04),
        };

    public static (double Lat, double Lon) Coordinates(string island) => island switch
    {
        "KohSamui" => (9.45, 99.95),
        "KohTao" => (10.06, 99.81),
        _ => (9.70, 99.97),
    };

    public static async Task<Guid> CreateDraftAsync(HttpClient client, object? input = null)
    {
        var response = await client.PostAsJsonAsync("/api/listings", input ?? Input());
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreatedResponse>())!.Id;
    }

    /// <summary>A small but valid PNG signature followed by random bytes, so every photo has a unique hash.</summary>
    public static byte[] PngBytes(int size = 64)
    {
        var bytes = new byte[size];
        Random.Shared.NextBytes(bytes);
        byte[] signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        signature.CopyTo(bytes, 0);
        return bytes;
    }

    public static async Task<HttpResponseMessage> UploadAsync(HttpClient client, Guid listingId, byte[] bytes, string fileName = "photo.png")
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", fileName);
        return await client.PostAsync(new Uri($"/api/listings/{listingId}/photos", UriKind.Relative), form);
    }

    public static async Task<PhotoResponse> UploadPhotoAsync(HttpClient client, Guid listingId, byte[]? bytes = null)
    {
        var response = await UploadAsync(client, listingId, bytes ?? PngBytes());
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PhotoResponse>())!;
    }

    public static Task<HttpResponseMessage> ActionAsync(HttpClient client, Guid listingId, string action) =>
        client.PostAsync(new Uri($"/api/listings/{listingId}/{action}", UriKind.Relative), null);

    /// <summary>Creates a draft, adds a photo and publishes it.</summary>
    public static async Task<Guid> CreateActiveAsync(HttpClient client, object? input = null)
    {
        var id = await CreateDraftAsync(client, input);
        await UploadPhotoAsync(client, id);
        var publish = await ActionAsync(client, id, "publish");
        publish.EnsureSuccessStatusCode();
        (await publish.Content.ReadFromJsonAsync<StatusResponse>())!.Status.ShouldBe("Active");
        return id;
    }
}
