using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RentalPlatform.Messaging.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChatPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhotoKey",
                schema: "messaging",
                table: "messages",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhotoKey",
                schema: "messaging",
                table: "messages");
        }
    }
}
