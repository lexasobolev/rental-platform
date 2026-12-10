using RentalPlatform.Listings.Application;
using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Tests;

public class SearchCriteriaTests
{
    [Fact]
    public void Parse_Defaults()
    {
        var c = SearchCriteria.Parse(new SearchParameters()).Value!;

        c.Sort.ShouldBe(SearchSort.Newest);
        c.Page.ShouldBe(1);
        c.PageSize.ShouldBe(SearchCriteria.DefaultPageSize);
        c.RequiredAmenities.ShouldBe(Amenities.None);
        c.Area.ShouldBeNull();
    }

    [Fact]
    public void Parse_ReadsEveryFilter()
    {
        var c = SearchCriteria.Parse(new SearchParameters(
            Island: "kohsamui",
            Type: "Villa",
            PriceMin: 10_000m,
            PriceMax: 50_000m,
            StayMonths: 3,
            BedroomsMin: 2,
            Amenities: "wifi, Pool",
            Bbox: "99.9,9.4,100.1,9.6",
            Sort: "price_desc",
            Page: 2,
            PageSize: 10)).Value!;

        c.Island.ShouldBe(Island.KohSamui);
        c.PropertyType.ShouldBe(PropertyType.Villa);
        c.RequiredAmenities.ShouldBe(Amenities.Wifi | Amenities.Pool);
        c.Area.ShouldBe(new BoundingBox(99.9, 9.4, 100.1, 9.6));
        c.Sort.ShouldBe(SearchSort.PriceDesc);
        c.Page.ShouldBe(2);
    }

    [Theory]
    [InlineData("Phuket", null, null, null, null)]
    [InlineData(null, "Castle", null, null, null)]
    [InlineData(null, null, "Wifi,Sauna", null, null)]
    [InlineData(null, null, null, "a,b,c,d", null)]
    [InlineData(null, null, null, "0,0,0,0", null)]
    [InlineData(null, null, null, "-200,0,1,1", null)]
    [InlineData(null, null, null, null, "cheapest")]
    public void Parse_RejectsUnknownValues(string? island, string? type, string? amenities, string? bbox, string? sort)
    {
        SearchCriteria.Parse(new SearchParameters(Island: island, Type: type, Amenities: amenities, Bbox: bbox, Sort: sort))
            .IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Parse_RejectsBadPagingAndRanges()
    {
        SearchCriteria.Parse(new SearchParameters(Page: 0)).IsSuccess.ShouldBeFalse();
        SearchCriteria.Parse(new SearchParameters(PageSize: 51)).IsSuccess.ShouldBeFalse();
        SearchCriteria.Parse(new SearchParameters(PriceMin: 5, PriceMax: 1)).IsSuccess.ShouldBeFalse();
        SearchCriteria.Parse(new SearchParameters(PriceMin: -1)).IsSuccess.ShouldBeFalse();
        SearchCriteria.Parse(new SearchParameters(StayMonths: 0)).IsSuccess.ShouldBeFalse();
        SearchCriteria.Parse(new SearchParameters(BedroomsMin: -1)).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Parse_ReadsPetsAndMoveIn()
    {
        var c = SearchCriteria.Parse(new SearchParameters(Pets: true, MoveIn: new DateOnly(2027, 2, 1))).Value!;

        c.PetsWelcome.ShouldBeTrue();
        c.MoveIn.ShouldBe(new DateOnly(2027, 2, 1));
    }

    [Fact]
    public void AmenityList_RoundTrips()
    {
        var flags = AmenityList.ToFlags([Amenities.Pool, Amenities.Wifi]);

        AmenityList.FromFlags(flags).ShouldBe(new[] { Amenities.Wifi, Amenities.Pool });
        AmenityList.ToFlags(null).ShouldBe(Amenities.None);
    }

    [Fact]
    public void TinyBoxes_AreWidened_SoTheyCannotPinpointOneListing()
    {
        var c = SearchCriteria.Parse(new SearchParameters(Bbox: "99.9800,9.7000,99.9801,9.7001")).Value!;

        (c.Area!.MaxLongitude - c.Area.MinLongitude).ShouldBe(SearchCriteria.MinBoxDegrees, 1e-9);
        (c.Area.MaxLatitude - c.Area.MinLatitude).ShouldBe(SearchCriteria.MinBoxDegrees, 1e-9);
        ((c.Area.MinLongitude + c.Area.MaxLongitude) / 2).ShouldBe(99.98005, 1e-9);
    }
}
