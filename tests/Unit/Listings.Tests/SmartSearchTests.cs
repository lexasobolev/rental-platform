using System.Text.Json;
using RentalPlatform.Listings.Application;

namespace RentalPlatform.Listings.Tests;

/// <summary>E13-1: free-text search. Keyword rules (fallback) and reading the language model's answer.</summary>
public class SmartSearchTests
{
    private static readonly DateOnly Today = new(2026, 12, 9);

    [Fact]
    public void Keywords_English()
    {
        var i = KeywordInterpreter.Interpret("2br house with pool near Thong Sala under 30k, with my dog, from January, 3 months", Today);

        i.Type.ShouldBe("House");
        i.BedroomsMin.ShouldBe(2);
        i.PriceMax.ShouldBe(30000);
        i.Area.ShouldBe("Thong Sala");
        i.Amenities.ShouldBe(["Pool"]);
        i.Pets.ShouldBe(true);
        i.MoveIn.ShouldBe(new DateOnly(2027, 1, 1));
        i.StayMonths.ShouldBe(3);
    }

    [Fact]
    public void Keywords_Russian()
    {
        var i = KeywordInterpreter.Interpret("Вилла на Самуи с видом на море и кондиционером до 80 тыс, с кошкой", Today);

        i.Type.ShouldBe("Villa");
        i.Island.ShouldBe("KohSamui");
        i.PriceMax.ShouldBe(80000);
        i.Amenities.ShouldBe(["AirConditioning", "SeaView"], ignoreOrder: true);
        i.Pets.ShouldBe(true);
    }

    [Fact]
    public void Keywords_LeaveOutWhatWasNotSaid()
    {
        var i = KeywordInterpreter.Interpret("something quiet", Today);

        (i with { Amenities = null }).ShouldBe(new SearchIntent());
        i.Amenities.ShouldBeEmpty();
    }

    [Fact]
    public void ModelAnswer_KeepsOnlyKnownValues()
    {
        using var json = JsonDocument.Parse("""
            { "island": "kohphangan", "type": "Castle", "priceMax": 25000.4, "bedroomsMin": -1,
              "amenities": ["Wifi", "Helipad", "PetsAllowed"], "pets": true, "moveIn": "2027-02-01", "area": "srithanu" }
            """);

        var i = SearchIntent.FromJson(json.RootElement);

        i.Island.ShouldBe("KohPhangan");
        i.Type.ShouldBeNull();
        i.PriceMax.ShouldBe(25000);
        i.BedroomsMin.ShouldBeNull();
        i.Amenities.ShouldBe(["Wifi"]);
        i.Pets.ShouldBe(true);
        i.MoveIn.ShouldBe(new DateOnly(2027, 2, 1));
        i.Area.ShouldBe("Srithanu");
    }

    [Fact]
    public void Intent_BecomesSearchParameters_WithAnAreaAroundThePlace()
    {
        var search = InterpretSearchHandler.ToSearch(new SearchIntent(Area: "Srithanu", PriceMax: 20000, Pets: true), "rules");

        search.Parameters.Island.ShouldBe("KohPhangan");
        search.Parameters.PriceMax.ShouldBe(20000);
        search.Parameters.Pets.ShouldBe(true);
        search.Parameters.Bbox.ShouldNotBeNull();
        var box = search.Parameters.Bbox.Split(',').Select(double.Parse).ToArray();
        (box[0] < 99.966 && 99.966 < box[2] && box[1] < 9.758 && 9.758 < box[3]).ShouldBeTrue();
        search.Understood.ShouldContain("near Srithanu");
        search.Understood.ShouldContain("with a pet");
    }

    [Theory]
    [InlineData("house for up to 3 months")]
    [InlineData("max 2 bedrooms please")]
    [InlineData("under 30, 2 bedrooms")]
    [InlineData("under 999999999999999999999999999999999 baht")]
    public void Keywords_DoNotMistakeOtherNumbersForAPrice(string text) =>
        KeywordInterpreter.Interpret(text, Today).PriceMax.ShouldBeNull();

    [Theory]
    [InlineData("pool villa 45k", 45000)]
    [InlineData("до 30 тыс", 30000)]
    [InlineData("under ฿900", 900)]
    [InlineData("below 25000", 25000)]
    public void Keywords_ReadPrices_WithAMarkerOrAtLeastAThousand(string text, int expected) =>
        KeywordInterpreter.Interpret(text, Today).PriceMax.ShouldBe(expected);

    [Fact]
    public void Keywords_Russian_PlacesAndPets_WithoutMistakingWordsForAHouse()
    {
        var i = KeywordInterpreter.Interpret("квартира в Сритану, с домашним питомцем", Today);

        i.Area.ShouldBe("Srithanu");
        i.Type.ShouldBe("Apartment");
        i.Pets.ShouldBe(true);
    }

    [Fact]
    public void ModelAnswer_WithHugeOrOddValues_IsIgnoredNotThrown()
    {
        using var json = JsonDocument.Parse("""
            { "priceMax": 1e40, "bedroomsMin": 99999999999, "stayMonths": 400, "island": "1", "type": "Villa, House",
              "amenities": ["Wifi, Pool", "7"] }
            """);

        var i = SearchIntent.FromJson(json.RootElement);

        i.ShouldBe(new SearchIntent(Amenities: i.Amenities));
        i.Amenities.ShouldBeEmpty();
    }
}
