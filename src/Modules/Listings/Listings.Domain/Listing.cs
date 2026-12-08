using System.Linq.Expressions;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Listings.Domain;

/// <summary>A rental offer published by an owner. Prices are monthly, in Thai baht.</summary>
public sealed class Listing
{
    public const int MaxPhotos = 20;

    private readonly List<Photo> _photos = [];
    private readonly List<string> _fraudFlags = [];

    private Listing()
    {
    }

    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    public ListingDetails Details { get; private set; } = null!;

    public ListingStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? PublishedAt { get; private set; }

    /// <summary>Price before the latest reduction of a published listing; shown as "price reduced".</summary>
    public decimal? PreviousPriceMonthThb { get; private set; }

    /// <summary>Why a moderator hid the listing; shown to the owner.</summary>
    public string? HiddenReason { get; private set; }

    /// <summary>Set while the owner's account is banned: the listing is out of search until the ban is lifted.</summary>
    public DateTimeOffset? SuspendedAt { get; private set; }

    /// <summary>Removed by a moderator (soft delete): only moderators can still open it and restore it.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public string? DeletedReason { get; private set; }

    /// <summary>Visible in search, on maps and to every visitor.</summary>
    public bool IsPublic => Status == ListingStatus.Active && SuspendedAt is null && DeletedAt is null;

    /// <summary>The same rule as <see cref="IsPublic"/>, for database queries.</summary>
    public static readonly Expression<Func<Listing, bool>> Public =
        l => l.Status == ListingStatus.Active && l.SuspendedAt == null && l.DeletedAt == null;

    /// <summary>Automatic fraud signals found at publication (empty when none).</summary>
    public IReadOnlyList<string> FraudFlags => _fraudFlags;

    /// <summary>Photos in display order.</summary>
    public IReadOnlyList<Photo> Photos => _photos.OrderBy(p => p.SortOrder).ToList();

    public static Listing CreateDraft(Guid ownerId, ListingDetails details, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        OwnerId = ownerId,
        Details = details,
        Status = ListingStatus.Draft,
        CreatedAt = now,
        UpdatedAt = now,
    };

    public bool IsOwnedBy(Guid userId) => OwnerId == userId;

    public Result<Unit> Update(ListingDetails details, DateTimeOffset now)
    {
        if (Status is ListingStatus.Archived or ListingStatus.Hidden)
        {
            return AppError.Conflict($"A {Status.ToString().ToLowerInvariant()} listing cannot be edited.");
        }

        if (PublishedAt is not null)
        {
            var before = PreviousPriceMonthThb ?? Details.PriceMonthThb;
            PreviousPriceMonthThb = details.PriceMonthThb < before ? before : null;
        }

        Details = details;
        UpdatedAt = now;
        return Result.Ok();
    }

    /// <summary>
    /// Makes a draft visible. When fraud rules raised any flags the listing waits for a moderator instead.
    /// </summary>
    public Result<Unit> Publish(IReadOnlyCollection<string> fraudFlags, DateTimeOffset now)
    {
        if (Status != ListingStatus.Draft)
        {
            return AppError.Conflict("Only a draft can be published.");
        }

        if (_photos.Count == 0)
        {
            return AppError.Validation("Add at least one photo before publishing.");
        }

        _fraudFlags.Clear();
        _fraudFlags.AddRange(fraudFlags);
        Status = fraudFlags.Count == 0 ? ListingStatus.Active : ListingStatus.PendingReview;
        PublishedAt = now;
        UpdatedAt = now;
        return Result.Ok();
    }

    public Result<Unit> Pause(DateTimeOffset now) => Transition(ListingStatus.Active, ListingStatus.Paused, now);

    public Result<Unit> Resume(DateTimeOffset now) => Transition(ListingStatus.Paused, ListingStatus.Active, now);

    public Result<Unit> Archive(DateTimeOffset now)
    {
        if (Status is ListingStatus.Archived or ListingStatus.Hidden)
        {
            return AppError.Conflict($"A {Status.ToString().ToLowerInvariant()} listing cannot be archived.");
        }

        Status = ListingStatus.Archived;
        UpdatedAt = now;
        return Result.Ok();
    }

