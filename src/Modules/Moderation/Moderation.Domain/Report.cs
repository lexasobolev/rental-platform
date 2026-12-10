using RentalPlatform.SharedKernel;

namespace RentalPlatform.Moderation.Domain;

public enum ReportReason
{
    Scam,
    WrongInformation,
    NotAvailable,
    Offensive,
    Other,

    /// <summary>Raised by fraud rules at publication, not by a user.</summary>
    AutomaticCheck,
}

public enum ReportStatus
{
    Open,
    Resolved,
    Dismissed,
}

public enum ModerationAction
{
    /// <summary>Remove the listing from the site and tell the owner why.</summary>
    Hide,

    /// <summary>The listing is fine: publish it (if it waited for review) and close the report.</summary>
    Approve,

    /// <summary>Close the report without touching the listing.</summary>
    Dismiss,
}

/// <summary>A complaint about a listing, from a user or from automatic fraud rules, handled by a moderator.</summary>
public sealed class Report
{
    public const int CommentMaxLength = 1000;
    public const int NoteMaxLength = 500;

    private Report()
    {
    }

    public Guid Id { get; private set; }

    public Guid ListingId { get; private set; }

    /// <summary>Null for automatic reports.</summary>
    public Guid? ReporterId { get; private set; }

    public ReportReason Reason { get; private set; }

    public string? Comment { get; private set; }

    public ReportStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid? ResolvedBy { get; private set; }

    public ModerationAction? Action { get; private set; }

    public string? ModeratorNote { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }

    public static Result<Report> FromUser(Guid listingId, Guid reporterId, ReportReason reason, string? comment, DateTimeOffset now)
    {
        if (!Enum.IsDefined(reason) || reason == ReportReason.AutomaticCheck)
        {
            return AppError.Validation("Unknown report reason.");
        }

        var clean = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (reason == ReportReason.Other && clean is null)
        {
            return AppError.Validation("Please describe the problem.");
        }

        if (clean?.Length > CommentMaxLength)
        {
            return AppError.Validation($"The comment must be at most {CommentMaxLength} characters.");
        }

        return Result.Success(new Report
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            ReporterId = reporterId,
            Reason = reason,
            Comment = clean,
            Status = ReportStatus.Open,
            CreatedAt = now,
        });
    }

    public static Report FromRules(Guid listingId, IReadOnlyCollection<string> flags, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        ListingId = listingId,
        Reason = ReportReason.AutomaticCheck,
        Comment = string.Join(", ", flags),
        Status = ReportStatus.Open,
        CreatedAt = now,
    };

    public Result<Unit> Resolve(Guid moderatorId, ModerationAction action, string? note, DateTimeOffset now)
    {
        if (Status != ReportStatus.Open)
        {
            return AppError.Conflict("This report is already closed.");
        }

        // Dismissing an automatic check would leave the listing waiting for review with no open report: nobody would see it again.
        if (action == ModerationAction.Dismiss && Reason == ReportReason.AutomaticCheck)
        {
            return AppError.Validation("An automatic check must be approved or hidden, not dismissed.");
        }

        var clean = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (action == ModerationAction.Hide && clean is null)
        {
            return AppError.Validation("Hiding a listing needs a note for the owner.");
        }

        if (clean?.Length > NoteMaxLength)
        {
            return AppError.Validation($"The note must be at most {NoteMaxLength} characters.");
        }

        Status = action == ModerationAction.Dismiss ? ReportStatus.Dismissed : ReportStatus.Resolved;
        Action = action;
        ModeratorNote = clean;
        ResolvedBy = moderatorId;
        ResolvedAt = now;
        return Result.Ok();
    }
}
