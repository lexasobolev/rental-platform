using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Tests;

public class ListingTermsTests
{
    private static RentalPlatform.SharedKernel.Result<ListingDetails> Create(ListingTerms? terms = null, double lat = 9.75, double lon = 99.98) =>
        ListingDetails.Create("Pool house", null, PropertyType.House, 30_000m, 30_000m, 3, 2, 2, 90, Amenities.Pool, null, Island.KohPhangan, lat, lon, terms);

    [Fact]
    public void Terms_AreStored()
    {
        var from = new DateOnly(2027, 2, 1);
        var details = Create(new ListingTerms(PetPolicy.Allowed, true, from, false, 7m, true, true)).Value!;

        details.PetPolicy.ShouldBe(PetPolicy.Allowed);
        details.Furnished.ShouldBeTrue();
        details.AvailableFrom.ShouldBe(from);
        details.ElectricityRateThb.ShouldBe(7m);
        details.WaterIncluded.ShouldBeTrue();
        details.InternetIncluded.ShouldBeTrue();
    }

    [Fact]
    public void Defaults_AskAboutPets()
    {
        var details = Create().Value!;

        details.PetPolicy.ShouldBe(PetPolicy.Ask);
        details.AvailableFrom.ShouldBeNull();
    }

    [Fact]
    public void MissingLocation_HasAClearMessage() =>
        Create(lat: 0, lon: 0).Error!.Message.ShouldBe("Please set the location on the map.");

    [Theory]
    [InlineData(true, 7.0)]
    [InlineData(false, 0.0)]
    [InlineData(false, 51.0)]
    public void ElectricityRate_MustBeSensible(bool included, double rate) =>
        Create(new ListingTerms(ElectricityIncluded: included, ElectricityRateThb: (decimal)rate)).IsSuccess.ShouldBeFalse();

    [Fact]
    public void UnknownPetPolicy_IsRejected() =>
        Create(new ListingTerms((PetPolicy)9)).IsSuccess.ShouldBeFalse();

    [Fact]
    public void PriceReduction_IsRememberedUntilThePriceGoesBackUp()
    {
        var listing = TestData.DraftWithPhoto();
        listing.Update(TestData.Details(30_000m), TestData.Now);
        listing.PreviousPriceMonthThb.ShouldBeNull(); // drafts never show "price reduced"
        listing.Publish([], TestData.Now);

        listing.Update(TestData.Details(28_000m), TestData.Now);
        listing.PreviousPriceMonthThb.ShouldBe(30_000m);

        listing.Update(TestData.Details(27_000m), TestData.Now);
        listing.PreviousPriceMonthThb.ShouldBe(30_000m);

        listing.Update(TestData.Details(31_000m), TestData.Now);
        listing.PreviousPriceMonthThb.ShouldBeNull();
    }
}
