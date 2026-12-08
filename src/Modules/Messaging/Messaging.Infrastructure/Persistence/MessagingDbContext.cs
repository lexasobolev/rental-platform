using Microsoft.EntityFrameworkCore;
using RentalPlatform.Messaging.Domain;

namespace RentalPlatform.Messaging.Infrastructure.Persistence;

public sealed class MessagingDbContext(DbContextOptions<MessagingDbContext> options) : DbContext(options)
{
    public const string Schema = "messaging";

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<Message> Messages => Set<Message>();

    public DbSet<Viewing> Viewings => Set<Viewing>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Conversation>(b =>
        {
            b.ToTable("conversations");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.HasIndex(x => new { x.ListingId, x.TenantId }).IsUnique();
            b.HasIndex(x => x.OwnerId);
        });

        modelBuilder.Entity<Message>(b =>
        {
            b.ToTable("messages");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Text).HasMaxLength(MessageText.MaxLength);
            b.Property(x => x.PhotoKey).HasMaxLength(80);
            b.HasOne<Conversation>().WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.ConversationId, x.SentAt });
            b.HasIndex(x => new { x.SenderId, x.SentAt });
        });

        modelBuilder.Entity<Viewing>(b =>
        {
            b.ToTable("viewings");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Note).HasMaxLength(Viewing.NoteMaxLength);
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.OwnerId);
        });
    }
}
