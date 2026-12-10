using RentalPlatform.Moderation.Domain;

namespace RentalPlatform.Moderation.Tests;

public class AdminNoteTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(NoteVisibility.Internal, false, false, false)]
    [InlineData(NoteVisibility.Internal, false, true, false)]
    [InlineData(NoteVisibility.Internal, true, false, true)]
    [InlineData(NoteVisibility.Owner, false, false, false)]
    [InlineData(NoteVisibility.Owner, false, true, true)]
    [InlineData(NoteVisibility.Public, false, false, true)]
    public void Visibility_DependsOnTheReader(NoteVisibility visibility, bool isModerator, bool isOwner, bool visible) =>
        AdminNote.Write(Guid.NewGuid(), Guid.NewGuid(), "note", visibility, Now).Value!.IsVisibleTo(isModerator, isOwner).ShouldBe(visible);

    [Fact]
    public void Write_RejectsEmptyTooLongAndUnknownVisibility()
    {
        AdminNote.Write(Guid.NewGuid(), Guid.NewGuid(), "  ", NoteVisibility.Public, Now).IsSuccess.ShouldBeFalse();
        AdminNote.Write(Guid.NewGuid(), Guid.NewGuid(), new string('x', AdminNote.TextMaxLength + 1), NoteVisibility.Public, Now).IsSuccess.ShouldBeFalse();
        AdminNote.Write(Guid.NewGuid(), Guid.NewGuid(), "x", (NoteVisibility)42, Now).IsSuccess.ShouldBeFalse();
    }
}

public class AdminActionTests
{
    [Fact]
    public void LongTexts_AreShortened_SoTheLogEntryAlwaysFits()
    {
        var action = AdminAction.Record(
            Guid.NewGuid(), AdminActionKind.AddNote, Guid.NewGuid(), new string('t', 300), new string('r', 1200), DateTimeOffset.UnixEpoch);

        action.Reason!.Length.ShouldBe(AdminAction.ReasonMaxLength);
        action.Reason.ShouldEndWith("…");
        action.Subject.Length.ShouldBe(AdminAction.SubjectMaxLength);
    }
}
