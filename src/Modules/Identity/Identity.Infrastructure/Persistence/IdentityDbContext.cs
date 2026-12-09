using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace RentalPlatform.Identity.Infrastructure.Persistence;

/// <summary>Identity tables live in their own schema, like every module.</summary>
public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public const string Schema = "identity";

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(Schema);
        builder.Entity<AppUser>(b =>
        {
            b.Property(x => x.DisplayName).HasMaxLength(50);
            b.Property(x => x.BanReason).HasMaxLength(500);
            b.Property(x => x.PreferredLanguage).HasMaxLength(5).IsRequired();
            b.Property(x => x.InterfaceStyle).HasMaxLength(10).IsRequired().HasDefaultValue(Domain.InterfaceStyles.Lagoon);
            b.Property(x => x.LineUserId).HasMaxLength(64);
        });
    }
}
