using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMarket.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPricingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "OriginalPrice_Amount",
                table: "Listings",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginalPrice_Currency",
                table: "Listings",
                type: "TEXT",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PurchasedOn",
                table: "Listings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SoldAt",
                table: "Listings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "SoldPrice_Amount",
                table: "Listings",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SoldPrice_Currency",
                table: "Listings",
                type: "TEXT",
                maxLength: 3,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OriginalPrice_Amount",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "OriginalPrice_Currency",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "PurchasedOn",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "SoldAt",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "SoldPrice_Amount",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "SoldPrice_Currency",
                table: "Listings");
        }
    }
}
