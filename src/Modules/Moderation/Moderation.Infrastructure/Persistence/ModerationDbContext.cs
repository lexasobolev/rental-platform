using Microsoft.EntityFrameworkCore;
using RentalPlatform.Moderation.Domain;

namespace RentalPlatform.Moderation.Infrastructure.Persistence;

public sealed class ModerationDbContext(DbContextOptions<ModerationDbContext> options) : DbContext(options)
{
    public const string Schema = "moderation";

    public DbSet<Report> Reports => Set<Report>();

    public DbSet<AdminAction> AdminActions => Set<AdminAction>();

    public DbSet<AdminNote> AdminNotes => Set<AdminNote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<Report>(b =>
        {
            b.ToTable("reports");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Reason).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Action).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Comment).HasMaxLength(Report.CommentMaxLength);
            b.Property(x => x.ModeratorNote).HasMaxLength(Report.NoteMaxLength);
            b.HasIndex(x => new { x.Status, x.CreatedAt });
            b.HasIndex(x => new { x.ListingId, x.Status });
        });
        modelBuilder.Entity<AdminAction>(b =>
        {
            b.ToTable("admin_actions");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.Subject).HasMaxLength(AdminAction.SubjectMaxLength);
            b.Property(x => x.Reason).HasMaxLength(AdminAction.ReasonMaxLength);
            b.HasIndex(x => x.At);
            b.HasIndex(x => x.TargetId);
        });
        modelBuilder.Entity<AdminNote>(b =>
        {
            b.ToTable("admin_notes");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Text).HasMaxLength(AdminNote.TextMaxLength);
            b.Property(x => x.Visibility).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(x => new { x.ListingId, x.CreatedAt });
        });
    }
}
