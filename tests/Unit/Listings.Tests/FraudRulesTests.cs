using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Tests;

public class FraudRulesTests
{
    private static readonly decimal[] MarketPrices = [20_000m, 22_000m, 25_000m, 30_000m, 35_000m];

    [Fact]
    public void PriceBelowHalfOfMedian_IsFlagged()
    {
        var flags = FraudRules.Evaluate(TestData.Details(price: 12_000m), new FraudContext(MarketPrices, false, false));

        flags.ShouldBe(new[] { FraudRules.PriceTooLow });
    }

    [Fact]
    public void NormalPrice_IsNotFlagged()
    {
        FraudRules.Evaluate(TestData.Details(price: 13_000m), new FraudContext(MarketPrices, false, false)).ShouldBeEmpty();
    }

    [Fact]
    public void PriceRule_NeedsEnoughComparables()
    {
        FraudRules.Evaluate(TestData.Details(price: 1_000m), new FraudContext([20_000m, 30_000m], false, false)).ShouldBeEmpty();
    }

    [Fact]
    public void DuplicatesAreFlagged()
    {
        var flags = FraudRules.Evaluate(TestData.Details(), new FraudContext([], true, true));

        flags.ShouldBe(new[] { FraudRules.DuplicatePhoto, FraudRules.DuplicateListing });
    }

    [Theory]
    [InlineData(new[] { 3.0 }, 3.0)]
    [InlineData(new[] { 5.0, 1.0, 3.0 }, 3.0)]
    [InlineData(new[] { 4.0, 1.0, 3.0, 2.0 }, 2.5)]
    public void Median_IsComputedOnSortedValues(double[] values, double expected) =>
        FraudRules.Median(values.Select(v => (decimal)v).ToList()).ShouldBe((decimal)expected);

    [Fact]
    public void Median_OfEmptyList_Throws() => Should.Throw<ArgumentException>(() => FraudRules.Median([]));

    [Fact]
    public void IslandBounds_KnowsEachIsland()
    {
        IslandBounds.Contains(Island.KohTao, 10.09, 99.83).ShouldBeTrue();
        IslandBounds.Contains((Island)42, 10.09, 99.83).ShouldBeFalse();
    }
}
