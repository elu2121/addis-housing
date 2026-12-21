using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221214834_AddListingAreaAndCheckerEdits : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "AreaSqm",
            table: "Listings",
            type: "decimal(18,2)",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<string>(
            name: "CorrectionReason",
            table: "ListingInspections",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "NewAreaSqm",
            table: "ListingInspections",
            type: "decimal(18,2)",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "NewAvailabilityConfirmed",
            table: "ListingInspections",
            type: "bit",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "OldAreaSqm",
            table: "ListingInspections",
            type: "decimal(18,2)",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "OldAvailabilityConfirmed",
            table: "ListingInspections",
            type: "bit",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AreaSqm",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "CorrectionReason",
            table: "ListingInspections");

        migrationBuilder.DropColumn(
            name: "NewAreaSqm",
            table: "ListingInspections");

        migrationBuilder.DropColumn(
            name: "NewAvailabilityConfirmed",
            table: "ListingInspections");

        migrationBuilder.DropColumn(
            name: "OldAreaSqm",
            table: "ListingInspections");

        migrationBuilder.DropColumn(
            name: "OldAvailabilityConfirmed",
            table: "ListingInspections");
    }
}
