using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222112854_AddDormFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "DormAllowedPurposes",
            table: "Listings",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "DormGenderPolicy",
            table: "Listings",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "DormPricePerBed",
            table: "Listings",
            type: "decimal(18,2)",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "DormTotalBeds",
            table: "Listings",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsDorm",
            table: "Listings",
            type: "bit",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "DormAllowedPurposes",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "DormGenderPolicy",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "DormPricePerBed",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "DormTotalBeds",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "IsDorm",
            table: "Listings");
    }
}
