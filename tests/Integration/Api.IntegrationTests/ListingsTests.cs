using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RentalPlatform.Api.IntegrationTests.Infrastructure;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>E3-1, E3-3: creating, editing and managing listings.</summary>
[Collection(ApiTestGroup.Name)]
public class ListingsTests(ApiFactory factory)
{
    private sealed record ListingResponse(
        Guid Id,
        Guid OwnerId,
        string OwnerName,
        string Status,
        string Title,
        decimal PriceMonthThb,
        string[] Amenities,
        PhotoResponse[] Photos);

    private sealed record CardResponse(Guid Id, string Status, string? CoverPhotoUrl);

    [Fact]
    public async Task CreateListing_SavesDraftVisibleOnlyToOwner()
    {
        var owner = await TestUsers.CreateAsync(factory);
        var stranger = await TestUsers.CreateAsync(factory);
        using var anonymous = factory.CreateClient();

        var id = await TestListings.CreateDraftAsync(owner.Client);

        var asOwner = await owner.Client.GetFromJsonAsync<ListingResponse>($"/api/listings/{id}");
        asOwner!.Status.ShouldBe("Draft");
        asOwner.OwnerId.ShouldBe(owner.Id);
        asOwner.Amenities.ShouldBe(new[] { "Wifi", "AirConditioning" });
        (await stranger.Client.GetAsync(new Uri($"/api/listings/{id}", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await anonymous.GetAsync(new Uri($"/api/listings/{id}", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateListing_RequiresSignIn()
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/api/listings", TestListings.Input());

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateListing_WithLocationOffTheIsland_IsRejected()
    {
        var owner = await TestUsers.CreateAsync(factory);

        var response = await owner.Client.PostAsJsonAsync("/api/listings", TestListings.Input(latitude: 13.75, longitude: 100.5));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("island");
    }

    [Fact]
    public async Task CreateListing_WithUnknownEnumValue_IsRejected()
    {
        var owner = await TestUsers.CreateAsync(factory);

        var response = await owner.Client.PostAsJsonAsync("/api/listings", TestListings.Input(island: "Phuket"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateListing_ByOwner_ChangesIt_ByOthers_IsNotFound()
    {
        var owner = await TestUsers.CreateAsync(factory);
        var stranger = await TestUsers.CreateAsync(factory);
        var id = await TestListings.CreateDraftAsync(owner.Client);

        (await stranger.Client.PutAsJsonAsync($"/api/listings/{id}", TestListings.Input(price: 1_500m)))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await owner.Client.PutAsJsonAsync($"/api/listings/{id}", TestListings.Input(price: 30_000m)))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var listing = await owner.Client.GetFromJsonAsync<ListingResponse>($"/api/listings/{id}");
        listing!.PriceMonthThb.ShouldBe(30_000m);
    }

    [Fact]
    public async Task Publish_WithoutPhotos_IsRejected()
    {
        var owner = await TestUsers.CreateAsync(factory);
        var id = await TestListings.CreateDraftAsync(owner.Client);

        (await TestListings.ActionAsync(owner.Client, id, "publish")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Publish_MakesListingPublic_PauseHidesIt_ResumeShowsIt()
    {
        var owner = await TestUsers.CreateAsync(factory);
        using var anonymous = factory.CreateClient();
        var id = await TestListings.CreateActiveAsync(owner.Client);
        var url = new Uri($"/api/listings/{id}", UriKind.Relative);

        var page = await anonymous.GetFromJsonAsync<ListingResponse>(url);
        page!.Status.ShouldBe("Active");
        page.OwnerName.ShouldStartWith("user-");

        (await TestListings.ActionAsync(owner.Client, id, "pause")).EnsureSuccessStatusCode();
        (await anonymous.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        (await TestListings.ActionAsync(owner.Client, id, "resume")).EnsureSuccessStatusCode();
        (await anonymous.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await TestListings.ActionAsync(owner.Client, id, "archive")).EnsureSuccessStatusCode();
        (await anonymous.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await TestListings.ActionAsync(owner.Client, id, "resume")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task OnlyOwner_CanChangeStatus()
    {
        var owner = await TestUsers.CreateAsync(factory);
        var stranger = await TestUsers.CreateAsync(factory);
        var id = await TestListings.CreateActiveAsync(owner.Client);

        (await TestListings.ActionAsync(stranger.Client, id, "archive")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task MyListings_ShowsOwnListingsInAnyStatus()
    {
        var owner = await TestUsers.CreateAsync(factory);
        var draft = await TestListings.CreateDraftAsync(owner.Client);
        var active = await TestListings.CreateActiveAsync(owner.Client);

        var mine = await owner.Client.GetFromJsonAsync<CardResponse[]>("/api/listings/mine");

        mine!.Select(c => c.Id).ShouldBe(new[] { active, draft }, ignoreOrder: true);
        mine!.Single(c => c.Id == active).CoverPhotoUrl.ShouldNotBeNull();
        mine!.Single(c => c.Id == draft).Status.ShouldBe("Draft");
    }

    [Fact]
    public async Task Photos_AreValidatedStoredOrderedAndServed()
    {
        var owner = await TestUsers.CreateAsync(factory);
        using var anonymous = factory.CreateClient();
        var id = await TestListings.CreateDraftAsync(owner.Client);

        var notAnImage = await TestListings.UploadAsync(owner.Client, id, "just some text"u8.ToArray(), "photo.png");
        notAnImage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var tooBig = await TestListings.UploadAsync(owner.Client, id, TestListings.PngBytes((10 * 1024 * 1024) + 1));
        tooBig.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var firstBytes = TestListings.PngBytes();
        var first = await TestListings.UploadPhotoAsync(owner.Client, id, firstBytes);
        var second = await TestListings.UploadPhotoAsync(owner.Client, id);

        var reorder = await owner.Client.PutAsJsonAsync($"/api/listings/{id}/photos/order", new { photoIds = new[] { second.Id, first.Id } });
        reorder.StatusCode.ShouldBe(HttpStatusCode.OK);
        var listing = await owner.Client.GetFromJsonAsync<ListingResponse>($"/api/listings/{id}");
        listing!.Photos.Select(p => p.Id).ShouldBe(new[] { second.Id, first.Id });

        // Img tags send no bearer token: a draft's photo URL handed to its owner carries a signed token instead.
        first.Url.ShouldContain("?t=");
        (await anonymous.GetAsync(new Uri(first.Url, UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.OK);
        var plain = first.Url[..first.Url.IndexOf('?', StringComparison.Ordinal)];
        (await anonymous.GetAsync(new Uri(plain, UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await anonymous.GetAsync(new Uri(plain + "?t=forged", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        (await TestListings.ActionAsync(owner.Client, id, "publish")).EnsureSuccessStatusCode();
        var served = await anonymous.GetAsync(new Uri(plain, UriKind.Relative));
        served.Headers.CacheControl!.Public.ShouldBeTrue();
        served.StatusCode.ShouldBe(HttpStatusCode.OK);
        served.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");
        (await served.Content.ReadAsByteArrayAsync()).ShouldBe(firstBytes);

        var secondPlain = second.Url[..second.Url.IndexOf('?', StringComparison.Ordinal)];
        (await owner.Client.DeleteAsync(new Uri(secondPlain, UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await anonymous.GetAsync(new Uri(second.Url, UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task HidingOrDeletingAListing_TakesItsPhotosOffline_ButModeratorsCanStillSeeThem()
    {
        var owner = await TestUsers.CreateAsync(factory);
        var moderator = await TestUsers.CreateModeratorAsync(factory);
        using var anonymous = factory.CreateClient();
        var id = await TestListings.CreateActiveAsync(owner.Client);
        var publicUrl = (await anonymous.GetFromJsonAsync<ListingResponse>($"/api/listings/{id}"))!.Photos.Single().Url;
        publicUrl.ShouldNotContain("?t=");

        (await moderator.Client.PostAsJsonAsync($"/api/moderation/listings/{id}/delete", new { reason = "Scam" })).EnsureSuccessStatusCode();

        (await anonymous.GetAsync(new Uri(publicUrl, UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var signed = (await moderator.Client.GetFromJsonAsync<ListingResponse>($"/api/listings/{id}"))!.Photos.Single().Url;
        var photo = await anonymous.GetAsync(new Uri(signed, UriKind.Relative));
        photo.StatusCode.ShouldBe(HttpStatusCode.OK);
        photo.Headers.CacheControl!.NoStore.ShouldBeTrue();
    }

    [Fact]
    public async Task Photos_AreLimitedToTwentyPerListing()
    {
        var owner = await TestUsers.CreateAsync(factory);
        var id = await TestListings.CreateDraftAsync(owner.Client);
        for (var i = 0; i < 20; i++)
        {
            await TestListings.UploadPhotoAsync(owner.Client, id);
        }

        var twentyFirst = await TestListings.UploadAsync(owner.Client, id, TestListings.PngBytes());

        twentyFirst.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Photos_OfSomeoneElsesListing_CannotBeChanged()
    {
        var owner = await TestUsers.CreateAsync(factory);
        var stranger = await TestUsers.CreateAsync(factory);
        var id = await TestListings.CreateDraftAsync(owner.Client);
        var photo = await TestListings.UploadPhotoAsync(owner.Client, id);

        (await TestListings.UploadAsync(stranger.Client, id, TestListings.PngBytes())).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.Client.DeleteAsync(new Uri(photo.Url, UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Amenities_AreSerializedAsNames()
    {
        var owner = await TestUsers.CreateAsync(factory);
        var id = await TestListings.CreateDraftAsync(owner.Client, TestListings.Input(amenities: ["Pool", "PetsAllowed"]));

        using var json = JsonDocument.Parse(await owner.Client.GetStringAsync(new Uri($"/api/listings/{id}", UriKind.Relative)));

        json.RootElement.GetProperty("amenities").EnumerateArray().Select(a => a.GetString()).ShouldBe(new[] { "Pool", "PetsAllowed" });
        json.RootElement.GetProperty("propertyType").GetString().ShouldBe("Studio");
    }
}
