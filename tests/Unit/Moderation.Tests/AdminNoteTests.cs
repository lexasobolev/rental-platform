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
