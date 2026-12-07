using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RentalPlatform.Listings.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ListingTerms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "AvailableFrom",
                schema: "listings",
                table: "listings",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ElectricityIncluded",
                schema: "listings",
                table: "listings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "ElectricityRateThb",
                schema: "listings",
                table: "listings",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Furnished",
                schema: "listings",
                table: "listings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "InternetIncluded",
                schema: "listings",
                table: "listings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PetPolicy",
                schema: "listings",
                table: "listings",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "PreviousPriceMonthThb",
                schema: "listings",
                table: "listings",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "WaterIncluded",
                schema: "listings",
                table: "listings",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AvailableFrom",
                schema: "listings",
                table: "listings");

            migrationBuilder.DropColumn(
                name: "ElectricityIncluded",
                schema: "listings",
                table: "listings");

            migrationBuilder.DropColumn(
                name: "ElectricityRateThb",
                schema: "listings",
                table: "listings");

            migrationBuilder.DropColumn(
                name: "Furnished",
                schema: "listings",
                table: "listings");

            migrationBuilder.DropColumn(
                name: "InternetIncluded",
                schema: "listings",
                table: "listings");

            migrationBuilder.DropColumn(
                name: "PetPolicy",
                schema: "listings",
                table: "listings");

            migrationBuilder.DropColumn(
                name: "PreviousPriceMonthThb",
                schema: "listings",
                table: "listings");

            migrationBuilder.DropColumn(
                name: "WaterIncluded",
                schema: "listings",
                table: "listings");
        }
    }
}
