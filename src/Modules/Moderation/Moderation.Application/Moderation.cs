using RentalPlatform.Listings.Contracts;
using RentalPlatform.Messaging.Contracts;
using RentalPlatform.Moderation.Contracts;
using RentalPlatform.Moderation.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Moderation.Application;

public interface IReportRepository
{
    Task<Report?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<Report?> FindOpenAsync(Guid listingId, Guid reporterId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Report>> OpenForListingAsync(Guid listingId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Report>> ByStatusAsync(ReportStatus status, int take, CancellationToken cancellationToken);

    void Add(Report report);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed record SubmitReportRequest(ReportReason Reason, string? Comment);

public sealed record ResolveReportRequest(string? Note);

public sealed record ReportDto(
    Guid Id,
    Guid ListingId,
    string ListingTitle,
    bool IsAutomatic,
    ReportReason Reason,
    string? Comment,
    ReportStatus Status,
    ModerationAction? Action,
    string? ModeratorNote,
    DateTimeOffset CreatedAt);

public sealed class SubmitReportHandler(IReportRepository reports, IListingsModule listings, TimeProvider clock)
{
    /// <summary>Any signed-in user can report an active listing once; a repeat report returns the open one.</summary>
    public async Task<Result<Guid>> HandleAsync(Guid userId, Guid listingId, SubmitReportRequest request, CancellationToken ct)
    {
        var listing = await listings.GetSummaryAsync(listingId, ct);
        if (listing is null || !listing.IsActive)
        {
            return AppError.NotFound("Listing not found.");
        }

        if (listing.OwnerId == userId)
        {
            return AppError.Validation("You cannot report your own listing.");
        }

        var existing = await reports.FindOpenAsync(listingId, userId, ct);
        if (existing is not null)
        {
            return Result.Success(existing.Id);
        }

        var report = Report.FromUser(listingId, userId, request.Reason, request.Comment, clock.GetUtcNow());
        if (!report.IsSuccess)
        {
            return report.Error!;
        }

        reports.Add(report.Value!);
        await reports.SaveChangesAsync(ct);
        return Result.Success(report.Value!.Id);
    }
}

public sealed class ModerationQueueHandler(IReportRepository reports, IListingsModule listings)
{
    public const int MaxItems = 200;

    public async Task<IReadOnlyList<ReportDto>> HandleAsync(ReportStatus status, CancellationToken ct)
    {
        var items = await reports.ByStatusAsync(status, MaxItems, ct);
        var result = new List<ReportDto>(items.Count);
        foreach (var r in items)
        {
            var listing = await listings.GetSummaryAsync(r.ListingId, ct);
            result.Add(ToDto(r, listing?.Title ?? "Deleted listing"));
        }

        return result;
    }

    internal static ReportDto ToDto(Report r, string title) => new(
        r.Id, r.ListingId, title, r.ReporterId is null, r.Reason, r.Comment, r.Status, r.Action, r.ModeratorNote, r.CreatedAt);
}

public sealed class ResolveReportHandler(
    IReportRepository reports, IListingsModule listings, INotifications notifications, TimeProvider clock)
{
    /// <summary>
    /// Applies the moderator's decision to the listing and closes every open report about it,
    /// so the queue never shows a listing that was already handled.
    /// </summary>
    public async Task<Result<ReportDto>> HandleAsync(
        Guid moderatorId, Guid reportId, ModerationAction action, ResolveReportRequest request, CancellationToken ct)
    {
        var report = await reports.GetAsync(reportId, ct);
        if (report is null)
        {
            return AppError.NotFound("Report not found.");
        }

        var now = clock.GetUtcNow();
        var resolved = report.Resolve(moderatorId, action, request.Note, now);
        if (!resolved.IsSuccess)
        {
            return resolved.Error!;
        }

        var listing = await listings.GetSummaryAsync(report.ListingId, ct);
        var applied = action switch
        {
            ModerationAction.Hide => await listings.HideAsync(report.ListingId, report.ModeratorNote!, ct),
            ModerationAction.Approve => listing?.IsActive == true || await listings.ApproveAsync(report.ListingId, ct),
            _ => true,
        };
        if (!applied)
        {
            return AppError.Conflict("The listing cannot be changed in its current state.");
        }

        if (action != ModerationAction.Dismiss)
        {
            foreach (var other in await reports.OpenForListingAsync(report.ListingId, ct))
            {
                other.Resolve(moderatorId, action, request.Note, now);
            }
        }

        await reports.SaveChangesAsync(ct);

        if (listing is not null && action != ModerationAction.Dismiss)
        {
            var (subject, text) = action == ModerationAction.Hide
                ? ($"Your listing \"{listing.Title}\" was hidden", $"A moderator hid your listing. Reason: {report.ModeratorNote}")
                : ($"Your listing \"{listing.Title}\" is published", "A moderator reviewed your listing and published it.");
            await notifications.NotifyAsync(listing.OwnerId, subject, text, $"/listings/{listing.Id}", ct);
        }

        return Result.Success(ModerationQueueHandler.ToDto(report, listing?.Title ?? "Deleted listing"));
    }
}

/// <summary>Turns fraud-rule flags raised at publication into a report for the moderation queue.</summary>
public sealed class ListingFlaggedSubscriber(IReportRepository reports, TimeProvider clock) : IListingEventsSubscriber
{
    public async Task OnListingFlaggedAsync(ListingFlagged flagged, CancellationToken cancellationToken)
    {
        reports.Add(Report.FromRules(flagged.ListingId, flagged.Reasons, clock.GetUtcNow()));
        await reports.SaveChangesAsync(cancellationToken);
    }
}

public sealed class ModerationModule(IReportRepository reports) : IModerationModule
{
    public async Task<int> OpenReportCountAsync(Guid listingId, CancellationToken cancellationToken) =>
        (await reports.OpenForListingAsync(listingId, cancellationToken)).Count;
}
