using Microsoft.EntityFrameworkCore;
using RentalPlatform.Moderation.Application;
using RentalPlatform.Moderation.Domain;

namespace RentalPlatform.Moderation.Infrastructure.Persistence;

public sealed class AdminNotes(ModerationDbContext db) : IAdminNotes
{
    public Task<AdminNote?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.AdminNotes.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    public async Task<IReadOnlyList<AdminNote>> ForListingAsync(Guid listingId, CancellationToken cancellationToken) =>
        await db.AdminNotes.AsNoTracking().Where(n => n.ListingId == listingId).OrderByDescending(n => n.CreatedAt).ToListAsync(cancellationToken);

    public void Add(AdminNote note) => db.AdminNotes.Add(note);

    public void Remove(AdminNote note) => db.AdminNotes.Remove(note);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
