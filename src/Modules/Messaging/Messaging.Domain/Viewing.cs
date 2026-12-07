using RentalPlatform.SharedKernel;

namespace RentalPlatform.Messaging.Domain;

public enum ViewingStatus
{
    Pending,
    Confirmed,
    Declined,
    Cancelled,
}

/// <summary>A tenant's request to see a property at a given time; the owner confirms or declines it.</summary>
public sealed class Viewing
{
    public const int NoteMaxLength = 500;
    public static readonly TimeSpan MinLeadTime = TimeSpan.FromHours(1);
    public static readonly TimeSpan MaxLeadTime = TimeSpan.FromDays(90);

    private Viewing()
    {
    }

    public Guid Id { get; private set; }

    public Guid ListingId { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid OwnerId { get; private set; }

    public DateTimeOffset ProposedAt { get; private set; }

    public string? Note { get; private set; }

    public ViewingStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public static Result<Viewing> Request(
        Guid listingId, Guid tenantId, Guid ownerId, DateTimeOffset proposedAt, string? note, DateTimeOffset now)
    {
        if (tenantId == ownerId)
        {
            return AppError.Validation("You cannot request a viewing of your own listing.");
        }

        if (proposedAt < now + MinLeadTime || proposedAt > now + MaxLeadTime)
        {
            return AppError.Validation("Pick a time between 1 hour and 90 days from now.");
        }

        var cleanNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (cleanNote?.Length > NoteMaxLength)
        {
            return AppError.Validation($"The note must be at most {NoteMaxLength} characters.");
        }

        return Result.Success(new Viewing
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            TenantId = tenantId,
            OwnerId = ownerId,
            ProposedAt = proposedAt.ToUniversalTime(),
            Note = cleanNote,
            Status = ViewingStatus.Pending,
            CreatedAt = now,
        });
    }

    public Result<Unit> Confirm(Guid userId, DateTimeOffset now) => Decide(userId, ViewingStatus.Confirmed, now);

    public Result<Unit> Decline(Guid userId, DateTimeOffset now) => Decide(userId, ViewingStatus.Declined, now);

    /// <summary>
    /// The tenant withdraws a pending or confirmed request; the owner can call off a viewing they confirmed
    /// (a pending one they decline instead).
    /// </summary>
    public Result<Unit> Cancel(Guid userId, DateTimeOffset now)
    {
        if (!IsParticipant(userId))
        {
            return AppError.NotFound("Viewing not found.");
        }

        var allowed = userId == TenantId
            ? Status is ViewingStatus.Pending or ViewingStatus.Confirmed
            : Status is ViewingStatus.Confirmed;
        if (!allowed)
        {
            return AppError.Conflict("This viewing can no longer be cancelled.");
        }

        Status = ViewingStatus.Cancelled;
        DecidedAt = now;
        return Result.Ok();
    }

    public bool IsParticipant(Guid userId) => userId == TenantId || userId == OwnerId;

    private Result<Unit> Decide(Guid userId, ViewingStatus decision, DateTimeOffset now)
    {
        if (userId != OwnerId)
        {
            return AppError.NotFound("Viewing not found.");
        }

        if (Status != ViewingStatus.Pending)
        {
            return AppError.Conflict("Only a pending viewing can be confirmed or declined.");
        }

        Status = decision;
        DecidedAt = now;
        return Result.Ok();
    }
}
