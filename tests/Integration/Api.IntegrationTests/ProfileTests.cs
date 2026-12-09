using System.Net;
using System.Net.Http.Json;
using RentalPlatform.Api.IntegrationTests.Infrastructure;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>E2-3: profile of the signed-in user; other users' data is not reachable.</summary>
[Collection(ApiTestGroup.Name)]
public class ProfileTests(ApiFactory factory)
{
    private sealed record Profile(Guid Id, string Email, string DisplayName, string? Phone, string PreferredLanguage, bool IsModerator);

    [Fact]
    public async Task Me_WithoutToken_IsUnauthorized()
    {
        using var client = factory.CreateClient();

        (await client.GetAsync(new Uri("/api/me", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task NewUser_HasDefaultDisplayNameFromEmail()
    {
        var user = await TestUsers.CreateAsync(factory, "anna");

        var me = await user.Client.GetFromJsonAsync<Profile>("/api/me");

        me!.Email.ShouldBe(user.Email);
        me.DisplayName.ShouldStartWith("anna-");
        me.IsModerator.ShouldBeFalse();
    }

    [Fact]
    public async Task UpdateProfile_SavesNormalizedValues()
    {
        var user = await TestUsers.CreateAsync(factory);

        var response = await user.Client.PutAsJsonAsync("/api/me", new
        {
            displayName = "  Anna Owner ",
            phone = "+66 81 234 5678",
            preferredLanguage = "RU",
            emailNotifications = true,
            lineNotifications = false,
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var me = await user.Client.GetFromJsonAsync<Profile>("/api/me");
        me!.DisplayName.ShouldBe("Anna Owner");
        me.Phone.ShouldBe("+66812345678");
        me.PreferredLanguage.ShouldBe("ru");
    }

    [Theory]
    [InlineData("A", "+66812345678", "en")]
    [InlineData("Anna", "0812345678", "en")]
    [InlineData("Anna", "+66812345678", "de")]
    public async Task UpdateProfile_WithInvalidValues_IsRejected(string displayName, string phone, string language)
    {
        var user = await TestUsers.CreateAsync(factory);

        var response = await user.Client.PutAsJsonAsync("/api/me", new
        {
            displayName,
            phone,
            preferredLanguage = language,
            emailNotifications = true,
            lineNotifications = false,
        });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task EachUser_SeesOnlyTheirOwnProfile()
    {
        var anna = await TestUsers.CreateAsync(factory);
        var boris = await TestUsers.CreateAsync(factory);

        var asBoris = await boris.Client.GetFromJsonAsync<Profile>("/api/me");

        asBoris!.Id.ShouldBe(boris.Id);
        asBoris.Email.ShouldNotBe(anna.Email);
    }

    private sealed record StyleProfile(string InterfaceStyle);

    [Fact]
    public async Task InterfaceStyle_DefaultsToLagoon_CanBeChanged_AndIsValidated()
    {
        var user = await TestUsers.CreateAsync(factory);

        (await user.Client.GetFromJsonAsync<StyleProfile>("/api/me"))!.InterfaceStyle.ShouldBe("lagoon");
        var set = await user.Client.PutAsJsonAsync("/api/me/interface-style", new { style = "Nomad" });
        set.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await set.Content.ReadFromJsonAsync<StyleProfile>())!.InterfaceStyle.ShouldBe("nomad");
        (await user.Client.GetFromJsonAsync<StyleProfile>("/api/me"))!.InterfaceStyle.ShouldBe("nomad");
        (await user.Client.PutAsJsonAsync("/api/me/interface-style", new { style = "neon" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
