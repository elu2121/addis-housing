using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261224112041_AddLandAndBuildingArea : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "BuildingAreaSqm",
            table: "Listings",
            type: "decimal(18,2)",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "LandAreaSqm",
            table: "Listings",
            type: "decimal(18,2)",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "BuildingAreaSqm",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "LandAreaSqm",
            table: "Listings");
    }
}
