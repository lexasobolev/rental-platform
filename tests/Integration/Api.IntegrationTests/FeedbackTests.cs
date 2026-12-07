using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using RentalPlatform.Api.IntegrationTests.Infrastructure;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>Improvements requested by the landlord and tenant test personas (E9).</summary>
[Collection(ApiTestGroup.Name)]
public class FeedbackTests(ApiFactory factory)
{
    private sealed record Owner(Guid Id, string Name, DateTimeOffset MemberSince, int ActiveListings);

    private sealed record Listing(
        Guid Id,
        double Latitude,
        double Longitude,
        bool LocationIsApproximate,
        string PetPolicy,
        bool Furnished,
        DateOnly? AvailableFrom,
        bool ElectricityIncluded,
        decimal? ElectricityRateThb,
        bool WaterIncluded,
        bool InternetIncluded,
        decimal PriceMonthThb,
        decimal? PreviousPriceMonthThb,
        Owner Owner);

    private sealed record Card(Guid Id, string PetPolicy, DateOnly? AvailableFrom, decimal? PreviousPriceMonthThb);

    private sealed record PageResponse(Card[] Items, int TotalCount);

    private sealed record Viewing(Guid Id, string ListingTitle);

    private static object Input(double lat, double lon, string pets = "Ask", string? availableFrom = null, decimal price = 30_000m) => new
    {
        title = $"Garden house {Guid.NewGuid():N}"[..25],
        description = "Quiet house",
        propertyType = "House",
        priceMonthThb = price,
        depositThb = price,
        minStayMonths = 3,
        bedrooms = 2,
        bathrooms = 1,
        areaM2 = 80,
        amenities = new[] { "Wifi" },
        wifiSpeedMbps = 100,
        island = "KohPhangan",
        latitude = lat,
        longitude = lon,
        petPolicy = pets,
        furnished = true,
        availableFrom,
        electricityIncluded = false,
        electricityRateThb = 7,
        waterIncluded = true,
        internetIncluded = true,
    };

    private static (double Lat, double Lon, string Bbox) Area()
    {
        var lat = 9.67 + (Random.Shared.NextDouble() * 0.12);
        var lon = 99.96 + (Random.Shared.NextDouble() * 0.12);
        return (lat, lon, string.Create(CultureInfo.InvariantCulture, $"{lon - 0.002},{lat - 0.002},{lon + 0.002},{lat + 0.002}"));
    }

    [Fact]
    public async Task ListingPage_ShowsTerms_OwnerCard_AndOnlyApproximateLocationToThepublic()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        using var anonymous = factory.CreateClient();
        var id = await TestListings.CreateActiveAsync(owner.Client, Input(9.761234, 100.012345, pets: "Allowed", availableFrom: "2027-02-01"));

        var asPublic = (await anonymous.GetFromJsonAsync<Listing>($"/api/listings/{id}"))!;
        asPublic.LocationIsApproximate.ShouldBeTrue();
        asPublic.Latitude.ShouldBe(9.761);
        asPublic.Longitude.ShouldBe(100.012);
        asPublic.PetPolicy.ShouldBe("Allowed");
        asPublic.Furnished.ShouldBeTrue();
        asPublic.AvailableFrom.ShouldBe(new DateOnly(2027, 2, 1));
        asPublic.ElectricityRateThb.ShouldBe(7m);
        asPublic.WaterIncluded.ShouldBeTrue();
        asPublic.InternetIncluded.ShouldBeTrue();
        asPublic.Owner.Id.ShouldBe(owner.Id);
        asPublic.Owner.ActiveListings.ShouldBe(1);
        asPublic.Owner.MemberSince.ShouldBeGreaterThan(DateTimeOffset.UtcNow.AddHours(-1));

        var asOwner = (await owner.Client.GetFromJsonAsync<Listing>($"/api/listings/{id}"))!;
        asOwner.LocationIsApproximate.ShouldBeFalse();
        asOwner.Latitude.ShouldBe(9.761234, 1e-9);
    }

    [Fact]
    public async Task Search_FiltersByPetsAndMoveInDate()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        using var anonymous = factory.CreateClient();
        var area = Area();
        var petsOk = await TestListings.CreateActiveAsync(owner.Client, Input(area.Lat, area.Lon, pets: "Allowed"));
        var ask = await TestListings.CreateActiveAsync(owner.Client, Input(area.Lat, area.Lon, pets: "Ask", availableFrom: "2027-06-01"));
        await TestListings.CreateActiveAsync(owner.Client, Input(area.Lat, area.Lon, pets: "NotAllowed"));

        var withPets = await anonymous.GetFromJsonAsync<PageResponse>($"/api/listings?bbox={area.Bbox}&pets=true");
        withPets!.Items.Select(c => c.Id).ShouldBe(new[] { petsOk, ask }, ignoreOrder: true);

        var february = await anonymous.GetFromJsonAsync<PageResponse>($"/api/listings?bbox={area.Bbox}&pets=true&moveIn=2027-02-01");
        february!.Items.Single().Id.ShouldBe(petsOk);
    }

    [Fact]
    public async Task PriceReduction_IsShownInSearch()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        using var anonymous = factory.CreateClient();
        var area = Area();
        var id = await TestListings.CreateActiveAsync(owner.Client, Input(area.Lat, area.Lon, price: 35_000m));

        (await owner.Client.PutAsJsonAsync($"/api/listings/{id}", Input(area.Lat, area.Lon, price: 33_000m))).EnsureSuccessStatusCode();

        var card = (await anonymous.GetFromJsonAsync<PageResponse>($"/api/listings?bbox={area.Bbox}"))!.Items.Single();
        card.PreviousPriceMonthThb.ShouldBe(35_000m);
    }

    [Fact]
    public async Task ListingWithoutLocation_GetsAClearMessage()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");

        var response = await owner.Client.PostAsJsonAsync("/api/listings", Input(0, 0));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("set the location on the map");
    }

    [Fact]
    public async Task Viewings_IncludeTheListingTitle()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var id = await TestListings.CreateActiveAsync(owner.Client, TestListings.Input(title: "Sunset bungalow Haad Yao"));

        (await tenant.Client.PostAsJsonAsync("/api/viewings", new { listingId = id, proposedAt = DateTimeOffset.UtcNow.AddDays(2) }))
            .EnsureSuccessStatusCode();

        (await tenant.Client.GetFromJsonAsync<Viewing[]>("/api/viewings"))!.Single().ListingTitle.ShouldBe("Sunset bungalow Haad Yao");
        (await owner.Client.GetFromJsonAsync<Viewing[]>("/api/viewings"))!.Single().ListingTitle.ShouldBe("Sunset bungalow Haad Yao");
    }
}
