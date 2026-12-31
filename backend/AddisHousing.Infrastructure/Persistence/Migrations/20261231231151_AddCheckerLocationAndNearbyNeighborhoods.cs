using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261231231151_AddCheckerLocationAndNearbyNeighborhoods : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "NeighborhoodId",
            table: "Users",
            type: "int",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "NearbyNeighborhoods",
            columns: table => new
            {
                NeighborhoodId = table.Column<int>(type: "int", nullable: false),
                NearbyNeighborhoodId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_NearbyNeighborhoods", x => new { x.NeighborhoodId, x.NearbyNeighborhoodId });
                table.ForeignKey(
                    name: "FK_NearbyNeighborhoods_Neighborhoods_NearbyNeighborhoodId",
                    column: x => x.NearbyNeighborhoodId,
                    principalTable: "Neighborhoods",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_NearbyNeighborhoods_Neighborhoods_NeighborhoodId",
                    column: x => x.NeighborhoodId,
                    principalTable: "Neighborhoods",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Users_NeighborhoodId",
            table: "Users",
            column: "NeighborhoodId");

        migrationBuilder.CreateIndex(
            name: "IX_NearbyNeighborhoods_NearbyNeighborhoodId",
            table: "NearbyNeighborhoods",
            column: "NearbyNeighborhoodId");

        migrationBuilder.AddForeignKey(
            name: "FK_Users_Neighborhoods_NeighborhoodId",
            table: "Users",
            column: "NeighborhoodId",
            principalTable: "Neighborhoods",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Users_Neighborhoods_NeighborhoodId",
            table: "Users");

        migrationBuilder.DropTable(
            name: "NearbyNeighborhoods");

        migrationBuilder.DropIndex(
            name: "IX_Users_NeighborhoodId",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "NeighborhoodId",
            table: "Users");
    }
}
