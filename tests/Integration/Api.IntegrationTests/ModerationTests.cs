using System.Net;
using System.Net.Http.Json;
using RentalPlatform.Api.IntegrationTests.Infrastructure;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>E6-1, E6-2: user reports, moderation queue, automatic fraud flags.</summary>
[Collection(ApiTestGroup.Name)]
public class ModerationTests(ApiFactory factory)
{
    private sealed record Report(Guid Id, Guid ListingId, string ListingTitle, bool IsAutomatic, string Reason, string? Comment, string Status);

    private sealed record Listing(Guid Id, string Status, string? HiddenReason, string[] FraudFlags);

    private static Task<HttpResponseMessage> ReportAsync(TestUser user, Guid listing, string reason, string? comment = null) =>
        user.Client.PostAsJsonAsync($"/api/listings/{listing}/reports", new { reason, comment });

    private static async Task<Report[]> QueueAsync(TestUser moderator) =>
        (await moderator.Client.GetFromJsonAsync<Report[]>("/api/moderation/reports"))!;

    [Fact]
    public async Task UserReport_ReachesModerator_HideRemovesListingAndTellsOwnerWhy()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var moderator = await TestUsers.CreateModeratorAsync(factory);
        using var anonymous = factory.CreateClient();
        var listing = await TestListings.CreateActiveAsync(owner.Client);

        (await ReportAsync(tenant, listing, "Scam", "Asked me to pay a deposit by crypto")).StatusCode.ShouldBe(HttpStatusCode.OK);

        var report = (await QueueAsync(moderator)).Single(r => r.ListingId == listing);
        report.IsAutomatic.ShouldBeFalse();
        report.Reason.ShouldBe("Scam");

