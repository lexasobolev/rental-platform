using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using RentalPlatform.Api.IntegrationTests.Infrastructure;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>E5-1, E5-3: conversations, unread counts, live delivery, spam rules and notifications.</summary>
[Collection(ApiTestGroup.Name)]
public class MessagingTests(ApiFactory factory)
{
    private sealed record Message(Guid Id, Guid ConversationId, Guid SenderId, string Text, DateTimeOffset SentAt, DateTimeOffset? ReadAt);

    private sealed record Started(Guid ConversationId, Message Message);

    private sealed record Conversation(Guid Id, Guid ListingId, string ListingTitle, Guid OtherUserId, bool IAmOwner, string? LastMessage, int UnreadCount);

    private async Task<(TestUser Owner, TestUser Tenant, Guid Listing)> SetupAsync()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var listing = await TestListings.CreateActiveAsync(owner.Client);
        return (owner, tenant, listing);
    }

    private static async Task<Started> StartAsync(TestUser tenant, Guid listing, string text)
    {
        var response = await tenant.Client.PostAsJsonAsync("/api/conversations", new { listingId = listing, text });
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<Started>())!;
    }

    [Fact]
    public async Task TenantAndOwner_ExchangeMessages_WithUnreadCounts()
    {
        var (owner, tenant, listing) = await SetupAsync();

        var started = await StartAsync(tenant, listing, "Hi! Is it available from January?");

        var ownerInbox = await owner.Client.GetFromJsonAsync<Conversation[]>("/api/conversations");
        var thread = ownerInbox!.Single();
        thread.Id.ShouldBe(started.ConversationId);
        thread.IAmOwner.ShouldBeTrue();
        thread.OtherUserId.ShouldBe(tenant.Id);
        thread.UnreadCount.ShouldBe(1);
        thread.LastMessage.ShouldBe("Hi! Is it available from January?");

        (await owner.Client.PostAsync(new Uri($"/api/conversations/{thread.Id}/read", UriKind.Relative), null)).EnsureSuccessStatusCode();
        (await owner.Client.PostAsJsonAsync($"/api/conversations/{thread.Id}/messages", new { text = "Yes, it is." }))
            .StatusCode.ShouldBe(HttpStatusCode.Created);

        (await owner.Client.GetFromJsonAsync<Conversation[]>("/api/conversations"))!.Single().UnreadCount.ShouldBe(0);
        var tenantThread = (await tenant.Client.GetFromJsonAsync<Conversation[]>("/api/conversations"))!.Single();
        tenantThread.UnreadCount.ShouldBe(1);
        tenantThread.IAmOwner.ShouldBeFalse();

        var history = await tenant.Client.GetFromJsonAsync<Message[]>($"/api/conversations/{thread.Id}/messages");
        history!.Select(m => m.Text).ShouldBe(new[] { "Yes, it is.", "Hi! Is it available from January?" });
        history![1].ReadAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task SecondMessageAboutSameListing_ReusesTheConversation()
    {
        var (_, tenant, listing) = await SetupAsync();

        var first = await StartAsync(tenant, listing, "First question");
        var second = await StartAsync(tenant, listing, "Second question");

        second.ConversationId.ShouldBe(first.ConversationId);
    }

    [Fact]
    public async Task Strangers_CannotReadOrPost()
    {
        var (_, tenant, listing) = await SetupAsync();
        var stranger = await TestUsers.CreateAsync(factory);
        var started = await StartAsync(tenant, listing, "Hello");

        (await stranger.Client.GetAsync(new Uri($"/api/conversations/{started.ConversationId}/messages", UriKind.Relative)))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.Client.PostAsJsonAsync($"/api/conversations/{started.ConversationId}/messages", new { text = "hi" }))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await stranger.Client.GetFromJsonAsync<Conversation[]>("/api/conversations"))!.ShouldBeEmpty();
    }

    [Fact]
    public async Task Owner_CannotMessageAboutOwnListing_AndDraftsCannotBeMessaged()
    {
        var (owner, tenant, listing) = await SetupAsync();
        var draft = await TestListings.CreateDraftAsync(owner.Client);

        (await owner.Client.PostAsJsonAsync("/api/conversations", new { listingId = listing, text = "hi" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await tenant.Client.PostAsJsonAsync("/api/conversations", new { listingId = draft, text = "hi" }))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SpamRules_RejectLinkFloodingAndRepeats()
    {
        var (_, tenant, listing) = await SetupAsync();
        var started = await StartAsync(tenant, listing, "Hello there");
        var url = $"/api/conversations/{started.ConversationId}/messages";

        (await tenant.Client.PostAsJsonAsync(url, new { text = "http://a.io http://b.io http://c.io http://d.io" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await tenant.Client.PostAsJsonAsync(url, new { text = "Hello there" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await tenant.Client.PostAsJsonAsync(url, new { text = "   " }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task NewMessage_IsPushedLive_AndEmailedToTheRecipient()
    {
        var (owner, tenant, listing) = await SetupAsync();
        var received = new TaskCompletionSource<Message>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var hub = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/chat"), o =>
            {
                o.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                o.AccessTokenProvider = () => Task.FromResult<string?>(owner.AccessToken);
                o.Transports = HttpTransportType.LongPolling;
            })
            .Build();
        hub.On<Message>("messageReceived", m => received.TrySetResult(m));
        await hub.StartAsync();

        await StartAsync(tenant, listing, "Can I bring a cat?");

        var live = await received.Task.WaitAsync(TimeSpan.FromSeconds(10));
        live.Text.ShouldBe("Can I bring a cat?");
        live.SenderId.ShouldBe(tenant.Id);
        var email = await factory.Emails.WaitForAsync(owner.Email, m => m.Subject.StartsWith("New message", StringComparison.Ordinal));
        email.HtmlBody.ShouldContain("Can I bring a cat?");
    }

    [Fact]
    public async Task Notifications_RespectTheRecipientsSettings_AndEncodeHtml()
    {
        var (owner, tenant, listing) = await SetupAsync();
        (await owner.Client.PutAsJsonAsync("/api/me", new
        {
            displayName = "Quiet Owner",
            preferredLanguage = "en",
            emailNotifications = false,
            lineNotifications = false,
        })).EnsureSuccessStatusCode();
        var started = await StartAsync(tenant, listing, "<b>first</b>");

        // The owner opted out; the tenant still gets an email for the reply, with HTML escaped.
        (await owner.Client.PostAsJsonAsync($"/api/conversations/{started.ConversationId}/messages", new { text = "<script>x</script>" }))
            .EnsureSuccessStatusCode();
        var toTenant = await factory.Emails.WaitForAsync(tenant.Email, m => m.Subject.StartsWith("New message", StringComparison.Ordinal));
        toTenant.HtmlBody.ShouldContain("&lt;script&gt;");
        toTenant.HtmlBody.ShouldNotContain("<script>");
        factory.Emails.To(owner.Email).ShouldNotContain(m => m.Subject.StartsWith("New message", StringComparison.Ordinal));
    }
}
