using Microsoft.EntityFrameworkCore;
using RentalPlatform.Moderation.Application;
using RentalPlatform.Moderation.Domain;

namespace RentalPlatform.Moderation.Infrastructure.Persistence;

public sealed class AdminLog(ModerationDbContext db) : IAdminLog
{
    public void Add(AdminAction action) => db.AdminActions.Add(action);

    public async Task<IReadOnlyList<AdminAction>> RecentAsync(int take, CancellationToken cancellationToken) =>
        await db.AdminActions.AsNoTracking().OrderByDescending(a => a.At).Take(take).ToListAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
