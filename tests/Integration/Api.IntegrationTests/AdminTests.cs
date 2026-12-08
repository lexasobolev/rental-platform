using System.Net;
using System.Net.Http.Json;
using RentalPlatform.Api.IntegrationTests.Infrastructure;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>E12-1: banning users, soft-deleting listings and the moderators' action log.</summary>
[Collection(ApiTestGroup.Name)]
public class AdminTests(ApiFactory factory)
{
    private sealed record Account(Guid Id, string Email, bool IsModerator, DateTimeOffset? BannedAt, string? BanReason);

    private sealed record Moderation(DateTimeOffset? DeletedAt, string? DeletedReason, DateTimeOffset? SuspendedAt);

    private sealed record ListingView(Guid Id, Moderation? Moderation);

    private sealed record ListingCard(Guid Id);

    private sealed record LogEntry(string Kind, Guid TargetId, string Subject, string? Reason, string ActorName);

    private static Task<HttpResponseMessage> Post(TestUser user, string url, object? body = null) =>
        user.Client.PostAsJsonAsync(url, body ?? new { });

    /// <summary>Visitors see exactly the public listings; search and map use the same rule (Listing.Public).</summary>
    private async Task<bool> InSearchAsync(Guid listing)
    {
        using var anonymous = factory.CreateClient();
        return (await anonymous.GetAsync(new Uri($"/api/listings/{listing}", UriKind.Relative))).StatusCode == HttpStatusCode.OK;
    }

    [Fact]
    public async Task Ban_BlocksSignInAndOldTokens_HidesListings_AndUnbanRestoresEverything()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var moderator = await TestUsers.CreateModeratorAsync(factory);
        var listing = await TestListings.CreateActiveAsync(owner.Client);
        (await InSearchAsync(listing)).ShouldBeTrue();

        (await Post(moderator, $"/api/moderation/users/{owner.Id}/ban", new { reason = " " })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var ban = await Post(moderator, $"/api/moderation/users/{owner.Id}/ban", new { reason = "Fake listings" });
        ban.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ban.Content.ReadFromJsonAsync<Account>())!.BanReason.ShouldBe("Fake listings");

        (await owner.Client.GetAsync(new Uri("/api/me", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var fresh = factory.CreateClient();
        (await TestUsers.LoginAsync(fresh, owner.Email, owner.Password)).IsSuccessStatusCode.ShouldBeFalse();
        (await InSearchAsync(listing)).ShouldBeFalse();
        var seenByModerator = await moderator.Client.GetFromJsonAsync<ListingView>($"/api/listings/{listing}");
        seenByModerator!.Moderation!.SuspendedAt.ShouldNotBeNull();

        var found = await moderator.Client.GetFromJsonAsync<Account[]>($"/api/moderation/users?query={Uri.EscapeDataString(owner.Email)}");
        found!.Single().BannedAt.ShouldNotBeNull();
        (await Post(moderator, $"/api/moderation/users/{owner.Id}/ban", new { reason = "again" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        (await Post(moderator, $"/api/moderation/users/{owner.Id}/unban")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await TestUsers.LoginAsync(fresh, owner.Email, owner.Password)).IsSuccessStatusCode.ShouldBeTrue();
        (await InSearchAsync(listing)).ShouldBeTrue();

        var log = await moderator.Client.GetFromJsonAsync<LogEntry[]>("/api/moderation/log");
        log!.Where(e => e.TargetId == owner.Id).Select(e => e.Kind).ShouldBe(["UnbanUser", "BanUser"]);
        log!.First(e => e.Kind == "BanUser" && e.TargetId == owner.Id).Reason.ShouldBe("Fake listings");
    }

    [Fact]
    public async Task Moderators_CannotBeBanned_AndOrdinaryUsers_CannotUseTheAdminApi()
    {
        var moderator = await TestUsers.CreateModeratorAsync(factory);
        var other = await TestUsers.CreateModeratorAsync(factory);
        var user = await TestUsers.CreateAsync(factory);

        (await Post(moderator, $"/api/moderation/users/{other.Id}/ban", new { reason = "x" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Post(moderator, $"/api/moderation/users/{moderator.Id}/ban", new { reason = "x" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Post(user, $"/api/moderation/users/{moderator.Id}/ban", new { reason = "x" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await user.Client.GetAsync(new Uri("/api/moderation/users", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeletedListing_IsGoneForEveryoneButModerators_AndRestoreBringsItBack()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var moderator = await TestUsers.CreateModeratorAsync(factory);
        var listing = await TestListings.CreateActiveAsync(owner.Client);

        (await Post(moderator, $"/api/moderation/listings/{listing}/delete", new { reason = "" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Post(moderator, $"/api/moderation/listings/{listing}/delete", new { reason = "Duplicate of another listing" }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await InSearchAsync(listing)).ShouldBeFalse();
        (await owner.Client.GetAsync(new Uri($"/api/listings/{listing}", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await owner.Client.GetFromJsonAsync<ListingCard[]>("/api/listings/mine"))!.ShouldNotContain(c => c.Id == listing);
        var asModerator = await moderator.Client.GetFromJsonAsync<ListingView>($"/api/listings/{listing}");
        asModerator!.Moderation!.DeletedReason.ShouldBe("Duplicate of another listing");

        (await Post(moderator, $"/api/moderation/listings/{listing}/restore")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await Post(moderator, $"/api/moderation/listings/{listing}/restore")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await InSearchAsync(listing)).ShouldBeTrue();
        (await owner.Client.GetFromJsonAsync<ListingCard[]>("/api/listings/mine"))!.ShouldContain(c => c.Id == listing);
    }
}
