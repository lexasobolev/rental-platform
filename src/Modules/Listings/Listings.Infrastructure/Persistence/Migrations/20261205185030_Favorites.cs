using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RentalPlatform.Listings.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Favorites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Search indexes (ADR-002). Written as SQL because the columns belong to a complex type.
            migrationBuilder.Sql("""
                CREATE INDEX "IX_listings_search" ON listings.listings ("Status", "Island", "PriceMonthThb");
                CREATE INDEX "IX_listings_location" ON listings.listings ("Latitude", "Longitude");
                CREATE INDEX "IX_listings_published" ON listings.listings ("Status", "PublishedAt" DESC);
                """);

            migrationBuilder.CreateTable(
                name: "favorites",
                schema: "listings",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ListingId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_favorites", x => new { x.UserId, x.ListingId });
                    table.ForeignKey(
                        name: "FK_favorites_listings_ListingId",
                        column: x => x.ListingId,
                        principalSchema: "listings",
                        principalTable: "listings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_favorites_ListingId",
                schema: "listings",
                table: "favorites",
                column: "ListingId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP INDEX listings."IX_listings_search";
                DROP INDEX listings."IX_listings_location";
                DROP INDEX listings."IX_listings_published";
                """);

            migrationBuilder.DropTable(
                name: "favorites",
                schema: "listings");
        }
    }
}
