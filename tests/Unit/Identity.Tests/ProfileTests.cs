using RentalPlatform.Identity.Domain;

namespace RentalPlatform.Identity.Tests;

public class ProfileTests
{
    [Fact]
    public void Create_NormalizesNamePhoneAndLanguage()
    {
        var result = Profile.Create("  Anna ", "+66 (81) 234-5678", " TH ", true, false, null);

        result.IsSuccess.ShouldBeTrue();
        result.Value!.DisplayName.ShouldBe("Anna");
        result.Value.Phone.ShouldBe("+66812345678");
        result.Value.PreferredLanguage.ShouldBe("th");
    }

    [Fact]
    public void Create_WithoutPhone_IsAllowed()
    {
        Profile.Create("Anna", "  ", "en", true, false, null).Value!.Phone.ShouldBeNull();
    }

    [Fact]
    public void Create_WithoutLanguage_DefaultsToEnglish()
    {
        Profile.Create("Anna", null, null, true, false, null).Value!.PreferredLanguage.ShouldBe("en");
    }

    [Theory]
    [InlineData("A", null, "en", false, null)]
    [InlineData("Anna", "081234567", "en", false, null)]
    [InlineData("Anna", "+123", "en", false, null)]
    [InlineData("Anna", null, "de", false, null)]
    [InlineData("Anna", null, "en", true, null)]
    public void Create_WithInvalidInput_Fails(string name, string? phone, string language, bool line, string? lineId)
    {
        Profile.Create(name, phone, language, true, line, lineId).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Create_WithTooLongName_Fails()
    {
        Profile.Create(new string('a', 51), null, "en", true, false, null).IsSuccess.ShouldBeFalse();
    }

    [Theory]
    [InlineData("anna@example.com", "anna")]
    [InlineData("no-at-sign", "no-at-sign")]
    [InlineData("anna+rentals@example.com", "anna")]
    public void DefaultDisplayName_IsTheLocalPartOfTheEmail(string email, string expected)
    {
        Profile.DefaultDisplayName(email).ShouldBe(expected);
    }
}
