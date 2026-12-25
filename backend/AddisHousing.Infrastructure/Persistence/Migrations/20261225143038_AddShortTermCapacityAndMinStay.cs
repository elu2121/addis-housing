using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261225143038_AddShortTermCapacityAndMinStay : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Capacity",
            table: "Listings",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "MinimumStayDays",
            table: "Listings",
            type: "int",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Capacity",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "MinimumStayDays",
            table: "Listings");
    }
}
