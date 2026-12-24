using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261224012157_AddBathroomsAndPriceEditing : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Bathrooms",
            table: "Listings",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "PendingPriceEtb",
            table: "Listings",
            type: "decimal(18,2)",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "PriceChangeCount",
            table: "Listings",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "PriceUpdatedAtUtc",
            table: "Listings",
            type: "datetime2",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Bathrooms",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "PendingPriceEtb",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "PriceChangeCount",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "PriceUpdatedAtUtc",
            table: "Listings");
    }
}
