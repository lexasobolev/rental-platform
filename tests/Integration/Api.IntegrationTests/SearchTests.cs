using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using RentalPlatform.Api.IntegrationTests.Infrastructure;
using RentalPlatform.Listings.Infrastructure.Persistence;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>E4-1, E4-2: search with filters, map pins, favorites.</summary>
[Collection(ApiTestGroup.Name)]
public class SearchTests(ApiFactory factory)
{
    private sealed record Card(Guid Id, string Title, decimal PriceMonthThb, int Bedrooms, string[] Amenities, string? CoverPhotoUrl);

    private sealed record PageResponse(Card[] Items, int PageNumber, int PageSize, int TotalCount);

    private sealed record Pin(Guid Id, double Latitude, double Longitude, decimal PriceMonthThb);

    /// <summary>A tiny random area on Koh Phangan so each test only sees its own listings.</summary>
    private static (double Lat, double Lon, string Bbox) PrivateArea()
    {
        var lat = 9.66 + (Random.Shared.NextDouble() * 0.15);
        var lon = 99.95 + (Random.Shared.NextDouble() * 0.15);
        var bbox = string.Create(CultureInfo.InvariantCulture, $"{lon - 0.0005},{lat - 0.0005},{lon + 0.0005},{lat + 0.0005}");
        return (lat, lon, bbox);
    }

    private static object At((double Lat, double Lon, string Bbox) area, decimal price, int bedrooms = 1, string[]? amenities = null, string type = "Studio") =>
        TestListings.Input(price: price, bedrooms: bedrooms, latitude: area.Lat, longitude: area.Lon, amenities: amenities, propertyType: type);

    [Fact]
    public async Task Search_FiltersSortsAndPagesActiveListings()
    {
        var owner = await TestUsers.CreateAsync(factory);
        using var anonymous = factory.CreateClient();
        var area = PrivateArea();
        var cheap = await TestListings.CreateActiveAsync(owner.Client, At(area, 15_000m, amenities: ["Wifi"]));
        var pool = await TestListings.CreateActiveAsync(owner.Client, At(area, 40_000m, bedrooms: 2, amenities: ["Wifi", "Pool"], type: "Villa"));
        var middle = await TestListings.CreateActiveAsync(owner.Client, At(area, 25_000m, amenities: ["Wifi", "PetsAllowed"]));
        await TestListings.CreateDraftAsync(owner.Client, At(area, 20_000m));

        async Task<PageResponse> Search(string query) =>
            (await anonymous.GetFromJsonAsync<PageResponse>($"/api/listings?bbox={area.Bbox}&{query}"))!;

        var all = await Search("sort=price_asc");
        all.TotalCount.ShouldBe(3);
        all.Items.Select(c => c.Id).ShouldBe(new[] { cheap, middle, pool });
        all.Items.ShouldAllBe(c => c.CoverPhotoUrl != null);

        (await Search("priceMin=20000&priceMax=30000")).Items.Single().Id.ShouldBe(middle);
        (await Search("amenities=pool")).Items.Single().Id.ShouldBe(pool);
        (await Search("amenities=Wifi,PetsAllowed")).Items.Single().Id.ShouldBe(middle);
        (await Search("bedroomsMin=2")).Items.Single().Id.ShouldBe(pool);
        (await Search("type=villa")).Items.Single().Id.ShouldBe(pool);
        (await Search("island=KohSamui")).TotalCount.ShouldBe(0);

        var secondPage = await Search("sort=price_desc&page=2&pageSize=2");
        secondPage.TotalCount.ShouldBe(3);
        secondPage.Items.Select(c => c.Id).ShouldBe(new[] { cheap });
    }

    [Fact]
    public async Task Search_HonoursMinimumStay()
    {
        var owner = await TestUsers.CreateAsync(factory);
        using var anonymous = factory.CreateClient();
        var area = PrivateArea();
        var monthly = await TestListings.CreateActiveAsync(owner.Client, TestListings.Input(latitude: area.Lat, longitude: area.Lon, minStay: 1));
        await TestListings.CreateActiveAsync(owner.Client, TestListings.Input(latitude: area.Lat, longitude: area.Lon, minStay: 6));

        var result = await anonymous.GetFromJsonAsync<PageResponse>($"/api/listings?bbox={area.Bbox}&stayMonths=2");

        result!.Items.Single().Id.ShouldBe(monthly);
    }

    private sealed record WifiCard(Guid Id, int? WifiSpeedMbps);

    private sealed record WifiPage(WifiCard[] Items);