        (await moderator.Client.PostAsJsonAsync($"/api/moderation/reports/{report.Id}/hide", new { note = "Payment outside the platform" }))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        (await anonymous.GetAsync(new Uri($"/api/listings/{listing}", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var asOwner = await owner.Client.GetFromJsonAsync<Listing>($"/api/listings/{listing}");
        asOwner!.Status.ShouldBe("Hidden");
        asOwner.HiddenReason.ShouldBe("Payment outside the platform");
        var email = await factory.Emails.WaitForAsync(owner.Email, m => m.Subject.Contains("hidden", StringComparison.Ordinal));
        email.HtmlBody.ShouldContain("Payment outside the platform");
        (await QueueAsync(moderator)).ShouldNotContain(r => r.ListingId == listing);
    }

    [Fact]
    public async Task Hide_WithoutNote_IsRejected_AndDismissKeepsListing()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var moderator = await TestUsers.CreateModeratorAsync(factory);
        var listing = await TestListings.CreateActiveAsync(owner.Client);
        await ReportAsync(tenant, listing, "NotAvailable");
        var report = (await QueueAsync(moderator)).Single(r => r.ListingId == listing);

        (await moderator.Client.PostAsync(new Uri($"/api/moderation/reports/{report.Id}/hide", UriKind.Relative), null))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await moderator.Client.PostAsync(new Uri($"/api/moderation/reports/{report.Id}/dismiss", UriKind.Relative), null))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        (await owner.Client.GetFromJsonAsync<Listing>($"/api/listings/{listing}"))!.Status.ShouldBe("Active");
        (await moderator.Client.PostAsync(new Uri($"/api/moderation/reports/{report.Id}/dismiss", UriKind.Relative), null))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Reports_AreValidated()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var listing = await TestListings.CreateActiveAsync(owner.Client);
        var draft = await TestListings.CreateDraftAsync(owner.Client);

        (await ReportAsync(owner, listing, "Scam")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReportAsync(tenant, listing, "Other")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReportAsync(tenant, listing, "AutomaticCheck")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReportAsync(tenant, draft, "Scam")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        using var anonymous = factory.CreateClient();
        (await anonymous.PostAsJsonAsync($"/api/listings/{listing}/reports", new { reason = "Scam" })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ModerationQueue_IsOnlyForModerators()
    {
        var user = await TestUsers.CreateAsync(factory);
        using var anonymous = factory.CreateClient();

        (await user.Client.GetAsync(new Uri("/api/moderation/reports", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await anonymous.GetAsync(new Uri("/api/moderation/reports", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SuspiciouslyLowPrice_WaitsForReview_UntilModeratorApproves()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var moderator = await TestUsers.CreateModeratorAsync(factory);
        using var anonymous = factory.CreateClient();

        // Market on Koh Tao for 5-bedroom houses: ~60,000 THB (no other test uses this segment).
        for (var i = 0; i < 5; i++)
        {
            await TestListings.CreateActiveAsync(owner.Client, TestListings.Input(price: 60_000m, island: "KohTao", bedrooms: 5));
        }

        var scammer = await TestUsers.CreateAsync(factory, "cheap");
        var cheap = await TestListings.CreateDraftAsync(scammer.Client, TestListings.Input(price: 9_000m, island: "KohTao", bedrooms: 5));
        await TestListings.UploadPhotoAsync(scammer.Client, cheap);
        var publish = await TestListings.ActionAsync(scammer.Client, cheap, "publish");
        (await publish.Content.ReadFromJsonAsync<StatusResponse>())!.Status.ShouldBe("PendingReview");
        (await anonymous.GetAsync(new Uri($"/api/listings/{cheap}", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await scammer.Client.GetFromJsonAsync<Listing>($"/api/listings/{cheap}"))!.FraudFlags.ShouldContain("price_below_half_of_median");

        var report = (await QueueAsync(moderator)).Single(r => r.ListingId == cheap);
        report.IsAutomatic.ShouldBeTrue();
        report.Comment.ShouldBe("price_below_half_of_median");

        (await moderator.Client.PostAsync(new Uri($"/api/moderation/reports/{report.Id}/approve", UriKind.Relative), null))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        (await anonymous.GetFromJsonAsync<Listing>($"/api/listings/{cheap}"))!.Status.ShouldBe("Active");
    }

    [Fact]
    public async Task PhotoReusedByAnotherOwner_IsFlagged()
    {
        var original = await TestUsers.CreateAsync(factory, "original");
        var copycat = await TestUsers.CreateAsync(factory, "copycat");
        var bytes = TestListings.PngBytes();
        var first = await TestListings.CreateDraftAsync(original.Client);
        await TestListings.UploadPhotoAsync(original.Client, first, bytes);
        (await TestListings.ActionAsync(original.Client, first, "publish")).EnsureSuccessStatusCode();

        var copy = await TestListings.CreateDraftAsync(copycat.Client);
        await TestListings.UploadPhotoAsync(copycat.Client, copy, bytes);
        var publish = await TestListings.ActionAsync(copycat.Client, copy, "publish");

        (await publish.Content.ReadFromJsonAsync<StatusResponse>())!.Status.ShouldBe("PendingReview");
        (await copycat.Client.GetFromJsonAsync<Listing>($"/api/listings/{copy}"))!.FraudFlags.ShouldBe(new[] { "photo_used_by_another_owner" });
    }

    [Fact]
    public async Task SameTitleAtSameSpotByAnotherOwner_IsFlagged()
    {
        var first = await TestUsers.CreateAsync(factory);
        var second = await TestUsers.CreateAsync(factory);
        var title = $"Jungle bungalow {Guid.NewGuid():N}"[..28];
        await TestListings.CreateActiveAsync(first.Client, TestListings.Input(title: title, latitude: 9.7701, longitude: 100.0301));

        var copy = await TestListings.CreateDraftAsync(second.Client, TestListings.Input(title: title.ToUpperInvariant(), latitude: 9.7702, longitude: 100.0302));
        await TestListings.UploadPhotoAsync(second.Client, copy);
        var publish = await TestListings.ActionAsync(second.Client, copy, "publish");

        (await publish.Content.ReadFromJsonAsync<StatusResponse>())!.Status.ShouldBe("PendingReview");
    }
}
