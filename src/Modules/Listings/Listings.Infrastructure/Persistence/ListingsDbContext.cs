using Microsoft.EntityFrameworkCore;
using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Infrastructure.Persistence;

public sealed class ListingsDbContext(DbContextOptions<ListingsDbContext> options) : DbContext(options)
{
    public const string Schema = "listings";

    public DbSet<Listing> Listings => Set<Listing>();

    public DbSet<Photo> Photos => Set<Photo>();

    public DbSet<Favorite> Favorites => Set<Favorite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Listing>(b =>
        {
            b.ToTable("listings");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.HiddenReason).HasMaxLength(500);
            b.Property(x => x.DeletedReason).HasMaxLength(500);
            b.PrimitiveCollection(x => x.FraudFlags)
                .HasField("_fraudFlags")
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            // The value object is flattened into the listings table.
            b.ComplexProperty(x => x.Details, d =>
            {
                d.Property(p => p.Title).HasColumnName("Title").HasMaxLength(ListingDetails.TitleMaxLength);
                d.Property(p => p.Description).HasColumnName("Description").HasMaxLength(ListingDetails.DescriptionMaxLength);
                d.Property(p => p.PropertyType).HasColumnName("PropertyType").HasConversion<string>().HasMaxLength(20);
                d.Property(p => p.PriceMonthThb).HasColumnName("PriceMonthThb").HasPrecision(12, 2);
                d.Property(p => p.DepositThb).HasColumnName("DepositThb").HasPrecision(12, 2);
                d.Property(p => p.MinStayMonths).HasColumnName("MinStayMonths");
                d.Property(p => p.Bedrooms).HasColumnName("Bedrooms");
                d.Property(p => p.Bathrooms).HasColumnName("Bathrooms");
                d.Property(p => p.AreaM2).HasColumnName("AreaM2");
                d.Property(p => p.Amenities).HasColumnName("Amenities");
                d.Property(p => p.WifiSpeedMbps).HasColumnName("WifiSpeedMbps");
                d.Property(p => p.Island).HasColumnName("Island").HasConversion<string>().HasMaxLength(20);
                d.Property(p => p.Latitude).HasColumnName("Latitude");
                d.Property(p => p.Longitude).HasColumnName("Longitude");
                d.Property(p => p.PetPolicy).HasColumnName("PetPolicy").HasConversion<string>().HasMaxLength(20);
                d.Property(p => p.Furnished).HasColumnName("Furnished");
                d.Property(p => p.AvailableFrom).HasColumnName("AvailableFrom");
                d.Property(p => p.ElectricityIncluded).HasColumnName("ElectricityIncluded");
                d.Property(p => p.ElectricityRateThb).HasColumnName("ElectricityRateThb").HasPrecision(6, 2);
                d.Property(p => p.WaterIncluded).HasColumnName("WaterIncluded");
                d.Property(p => p.InternetIncluded).HasColumnName("InternetIncluded");
            });
            b.Property(x => x.PreviousPriceMonthThb).HasPrecision(12, 2);

            b.HasMany(x => x.Photos).WithOne().HasForeignKey(p => p.ListingId).OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Photos).HasField("_photos").UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasIndex(x => x.OwnerId);
        });

        modelBuilder.Entity<Photo>(b =>
        {
            b.ToTable("photos");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.StorageKey).HasMaxLength(200);
            b.Property(x => x.ContentType).HasMaxLength(50);
            b.Property(x => x.Sha256).HasMaxLength(64);
            b.HasIndex(x => x.Sha256);
        });

        modelBuilder.Entity<Favorite>(b =>
        {
            b.ToTable("favorites");
            b.HasKey(x => new { x.UserId, x.ListingId });
            b.HasOne<Listing>().WithMany().HasForeignKey(x => x.ListingId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
