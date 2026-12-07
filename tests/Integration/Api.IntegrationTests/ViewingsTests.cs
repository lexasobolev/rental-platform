using System.Net;
using System.Net.Http.Json;
using RentalPlatform.Api.IntegrationTests.Infrastructure;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>E5-2: viewing requests.</summary>
[Collection(ApiTestGroup.Name)]
public class ViewingsTests(ApiFactory factory)
{
    private sealed record Viewing(
        Guid Id, Guid ListingId, Guid TenantId, Guid OwnerId, DateTimeOffset ProposedAt, string? Note, string Status,
        string OtherUserName = "", Guid? ConversationId = null);

    private sealed record Message(Guid SenderId, string Text);

    private static readonly DateTimeOffset Tomorrow = DateTimeOffset.UtcNow.AddDays(1);

    [Fact]
    public async Task Tenant_Requests_OwnerConfirms_BothAreNotified()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var listing = await TestListings.CreateActiveAsync(owner.Client);

        var response = await tenant.Client.PostAsJsonAsync("/api/viewings", new { listingId = listing, proposedAt = Tomorrow, note = "After 5 pm" });
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var viewing = (await response.Content.ReadFromJsonAsync<Viewing>())!;
        viewing.Status.ShouldBe("Pending");
        await factory.Emails.WaitForAsync(owner.Email, m => m.Subject.StartsWith("Viewing request", StringComparison.Ordinal));

        (await owner.Client.GetFromJsonAsync<Viewing[]>("/api/viewings"))!.Single().Id.ShouldBe(viewing.Id);

        var confirm = await owner.Client.PostAsync(new Uri($"/api/viewings/{viewing.Id}/confirm", UriKind.Relative), null);
        confirm.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await confirm.Content.ReadFromJsonAsync<Viewing>())!.Status.ShouldBe("Confirmed");
        await factory.Emails.WaitForAsync(tenant.Email, m => m.Subject.StartsWith("Viewing confirmed", StringComparison.Ordinal));

        (await owner.Client.PostAsync(new Uri($"/api/viewings/{viewing.Id}/decline", UriKind.Relative), null))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await tenant.Client.PostAsync(new Uri($"/api/viewings/{viewing.Id}/cancel", UriKind.Relative), null))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OnlyTheOwner_CanConfirm()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var stranger = await TestUsers.CreateAsync(factory);
        var listing = await TestListings.CreateActiveAsync(owner.Client);
        var viewing = await (await tenant.Client.PostAsJsonAsync("/api/viewings", new { listingId = listing, proposedAt = Tomorrow }))
            .Content.ReadFromJsonAsync<Viewing>();

        (await tenant.Client.PostAsync(new Uri($"/api/viewings/{viewing!.Id}/confirm", UriKind.Relative), null))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.Client.PostAsync(new Uri($"/api/viewings/{viewing.Id}/decline", UriKind.Relative), null))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RequestInThePast_IsRejected()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var listing = await TestListings.CreateActiveAsync(owner.Client);

        var response = await tenant.Client.PostAsJsonAsync("/api/viewings", new { listingId = listing, proposedAt = DateTimeOffset.UtcNow.AddHours(-2) });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Decline_WithReason_PostsItToTheConversation_AndNamesBothSides()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var listing = await TestListings.CreateActiveAsync(owner.Client);
        var viewing = (await (await tenant.Client.PostAsJsonAsync("/api/viewings", new { listingId = listing, proposedAt = Tomorrow }))
            .Content.ReadFromJsonAsync<Viewing>())!;

        var ownerView = (await owner.Client.GetFromJsonAsync<Viewing[]>("/api/viewings"))!.Single();
        ownerView.OtherUserName.ShouldNotBeNullOrWhiteSpace();
        ownerView.OtherUserName.ShouldNotBe("User");
        ownerView.ConversationId.ShouldBeNull();

        var decline = await owner.Client.PostAsJsonAsync(
            $"/api/viewings/{viewing.Id}/decline", new { message = "Only free from 15 January, sorry." });
        decline.StatusCode.ShouldBe(HttpStatusCode.OK);
        var declined = (await decline.Content.ReadFromJsonAsync<Viewing>())!;
        declined.Status.ShouldBe("Declined");
        declined.ConversationId.ShouldNotBeNull();

        var tenantView = (await tenant.Client.GetFromJsonAsync<Viewing[]>("/api/viewings"))!.Single();
        tenantView.ConversationId.ShouldBe(declined.ConversationId);
        var thread = await tenant.Client.GetFromJsonAsync<Message[]>($"/api/conversations/{declined.ConversationId}/messages");
        thread!.Single().Text.ShouldBe("Only free from 15 January, sorry.");
        thread!.Single().SenderId.ShouldBe(viewing.OwnerId);
    }

    [Fact]
    public async Task Owner_CanCallOff_AConfirmedViewing_ButNotAPendingOne()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var listing = await TestListings.CreateActiveAsync(owner.Client);
        var viewing = (await (await tenant.Client.PostAsJsonAsync("/api/viewings", new { listingId = listing, proposedAt = Tomorrow }))
            .Content.ReadFromJsonAsync<Viewing>())!;

        (await owner.Client.PostAsync(new Uri($"/api/viewings/{viewing.Id}/cancel", UriKind.Relative), null))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await owner.Client.PostAsync(new Uri($"/api/viewings/{viewing.Id}/confirm", UriKind.Relative), null))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        var cancel = await owner.Client.PostAsJsonAsync($"/api/viewings/{viewing.Id}/cancel", new { message = "Sorry, the roof is being fixed." });
        cancel.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await cancel.Content.ReadFromJsonAsync<Viewing>())!.Status.ShouldBe("Cancelled");
    }

    [Fact]
    public async Task Decline_WithTooLongMessage_IsRejected_AndNothingChanges()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var listing = await TestListings.CreateActiveAsync(owner.Client);
        var viewing = (await (await tenant.Client.PostAsJsonAsync("/api/viewings", new { listingId = listing, proposedAt = Tomorrow }))
            .Content.ReadFromJsonAsync<Viewing>())!;

        (await owner.Client.PostAsJsonAsync($"/api/viewings/{viewing.Id}/decline", new { message = new string('x', 2001) }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await owner.Client.GetFromJsonAsync<Viewing[]>("/api/viewings"))!.Single().Status.ShouldBe("Pending");
    }
}
