using RentalPlatform.SharedKernel;

namespace RentalPlatform.Moderation.Domain;

/// <summary>Who can read a moderator's note on a listing.</summary>
public enum NoteVisibility
{
    /// <summary>Moderators only, e.g. "checked the documents", "possible duplicate".</summary>
    Internal,

    /// <summary>Moderators and the listing's owner, e.g. "please remove the phone number from the description".</summary>
    Owner,

    /// <summary>Everyone, shown on the listing page, e.g. "Verified by a moderator".</summary>
    Public,
}

/// <summary>A moderator's comment on a listing.</summary>
public sealed class AdminNote
{
    public const int TextMaxLength = 1000;

    private AdminNote()
    {
    }

    public Guid Id { get; private set; }

    public Guid ListingId { get; private set; }

    public Guid AuthorId { get; private set; }

    public string Text { get; private set; } = string.Empty;

    public NoteVisibility Visibility { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Result<AdminNote> Write(Guid listingId, Guid authorId, string? text, NoteVisibility visibility, DateTimeOffset now)
    {
        var clean = text?.Trim() ?? string.Empty;
        if (clean.Length is 0 or > TextMaxLength)
        {
            return AppError.Validation($"A note must be 1–{TextMaxLength} characters.");
        }

        if (!Enum.IsDefined(visibility))
        {
            return AppError.Validation("Unknown visibility.");
        }

        return Result.Success(new AdminNote
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            AuthorId = authorId,
            Text = clean,
            Visibility = visibility,
            CreatedAt = now,
        });
    }

    /// <summary>Moderators read everything; the owner reads Owner and Public notes; everyone else only Public ones.</summary>
    public bool IsVisibleTo(bool isModerator, bool isOwner) =>
        isModerator || Visibility == NoteVisibility.Public || (isOwner && Visibility == NoteVisibility.Owner);
}
