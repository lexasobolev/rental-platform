using RentalPlatform.Messaging.Domain;

namespace RentalPlatform.Messaging.Tests;

public class MessagingDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid Owner = Guid.NewGuid();

    [Fact]
    public void Conversation_CannotBeStartedWithYourself() =>
        Conversation.Start(Guid.NewGuid(), Owner, Owner, Now).IsSuccess.ShouldBeFalse();

    [Fact]
    public void Post_ByParticipant_TrimsTextAndMovesLastMessageTime()
    {
        var conversation = Conversation.Start(Guid.NewGuid(), Tenant, Owner, Now).Value!;

        var message = conversation.Post(Owner, "  hello  ", Now.AddMinutes(5)).Value!;

        message.Text.ShouldBe("hello");
        conversation.LastMessageAt.ShouldBe(Now.AddMinutes(5));
        conversation.OtherParticipant(Owner).ShouldBe(Tenant);
        conversation.OtherParticipant(Tenant).ShouldBe(Owner);
    }

    [Fact]
    public void Post_ByStranger_OrEmptyOrTooLong_Fails()
    {
        var conversation = Conversation.Start(Guid.NewGuid(), Tenant, Owner, Now).Value!;

        conversation.Post(Guid.NewGuid(), "hi", Now).IsSuccess.ShouldBeFalse();
        conversation.Post(Tenant, "  ", Now).IsSuccess.ShouldBeFalse();
        conversation.Post(Tenant, new string('x', MessageText.MaxLength + 1), Now).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void MarkRead_KeepsTheFirstReadTime()
    {
        var message = Conversation.Start(Guid.NewGuid(), Tenant, Owner, Now).Value!.Post(Tenant, "hi", Now).Value!;

        message.MarkRead(Now.AddMinutes(1));
        message.MarkRead(Now.AddMinutes(2));

        message.ReadAt.ShouldBe(Now.AddMinutes(1));
    }

    [Fact]
    public void SpamRules_AllowNormalMessages() =>
        SpamRules.Check("Is the pool shared? See https://example.com", ["Hello"]).IsSuccess.ShouldBeTrue();

    [Fact]
    public void SpamRules_RejectTooManyLinks() =>
        SpamRules.Check("www.a.io www.b.io http://c.io https://d.io", []).IsSuccess.ShouldBeFalse();

    [Fact]
    public void SpamRules_RejectRepeatedText() =>
        SpamRules.Check("Hello", [" hello "]).IsSuccess.ShouldBeFalse();

    [Fact]
    public void SpamRules_RejectFlooding() =>
        SpamRules.Check("new", Enumerable.Range(0, SpamRules.MaxMessagesPerWindow).Select(i => $"m{i}").ToList()).IsSuccess.ShouldBeFalse();

    [Fact]
    public void Viewing_MustBeInTheAllowedWindow()
    {
        Viewing.Request(Guid.NewGuid(), Tenant, Owner, Now.AddMinutes(30), null, Now).IsSuccess.ShouldBeFalse();
        Viewing.Request(Guid.NewGuid(), Tenant, Owner, Now.AddDays(91), null, Now).IsSuccess.ShouldBeFalse();
        Viewing.Request(Guid.NewGuid(), Owner, Owner, Now.AddDays(1), null, Now).IsSuccess.ShouldBeFalse();
        Viewing.Request(Guid.NewGuid(), Tenant, Owner, Now.AddDays(1), new string('n', 501), Now).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Viewing_Lifecycle()
    {
        var viewing = Viewing.Request(Guid.NewGuid(), Tenant, Owner, Now.AddDays(1), "  after 5  ", Now).Value!;
        viewing.Note.ShouldBe("after 5");

        viewing.Confirm(Tenant, Now).IsSuccess.ShouldBeFalse();
        viewing.Confirm(Owner, Now).IsSuccess.ShouldBeTrue();
        viewing.Decline(Owner, Now).IsSuccess.ShouldBeFalse();
        viewing.Cancel(Tenant, Now).IsSuccess.ShouldBeTrue();
        viewing.Status.ShouldBe(ViewingStatus.Cancelled);
        viewing.Cancel(Tenant, Now).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Owner_CanCallOff_OnlyAConfirmedViewing()
    {
        var viewing = Viewing.Request(Guid.NewGuid(), Tenant, Owner, Now.AddDays(1), null, Now).Value!;

        viewing.Cancel(Owner, Now).IsSuccess.ShouldBeFalse();
        viewing.Cancel(Guid.NewGuid(), Now).IsSuccess.ShouldBeFalse();
        viewing.Confirm(Owner, Now).IsSuccess.ShouldBeTrue();
        viewing.Cancel(Owner, Now).IsSuccess.ShouldBeTrue();
        viewing.Status.ShouldBe(ViewingStatus.Cancelled);
    }

    [Fact]
    public void Viewing_CanBeDeclined()
    {
        var viewing = Viewing.Request(Guid.NewGuid(), Tenant, Owner, Now.AddDays(1), null, Now).Value!;

        viewing.Decline(Owner, Now).IsSuccess.ShouldBeTrue();
        viewing.Status.ShouldBe(ViewingStatus.Declined);
        viewing.IsParticipant(Guid.NewGuid()).ShouldBeFalse();
    }

    [Fact]
    public void PostPhoto_GivesAValidKey_InTheConversationsFolder_AndAllowsAnEmptyCaption()
    {
        var conversation = Conversation.Start(Guid.NewGuid(), Tenant, Owner, Now).Value!;

        var message = conversation.PostPhoto(Owner, ".jpg", "  ", Now.AddMinutes(1)).Value!;

        message.Text.ShouldBe(string.Empty);
        ChatPhotoKeys.IsValid(message.PhotoKey).ShouldBeTrue();
        message.PhotoKey!.ShouldStartWith(conversation.Id.ToString("N") + "/");
        message.PhotoKey.ShouldEndWith(".jpg");
        conversation.LastMessageAt.ShouldBe(Now.AddMinutes(1));
    }

    [Fact]
    public void PostPhoto_IsRefused_ForStrangers_AndTooLongCaptions()
    {
        var conversation = Conversation.Start(Guid.NewGuid(), Tenant, Owner, Now).Value!;

        conversation.PostPhoto(Guid.NewGuid(), ".png", null, Now).IsSuccess.ShouldBeFalse();
        conversation.PostPhoto(Tenant, ".png", new string('x', MessageText.MaxLength + 1), Now).IsSuccess.ShouldBeFalse();
    }

    [Theory]
    [InlineData("../secret.png")]
    [InlineData("abc/def.png")]
    [InlineData(null)]
    [InlineData("0123456789abcdef0123456789abcdef/0123456789abcdef0123456789abcdef.gif")]
    public void ChatPhotoKeys_RejectAnythingButServerGeneratedKeys(string? key) =>
        ChatPhotoKeys.IsValid(key).ShouldBeFalse();
}