    /// <summary>Moderator action: removes the listing from search and tells the owner why.</summary>
    public Result<Unit> Hide(string reason, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return AppError.Validation("A reason is required to hide a listing.");
        }

        if (Status is ListingStatus.Archived)
        {
            return AppError.Conflict("An archived listing cannot be hidden.");
        }

        Status = ListingStatus.Hidden;
        HiddenReason = reason.Trim();
        UpdatedAt = now;
        return Result.Ok();
    }

    /// <summary>The owner was banned: hide the listing without touching its own status, so unbanning restores it as it was.</summary>
    public void Suspend(DateTimeOffset now)
    {
        SuspendedAt ??= now;
        UpdatedAt = now;
    }

    public void LiftSuspension(DateTimeOffset now)
    {
        SuspendedAt = null;
        UpdatedAt = now;
    }

    /// <summary>Moderator action: soft delete with a reason; <see cref="Restore"/> undoes it.</summary>
    public Result<Unit> Delete(string reason, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return AppError.Validation("A reason is required to delete a listing.");
        }

        if (DeletedAt is not null)
        {
            return AppError.Conflict("The listing is already deleted.");
        }

        DeletedAt = now;
        DeletedReason = reason.Trim();
        UpdatedAt = now;
        return Result.Ok();
    }

    public Result<Unit> Restore(DateTimeOffset now)
    {
        if (DeletedAt is null)
        {
            return AppError.Conflict("The listing is not deleted.");
        }

        DeletedAt = null;
        DeletedReason = null;
        UpdatedAt = now;
        return Result.Ok();
    }

    /// <summary>Moderator action: publishes a listing that waited for review or was hidden by mistake.</summary>
    public Result<Unit> Approve(DateTimeOffset now)
    {
        if (Status is not (ListingStatus.PendingReview or ListingStatus.Hidden))
        {
            return AppError.Conflict("Only listings waiting for review or hidden can be approved.");
        }

        Status = ListingStatus.Active;
        HiddenReason = null;
        _fraudFlags.Clear();
        UpdatedAt = now;
        return Result.Ok();
    }

    public Result<Photo> AddPhoto(string storageKey, string contentType, long sizeBytes, string sha256, DateTimeOffset now)
    {
        if (Status is ListingStatus.Archived or ListingStatus.Hidden)
        {
            return AppError.Conflict("Photos cannot be added to this listing.");
        }

        if (_photos.Count >= MaxPhotos)
        {
            return AppError.Validation($"A listing can have at most {MaxPhotos} photos.");
        }

        var photo = new Photo(Guid.NewGuid(), Id, storageKey, contentType, sizeBytes, sha256, NextSortOrder());
        _photos.Add(photo);
        UpdatedAt = now;
        return Result.Success(photo);
    }

    public Result<Photo> RemovePhoto(Guid photoId, DateTimeOffset now)
    {
        var photo = _photos.Find(p => p.Id == photoId);
        if (photo is null)
        {
            return AppError.NotFound("Photo not found.");
        }

        _photos.Remove(photo);
        UpdatedAt = now;
        return Result.Success(photo);
    }

    /// <summary>Sets the display order; <paramref name="photoIds"/> must list every photo exactly once.</summary>
    public Result<Unit> ReorderPhotos(IReadOnlyList<Guid> photoIds, DateTimeOffset now)
    {
        if (photoIds.Count != _photos.Count || photoIds.Distinct().Count() != photoIds.Count
            || !photoIds.All(id => _photos.Exists(p => p.Id == id)))
        {
            return AppError.Validation("The new order must contain every photo of the listing exactly once.");
        }

        for (var i = 0; i < photoIds.Count; i++)
        {
            _photos.Find(p => p.Id == photoIds[i])!.SortOrder = i;
        }

        UpdatedAt = now;
        return Result.Ok();
    }

    private Result<Unit> Transition(ListingStatus from, ListingStatus to, DateTimeOffset now)
    {
        if (Status != from)
        {
            return AppError.Conflict($"Only a {from.ToString().ToLowerInvariant()} listing can become {to.ToString().ToLowerInvariant()}.");
        }

        Status = to;
        UpdatedAt = now;
        return Result.Ok();
    }

    private int NextSortOrder() => _photos.Count == 0 ? 0 : _photos.Max(p => p.SortOrder) + 1;
}
