using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Tests;

public class ListingTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    [Fact]
    public void CreateDraft_WithValidData_IsDraftWithTrimmedTitle()
    {
        var result = Listing.CreateDraft(Owner, "  Sea view studio ", 15000m, 15000m, 3);

        result.IsSuccess.ShouldBeTrue();
        result.Value!.Status.ShouldBe(ListingStatus.Draft);
        result.Value.Title.ShouldBe("Sea view studio");
    }

    [Theory]
    [InlineData("", 15000, 0, 1, "Title")]
    [InlineData("Studio", 0, 0, 1, "price")]
    [InlineData("Studio", 15000, -1, 1, "Deposit")]
    [InlineData("Studio", 15000, 0, 0, "stay")]
    [InlineData("Studio", 15000, 0, 25, "stay")]
    public void CreateDraft_WithInvalidData_Fails(string title, double price, double deposit, int minStay, string errorFragment)
    {
        var result = Listing.CreateDraft(Owner, title, (decimal)price, (decimal)deposit, minStay);

        result.IsSuccess.ShouldBeFalse();
        result.Error!.Message.ShouldContain(errorFragment);
    }

    [Fact]
    public void CreateDraft_WithoutOwner_Fails()
    {
        Listing.CreateDraft(Guid.Empty, "Studio", 15000m, 0m, 1).IsSuccess.ShouldBeFalse();
    }
}
