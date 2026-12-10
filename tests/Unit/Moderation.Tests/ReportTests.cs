using RentalPlatform.Moderation.Domain;

namespace RentalPlatform.Moderation.Tests;

public class ReportTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void FromUser_OtherReason_NeedsComment()
    {
        Report.FromUser(Guid.NewGuid(), Guid.NewGuid(), ReportReason.Other, " ", Now).IsSuccess.ShouldBeFalse();
        Report.FromUser(Guid.NewGuid(), Guid.NewGuid(), ReportReason.Other, " fake photos ", Now).Value!.Comment.ShouldBe("fake photos");
    }

    [Fact]
    public void FromUser_RejectsAutomaticAndUnknownReasons()
    {
        Report.FromUser(Guid.NewGuid(), Guid.NewGuid(), ReportReason.AutomaticCheck, null, Now).IsSuccess.ShouldBeFalse();
        Report.FromUser(Guid.NewGuid(), Guid.NewGuid(), (ReportReason)99, null, Now).IsSuccess.ShouldBeFalse();
        Report.FromUser(Guid.NewGuid(), Guid.NewGuid(), ReportReason.Scam, new string('c', 1001), Now).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void FromRules_IsAutomaticAndListsFlags()
    {
        var report = Report.FromRules(Guid.NewGuid(), ["a", "b"], Now);

        report.ReporterId.ShouldBeNull();
        report.Reason.ShouldBe(ReportReason.AutomaticCheck);
        report.Comment.ShouldBe("a, b");
        report.Status.ShouldBe(ReportStatus.Open);
    }

    [Fact]
    public void Resolve_Hide_NeedsNote_AndClosesOnce()
    {
        var report = Report.FromUser(Guid.NewGuid(), Guid.NewGuid(), ReportReason.Scam, null, Now).Value!;
        var moderator = Guid.NewGuid();

        report.Resolve(moderator, ModerationAction.Hide, null, Now).IsSuccess.ShouldBeFalse();
        report.Resolve(moderator, ModerationAction.Hide, new string('n', 501), Now).IsSuccess.ShouldBeFalse();
        report.Resolve(moderator, ModerationAction.Hide, "confirmed scam", Now).IsSuccess.ShouldBeTrue();

        report.Status.ShouldBe(ReportStatus.Resolved);
        report.ResolvedBy.ShouldBe(moderator);
        report.Resolve(moderator, ModerationAction.Dismiss, null, Now).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Resolve_Dismiss_MarksDismissed()
    {
        var report = Report.FromUser(Guid.NewGuid(), Guid.NewGuid(), ReportReason.NotAvailable, null, Now).Value!;

        report.Resolve(Guid.NewGuid(), ModerationAction.Dismiss, null, Now).IsSuccess.ShouldBeTrue();

        report.Status.ShouldBe(ReportStatus.Dismissed);
        report.Action.ShouldBe(ModerationAction.Dismiss);
    }

    [Fact]
    public void AutomaticCheck_CannotBeDismissed_OnlyApprovedOrHidden()
    {
        var report = Report.FromRules(Guid.NewGuid(), ["Price far below the area average"], Now);

        report.Resolve(Guid.NewGuid(), ModerationAction.Dismiss, null, Now).IsSuccess.ShouldBeFalse();
        report.Status.ShouldBe(ReportStatus.Open);
        report.Resolve(Guid.NewGuid(), ModerationAction.Approve, null, Now).IsSuccess.ShouldBeTrue();
    }
}