    [Fact]
    public async Task Search_FiltersByMinimumWifiSpeed_AndCardsShowTheSpeed()
    {
        var owner = await TestUsers.CreateAsync(factory);
        using var anonymous = factory.CreateClient();
        var area = PrivateArea();
        var fast = await TestListings.CreateActiveAsync(owner.Client, TestListings.Input(latitude: area.Lat, longitude: area.Lon));
        await TestListings.CreateActiveAsync(
            owner.Client, TestListings.Input(latitude: area.Lat, longitude: area.Lon, amenities: ["AirConditioning"]));

        var all = await anonymous.GetFromJsonAsync<WifiPage>($"/api/listings?bbox={area.Bbox}");
        var fastOnly = await anonymous.GetFromJsonAsync<WifiPage>($"/api/listings?bbox={area.Bbox}&wifiMin=100");

        all!.Items.Length.ShouldBe(2);
        fastOnly!.Items.Single().Id.ShouldBe(fast);
        fastOnly.Items.Single().WifiSpeedMbps.ShouldBe(200);
        (await anonymous.GetAsync(new Uri("/api/listings?wifiMin=-1", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Edits_AreVisibleInSearchImmediately()
    {
        var owner = await TestUsers.CreateAsync(factory);
        using var anonymous = factory.CreateClient();
        var area = PrivateArea();
        var id = await TestListings.CreateActiveAsync(owner.Client, At(area, 20_000m));

        (await owner.Client.PutAsJsonAsync($"/api/listings/{id}", At(area, 21_000m))).EnsureSuccessStatusCode();

        var result = await anonymous.GetFromJsonAsync<PageResponse>($"/api/listings?bbox={area.Bbox}");
        result!.Items.Single().PriceMonthThb.ShouldBe(21_000m);
    }

    [Theory]
    [InlineData("island=Phuket")]
    [InlineData("amenities=Sauna")]
    [InlineData("bbox=1,2,3")]
    [InlineData("bbox=100,10,99,9")]
    [InlineData("pageSize=500")]
    [InlineData("priceMin=30000&priceMax=10000")]
    [InlineData("sort=random")]
    public async Task Search_WithInvalidParameters_IsRejected(string query)
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync(new Uri($"/api/listings?{query}", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task MapPins_ReturnActiveListingsInTheVisibleArea()
    {
        var owner = await TestUsers.CreateAsync(factory);
        using var anonymous = factory.CreateClient();
        var area = PrivateArea();
        var id = await TestListings.CreateActiveAsync(owner.Client, At(area, 30_000m));

        var pins = await anonymous.GetFromJsonAsync<Pin[]>($"/api/listings/map?bbox={area.Bbox}");

        var pin = pins!.Single();
        pin.Id.ShouldBe(id);
        pin.Latitude.ShouldBe(area.Lat, 0.001); // public pins are approximate (~100 m)
        pin.PriceMonthThb.ShouldBe(30_000m);
        (await anonymous.GetAsync(new Uri("/api/listings/map", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Favorites_CanBeSavedListedAndRemoved()
    {
        var owner = await TestUsers.CreateAsync(factory);
        var tenant = await TestUsers.CreateAsync(factory);
        var active = await TestListings.CreateActiveAsync(owner.Client);
        var draft = await TestListings.CreateDraftAsync(owner.Client);

        (await tenant.Client.PutAsync(new Uri($"/api/favorites/{active}", UriKind.Relative), null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await tenant.Client.PutAsync(new Uri($"/api/favorites/{active}", UriKind.Relative), null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await tenant.Client.PutAsync(new Uri($"/api/favorites/{draft}", UriKind.Relative), null)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        (await tenant.Client.GetFromJsonAsync<Card[]>("/api/favorites"))!.Single().Id.ShouldBe(active);

        // A paused listing disappears from favorites until it is active again.
        (await TestListings.ActionAsync(owner.Client, active, "pause")).EnsureSuccessStatusCode();
        (await tenant.Client.GetFromJsonAsync<Card[]>("/api/favorites"))!.ShouldBeEmpty();
        (await TestListings.ActionAsync(owner.Client, active, "resume")).EnsureSuccessStatusCode();

        (await tenant.Client.DeleteAsync(new Uri($"/api/favorites/{active}", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await tenant.Client.GetFromJsonAsync<Card[]>("/api/favorites"))!.ShouldBeEmpty();
    }

    [Fact]
    public async Task Search_On10000Listings_AnswersWithin500Milliseconds()
    {
        await SeedAsync(10_000);
        using var anonymous = factory.CreateClient();
        const string query = "/api/listings?island=KohSamui&priceMin=15000&priceMax=40000&bedroomsMin=7&sort=price_asc";
        (await anonymous.GetAsync(new Uri(query, UriKind.Relative))).EnsureSuccessStatusCode(); // warm-up (JIT, connection pool)

        var timer = Stopwatch.StartNew();
        var result = await anonymous.GetFromJsonAsync<PageResponse>(query);
        timer.Stop();

        result!.TotalCount.ShouldBeGreaterThan(1000);
        timer.ElapsedMilliseconds.ShouldBeLessThan(500);
    }

    /// <summary>Bulk-inserts active listings straight into the database (7 bedrooms, so other tests never match them).</summary>
    private async Task SeedAsync(int count)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ListingsDbContext>();
        if (await db.Listings.CountAsync(l => l.Details.Bedrooms == 7) >= count)
        {
            return;
        }

        await db.Database.ExecuteSqlAsync($$"""
            INSERT INTO listings.listings ("Id", "OwnerId", "Status", "FraudFlags", "Title", "Description", "PropertyType",
                "PriceMonthThb", "DepositThb", "MinStayMonths", "Bedrooms", "Bathrooms", "Amenities", "Island",
                "Latitude", "Longitude", "CreatedAt", "UpdatedAt", "PublishedAt")
            SELECT gen_random_uuid(), gen_random_uuid(), 'Active', '{}', 'Seed listing ' || g, '', 'Apartment',
                10000 + (g % 50) * 1000, 0, 1, 7, 1, 1, 'KohSamui',
                9.40 + (g % 100) * 0.002, 99.90 + (g / 100) * 0.002, now(), now(), now()
            FROM generate_series(1, {{count}}) AS g
            """);
    }
}
