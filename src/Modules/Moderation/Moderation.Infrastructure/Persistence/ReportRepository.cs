using Microsoft.EntityFrameworkCore;
using RentalPlatform.Moderation.Application;
using RentalPlatform.Moderation.Domain;

namespace RentalPlatform.Moderation.Infrastructure.Persistence;

public sealed class ReportRepository(ModerationDbContext db) : IReportRepository
{
    public Task<Report?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.Reports.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Report?> FindOpenAsync(Guid listingId, Guid reporterId, CancellationToken cancellationToken) =>
        db.Reports.FirstOrDefaultAsync(
            r => r.ListingId == listingId && r.ReporterId == reporterId && r.Status == ReportStatus.Open,
            cancellationToken);

    public async Task<IReadOnlyList<Report>> OpenForListingAsync(Guid listingId, CancellationToken cancellationToken) =>
        await db.Reports.Where(r => r.ListingId == listingId && r.Status == ReportStatus.Open).ToListAsync(cancellationToken);

    /// <summary>Oldest first for open reports (first come, first served), newest first otherwise.</summary>
    public async Task<IReadOnlyList<Report>> ByStatusAsync(ReportStatus status, int take, CancellationToken cancellationToken)
    {
        var query = db.Reports.AsNoTracking().Where(r => r.Status == status);
        query = status == ReportStatus.Open ? query.OrderBy(r => r.CreatedAt) : query.OrderByDescending(r => r.ResolvedAt);
        return await query.Take(take).ToListAsync(cancellationToken);
    }

    public void Add(Report report) => db.Reports.Add(report);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
