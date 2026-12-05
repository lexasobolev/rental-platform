using System.Net;
using System.Net.Http.Json;
using RentalPlatform.Api.IntegrationTests.Infrastructure;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>E5-2: viewing requests.</summary>
[Collection(ApiTestGroup.Name)]
public class ViewingsTests(ApiFactory factory)
{
    private sealed record Viewing(Guid Id, Guid ListingId, Guid TenantId, Guid OwnerId, DateTimeOffset ProposedAt, string? Note, string Status);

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
}
