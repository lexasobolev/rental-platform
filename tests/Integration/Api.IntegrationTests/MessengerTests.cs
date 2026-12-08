using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using RentalPlatform.Api.IntegrationTests.Infrastructure;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>E11-1: photos in conversations, read receipts and the typing indicator.</summary>
[Collection(ApiTestGroup.Name)]
public class MessengerTests(ApiFactory factory)
{
    private sealed record Message(Guid Id, Guid SenderId, string Text, DateTimeOffset? ReadAt, string? PhotoUrl);

    private sealed record Started(Guid ConversationId, Message Message);

    private sealed record Conversation(Guid Id, string? LastMessage);

    private sealed record ConversationEvent(Guid ConversationId, DateTimeOffset? ReadAt);

    private async Task<(TestUser Owner, TestUser Tenant, Guid ConversationId)> StartAsync()
    {
        var owner = await TestUsers.CreateAsync(factory, "owner");
        var tenant = await TestUsers.CreateAsync(factory, "tenant");
        var listing = await TestListings.CreateActiveAsync(owner.Client);
        var response = await tenant.Client.PostAsJsonAsync("/api/conversations", new { listingId = listing, text = "Hello!" });
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (owner, tenant, (await response.Content.ReadFromJsonAsync<Started>())!.ConversationId);
    }

    private static async Task<HttpResponseMessage> SendPhotoAsync(HttpClient client, Guid conversationId, byte[] bytes, string? caption = null)
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "photo.png");
        if (caption is not null)
        {
            form.Add(new StringContent(caption), "caption");
        }

        return await client.PostAsync(new Uri($"/api/conversations/{conversationId}/photos", UriKind.Relative), form);
    }

    private HubConnection Hub(TestUser user) =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/chat"), o =>
            {
                o.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                o.AccessTokenProvider = () => Task.FromResult<string?>(user.AccessToken);
                o.Transports = HttpTransportType.LongPolling;
            })
            .Build();

    [Fact]
    public async Task Photo_IsSent_ShownInTheThreadAndInbox_AndServedByItsUrl()
    {
        var (owner, tenant, conversation) = await StartAsync();
        var png = TestListings.PngBytes();

        var response = await SendPhotoAsync(owner.Client, conversation, png, "The pool today");
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var sent = (await response.Content.ReadFromJsonAsync<Message>())!;
        sent.Text.ShouldBe("The pool today");
        sent.PhotoUrl.ShouldNotBeNull();
        sent.PhotoUrl.ShouldStartWith("/api/chat-photos/");

        var thread = await tenant.Client.GetFromJsonAsync<Message[]>($"/api/conversations/{conversation}/messages");
        thread!.First().PhotoUrl.ShouldBe(sent.PhotoUrl);

        // <img> tags send no token, so the photo URL works without one.
        using var anonymous = factory.CreateClient();
        var photo = await anonymous.GetAsync(new Uri(sent.PhotoUrl, UriKind.Relative));
        photo.StatusCode.ShouldBe(HttpStatusCode.OK);
        photo.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");
        (await photo.Content.ReadAsByteArrayAsync()).ShouldBe(png);

        var withoutCaption = (await (await SendPhotoAsync(owner.Client, conversation, png)).Content.ReadFromJsonAsync<Message>())!;
        withoutCaption.Text.ShouldBe(string.Empty);
        (await tenant.Client.GetFromJsonAsync<Conversation[]>("/api/conversations"))!.Single().LastMessage.ShouldBe("📷 Photo");
    }

    [Fact]
    public async Task Photo_MustBeAnImage_AndOnlyParticipantsCanSendOne()
    {
        var (_, tenant, conversation) = await StartAsync();
        var stranger = await TestUsers.CreateAsync(factory, "stranger");

        (await SendPhotoAsync(tenant.Client, conversation, "not an image at all"u8.ToArray()))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await SendPhotoAsync(stranger.Client, conversation, TestListings.PngBytes()))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);

        using var anonymous = factory.CreateClient();
        (await anonymous.GetAsync(new Uri("/api/chat-photos/../../etc/passwd", UriKind.Relative)))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await anonymous.GetAsync(new Uri($"/api/chat-photos/{Guid.NewGuid():N}/{Guid.NewGuid():N}.png", UriKind.Relative)))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Reading_TellsTheSender_AndTyping_IsRelayedToTheOtherSide()
    {
        var (owner, tenant, conversation) = await StartAsync();
        var read = new TaskCompletionSource<ConversationEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var typing = new TaskCompletionSource<ConversationEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var tenantHub = Hub(tenant);
        tenantHub.On<ConversationEvent>("messagesRead", e => read.TrySetResult(e));
        tenantHub.On<ConversationEvent>("typing", e => typing.TrySetResult(e));
        await tenantHub.StartAsync();
        await using var ownerHub = Hub(owner);
        await ownerHub.StartAsync();

        (await owner.Client.PostAsync(new Uri($"/api/conversations/{conversation}/read", UriKind.Relative), null)).EnsureSuccessStatusCode();
        var receipt = await read.Task.WaitAsync(TimeSpan.FromSeconds(10));
        receipt.ConversationId.ShouldBe(conversation);
        receipt.ReadAt.ShouldNotBeNull();
        (await tenant.Client.GetFromJsonAsync<Message[]>($"/api/conversations/{conversation}/messages"))!.Single().ReadAt.ShouldNotBeNull();

        await ownerHub.InvokeAsync("Typing", conversation);
        (await typing.Task.WaitAsync(TimeSpan.FromSeconds(10))).ConversationId.ShouldBe(conversation);
    }
}
