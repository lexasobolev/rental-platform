using Microsoft.EntityFrameworkCore;
using RentalPlatform.Messaging.Application;
using RentalPlatform.Messaging.Domain;

namespace RentalPlatform.Messaging.Infrastructure.Persistence;

public sealed class ConversationRepository(MessagingDbContext db) : IConversationRepository
{
    public Task<Conversation?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.Conversations.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Conversation?> FindAsync(Guid listingId, Guid tenantId, CancellationToken cancellationToken) =>
        db.Conversations.FirstOrDefaultAsync(c => c.ListingId == listingId && c.TenantId == tenantId, cancellationToken);

    public void Add(Conversation conversation) => db.Conversations.Add(conversation);

    public void Add(Message message) => db.Messages.Add(message);

    public async Task<IReadOnlyList<string>> RecentTextsAsync(Guid senderId, DateTimeOffset since, CancellationToken cancellationToken) =>
        await db.Messages.AsNoTracking()
            .Where(m => m.SenderId == senderId && m.SentAt >= since)
            .Select(m => m.Text)
            .ToListAsync(cancellationToken);

    public Task<int> MarkReadAsync(Guid conversationId, Guid readerId, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.Messages
            .Where(m => m.ConversationId == conversationId && m.SenderId != readerId && m.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.ReadAt, (DateTimeOffset?)now), cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}

public sealed class ViewingRepository(MessagingDbContext db) : IViewingRepository
{
    public Task<Viewing?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.Viewings.FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    public void Add(Viewing viewing) => db.Viewings.Add(viewing);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}

public sealed class MessagingQueries(MessagingDbContext db) : IMessagingQueries, IViewingQueries
{
    public async Task<IReadOnlyList<ConversationRow>> ConversationsAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Conversations.AsNoTracking()
            .Where(c => c.TenantId == userId || c.OwnerId == userId)
            .OrderByDescending(c => c.LastMessageAt)
            .Select(c => new ConversationRow(
                c.Id,
                c.ListingId,
                c.TenantId,
                c.OwnerId,
                db.Messages.Where(m => m.ConversationId == c.Id).OrderByDescending(m => m.SentAt)
                    .Select(m => m.PhotoKey == null ? m.Text : m.Text == string.Empty ? "📷 Photo" : "📷 " + m.Text).FirstOrDefault(),
                c.LastMessageAt,
                db.Messages.Count(m => m.ConversationId == c.Id && m.SenderId != userId && m.ReadAt == null)))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MessageDto>> MessagesAsync(
        Guid conversationId, DateTimeOffset? before, int take, CancellationToken cancellationToken)
    {
        var query = db.Messages.AsNoTracking().Where(m => m.ConversationId == conversationId);
        if (before is { } cursor)
        {
            query = query.Where(m => m.SentAt < cursor);
        }

        return await query
            .OrderByDescending(m => m.SentAt)
            .Take(take)
            .Select(m => new MessageDto(m.Id, m.ConversationId, m.SenderId, m.Text, m.SentAt, m.ReadAt, ChatPhotoUrls.For(m.PhotoKey)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ViewingDto>> MineAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Viewings.AsNoTracking()
            .Where(v => v.TenantId == userId || v.OwnerId == userId)
            .OrderBy(v => v.ProposedAt)
            .Select(v => new ViewingDto(v.Id, v.ListingId, v.TenantId, v.OwnerId, v.ProposedAt, v.Note, v.Status, string.Empty, string.Empty, null))
            .ToListAsync(cancellationToken);
}
