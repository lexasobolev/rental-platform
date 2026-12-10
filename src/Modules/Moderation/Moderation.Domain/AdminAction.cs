using RentalPlatform.SharedKernel;

namespace RentalPlatform.Moderation.Domain;

public enum AdminActionKind
{
    BanUser,
    UnbanUser,
    DeleteListing,
    RestoreListing,
    AddNote,
    DeleteNote,
}

/// <summary>An entry in the moderators' action log: who did what to which user or listing, and why.</summary>
public sealed class AdminAction
{
    public const int ReasonMaxLength = 500;
    public const int SubjectMaxLength = 200;

    private AdminAction()
    {
    }

    public Guid Id { get; private set; }

    public Guid ActorId { get; private set; }

    public AdminActionKind Kind { get; private set; }

    /// <summary>The user or listing acted on.</summary>
    public Guid TargetId { get; private set; }

    /// <summary>Human-readable target at the time of the action (email or listing title), so the log stays readable later.</summary>
    public string Subject { get; private set; } = string.Empty;

    public string? Reason { get; private set; }

    public DateTimeOffset At { get; private set; }

    public static AdminAction Record(Guid actorId, AdminActionKind kind, Guid targetId, string subject, string? reason, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        ActorId = actorId,
        Kind = kind,
        TargetId = targetId,
        Subject = Shorten(subject, SubjectMaxLength),
        Reason = string.IsNullOrWhiteSpace(reason) ? null : Shorten(reason.Trim(), ReasonMaxLength),
        At = now,
    };

    /// <summary>The log keeps an excerpt of long texts (e.g. a 1000-character note) so recording never fails.</summary>
    private static string Shorten(string text, int max) => text.Length <= max ? text : string.Concat(text.AsSpan(0, max - 1), "…");

    /// <summary>Bans and deletions must say why (1–500 characters); the reason is shown in the log and to the affected user.</summary>
    public static Result<string> RequireReason(string? reason)
    {
        var clean = reason?.Trim() ?? string.Empty;
        return clean.Length is 0 or > ReasonMaxLength
            ? AppError.Validation($"Please give a reason (1–{ReasonMaxLength} characters).")
            : Result.Success(clean);
    }
}
