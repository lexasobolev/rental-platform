using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Tests;

public class ListingDetailsTests
{
    private static ListingDetails? Create(
        string title = "Sea view studio",
        decimal price = 20_000m,
        decimal deposit = 20_000m,
        int minStay = 1,
        int bedrooms = 1,
        int? area = 30,
        Amenities amenities = Amenities.Wifi,
        int? wifi = 100,
        Island island = Island.KohPhangan,
        double lat = 9.75,
        double lon = 99.98) =>
        ListingDetails.Create(title, "desc", PropertyType.Studio, price, deposit, minStay, bedrooms, 1, area, amenities, wifi, island, lat, lon).Value;

    [Fact]
    public void Create_WithValidInput_TrimsText()
    {
        var details = ListingDetails.Create(
            "  Sea view studio  ", "  desc  ", PropertyType.Studio, 20_000m, 0m, 1, 1, 1, null, Amenities.None, null, Island.KohSamui, 9.5, 100.0).Value!;

        details.Title.ShouldBe("Sea view studio");
        details.Description.ShouldBe("desc");
    }

    [Theory]
    [InlineData("Shrt")]
    [InlineData("")]
    public void Create_WithBadTitle_Fails(string title) => Create(title: title).ShouldBeNull();

    [Theory]
    [InlineData(999)]
    [InlineData(2_000_001)]
    public void Create_WithPriceOutOfRange_Fails(double price) => Create(price: (decimal)price).ShouldBeNull();

    [Fact]
    public void Create_WithNegativeDeposit_Fails() => Create(deposit: -1).ShouldBeNull();

    [Fact]
    public void Create_WithDepositAboveTwelveMonths_Fails() => Create(price: 10_000m, deposit: 120_001m).ShouldBeNull();

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public void Create_WithMinStayOutOfRange_Fails(int minStay) => Create(minStay: minStay).ShouldBeNull();

    [Fact]
    public void Create_WithTooManyBedrooms_Fails() => Create(bedrooms: 21).ShouldBeNull();

    [Fact]
    public void Create_WithTinyArea_Fails() => Create(area: 4).ShouldBeNull();

    [Fact]
    public void Create_WithWifiSpeedButNoWifi_Fails() => Create(amenities: Amenities.Pool, wifi: 100).ShouldBeNull();

    [Fact]
    public void Create_WithUnknownAmenityBits_Fails() => Create(amenities: (Amenities)4096).ShouldBeNull();

    [Theory]
    [InlineData(Island.KohPhangan, 9.50, 100.00)]
    [InlineData(Island.KohSamui, 9.75, 99.98)]
    [InlineData(Island.KohTao, 13.75, 100.50)]
    public void Create_WithLocationOffTheIsland_Fails(Island island, double lat, double lon) =>
        Create(island: island, lat: lat, lon: lon).ShouldBeNull();

    [Fact]
    public void Create_WithUnknownPropertyType_Fails() =>
        ListingDetails.Create("Sea view studio", null, (PropertyType)99, 20_000m, 0, 1, 1, 1, null, Amenities.None, null, Island.KohPhangan, 9.75, 99.98)
            .IsSuccess.ShouldBeFalse();
}
