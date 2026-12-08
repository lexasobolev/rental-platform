using System.Net;
using System.Net.Http.Json;
using RentalPlatform.Api.IntegrationTests.Infrastructure;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>E12-4: moderator notes on listings with internal, owner and public visibility.</summary>
[Collection(ApiTestGroup.Name)]
public class AdminNotesTests(ApiFactory factory)
{
    private sealed record Note(Guid Id, string Text, string Visibility, string AuthorName);

    private static async Task<Note> AddAsync(TestUser moderator, Guid listing, string text, string visibility)
    {
        var response = await moderator.Client.PostAsJsonAsync($"/api/moderation/listings/{listing}/notes", new { text, visibility });
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<Note>())!;
    }

    private static async Task<string[]> TextsAsync(HttpClient client, Guid listing) =>
        (await client.GetFromJsonAsync<Note[]>($"/api/listings/{listing}/notes"))!.Select(n => n.Text).Order().ToArray();

    [Fact]
    public async Task EachReader_SeesOnlyTheNotesMeantForThem()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var moderator = await TestUsers.CreateModeratorAsync(factory);
        using var anonymous = factory.CreateClient();
        var listing = await TestListings.CreateActiveAsync(owner.Client);

        await AddAsync(moderator, listing, "internal: documents checked", "Internal");
        await AddAsync(moderator, listing, "owner: remove the phone number", "Owner");
        await AddAsync(moderator, listing, "public: verified by a moderator", "Public");

        (await TextsAsync(moderator.Client, listing)).Length.ShouldBe(3);
        (await TextsAsync(owner.Client, listing)).ShouldBe(["owner: remove the phone number", "public: verified by a moderator"]);
        (await TextsAsync(tenant.Client, listing)).ShouldBe(["public: verified by a moderator"]);
        (await TextsAsync(anonymous, listing)).ShouldBe(["public: verified by a moderator"]);
        (await anonymous.GetFromJsonAsync<Note[]>($"/api/listings/{listing}/notes"))!.Single().AuthorName.ShouldBe("Moderator");

        var email = await factory.Emails.WaitForAsync(owner.Email, m => m.Subject.Contains("moderator left a note", StringComparison.Ordinal));
        email.HtmlBody.ShouldContain("remove the phone number");
    }

    [Fact]
    public async Task Notes_AreModeratorOnlyToWriteAndDelete_AndValidated()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var moderator = await TestUsers.CreateModeratorAsync(factory);
        var listing = await TestListings.CreateActiveAsync(owner.Client);

        (await owner.Client.PostAsJsonAsync($"/api/moderation/listings/{listing}/notes", new { text = "hi", visibility = "Public" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await moderator.Client.PostAsJsonAsync($"/api/moderation/listings/{listing}/notes", new { text = " ", visibility = "Public" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await moderator.Client.PostAsJsonAsync($"/api/moderation/listings/{Guid.NewGuid()}/notes", new { text = "x", visibility = "Public" }))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var note = await AddAsync(moderator, listing, "temporary", "Public");
        (await owner.Client.DeleteAsync(new Uri($"/api/moderation/notes/{note.Id}", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await moderator.Client.DeleteAsync(new Uri($"/api/moderation/notes/{note.Id}", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await TextsAsync(owner.Client, listing)).ShouldBeEmpty();
    }
}
