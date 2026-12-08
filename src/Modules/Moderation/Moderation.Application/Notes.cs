using RentalPlatform.Identity.Contracts;
using RentalPlatform.Listings.Contracts;
using RentalPlatform.Messaging.Contracts;
using RentalPlatform.Moderation.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Moderation.Application;

public interface IAdminNotes
{
    Task<AdminNote?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminNote>> ForListingAsync(Guid listingId, CancellationToken cancellationToken);

    void Add(AdminNote note);

    void Remove(AdminNote note);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed record WriteNoteRequest(string? Text, NoteVisibility Visibility);

/// <summary>A note as the reader may see it: the author's name only for moderators.</summary>
public sealed record AdminNoteDto(Guid Id, Guid ListingId, string Text, NoteVisibility Visibility, string AuthorName, DateTimeOffset CreatedAt);

public sealed class ListingNotesHandler(IAdminNotes notes, IListingsModule listings, IUserDirectory users)
{
    /// <summary>Notes the caller may read, newest first. Unknown listings simply have none.</summary>
    public async Task<IReadOnlyList<AdminNoteDto>> HandleAsync(Guid listingId, Guid? userId, bool isModerator, CancellationToken ct)
    {
        var listing = await listings.GetSummaryAsync(listingId, ct);
        if (listing is null)
        {
            return [];
        }

        var isOwner = userId == listing.OwnerId;
        var visible = (await notes.ForListingAsync(listingId, ct)).Where(n => n.IsVisibleTo(isModerator, isOwner)).ToList();
        var names = isModerator
            ? await users.GetDisplayNamesAsync(visible.Select(n => n.AuthorId).Distinct().ToList(), ct)
            : new Dictionary<Guid, string>();
        return visible
            .Select(n => new AdminNoteDto(n.Id, n.ListingId, n.Text, n.Visibility, names.GetValueOrDefault(n.AuthorId, "Moderator"), n.CreatedAt))
            .ToList();
    }
}

public sealed class AddNoteHandler(
    IAdminNotes notes, IListingsModule listings, IUserDirectory users, INotifications notifications, IAdminLog log, TimeProvider clock)
{
    /// <summary>Adds a note; the owner is notified when they can read it.</summary>
    public async Task<Result<AdminNoteDto>> HandleAsync(Guid moderatorId, Guid listingId, WriteNoteRequest request, CancellationToken ct)
    {
        var listing = await listings.GetSummaryAsync(listingId, ct);
        if (listing is null)
        {
            return AppError.NotFound("Listing not found.");
        }

        var now = clock.GetUtcNow();
        var note = AdminNote.Write(listingId, moderatorId, request.Text, request.Visibility, now);
        if (!note.IsSuccess)
        {
            return note.Error!;
        }

        notes.Add(note.Value!);
        await notes.SaveChangesAsync(ct);
        log.Add(AdminAction.Record(moderatorId, AdminActionKind.AddNote, listingId, listing.Title, $"{request.Visibility}: {note.Value!.Text}", now));
        await log.SaveChangesAsync(ct);

        if (note.Value!.Visibility != NoteVisibility.Internal)
        {
            await notifications.NotifyAsync(
                listing.OwnerId, $"A moderator left a note on \"{listing.Title}\"", note.Value.Text, $"/listings/{listingId}", ct);
        }

        var name = (await users.GetDisplayNamesAsync([moderatorId], ct)).GetValueOrDefault(moderatorId, "Moderator");
        var n = note.Value;
        return Result.Success(new AdminNoteDto(n.Id, n.ListingId, n.Text, n.Visibility, name, n.CreatedAt));
    }
}

public sealed class DeleteNoteHandler(IAdminNotes notes, IListingsModule listings, IAdminLog log, TimeProvider clock)
{
    public async Task<Result<Unit>> HandleAsync(Guid moderatorId, Guid noteId, CancellationToken ct)
    {
        var note = await notes.GetAsync(noteId, ct);
        if (note is null)
        {
            return AppError.NotFound("Note not found.");
        }

        notes.Remove(note);
        await notes.SaveChangesAsync(ct);
        var title = (await listings.GetSummaryAsync(note.ListingId, ct))?.Title ?? "Removed listing";
        log.Add(AdminAction.Record(moderatorId, AdminActionKind.DeleteNote, note.ListingId, title, note.Text, clock.GetUtcNow()));
        await log.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
