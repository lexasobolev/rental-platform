using Microsoft.EntityFrameworkCore;
using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Infrastructure;

public sealed class ListingsDbContext(DbContextOptions<ListingsDbContext> options) : DbContext(options)
{
    public DbSet<Listing> Listings => Set<Listing>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("listings");
        modelBuilder.Entity<Listing>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Title).HasMaxLength(120).IsRequired();
            b.Property(x => x.PriceMonthThb).HasPrecision(12, 2);
            b.Property(x => x.DepositThb).HasPrecision(12, 2);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        });
    }
}
