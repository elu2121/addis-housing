using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222112151_AddSeekerAvailabilityChecks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SeekerAvailabilityChecks",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ListingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SeekerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AssignedCheckerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                TxRef = table.Column<string>(type: "nvarchar(max)", nullable: false),
                AmountEtb = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Currency = table.Column<string>(type: "nvarchar(max)", nullable: false),
                IsPaid = table.Column<bool>(type: "bit", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                HouseExists = table.Column<bool>(type: "bit", nullable: true),
                AvailableNow = table.Column<bool>(type: "bit", nullable: true),
                OwnerMet = table.Column<bool>(type: "bit", nullable: true),
                PriceConfirmed = table.Column<bool>(type: "bit", nullable: true),
                Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PhotoUrlsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CheckedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SeekerAvailabilityChecks", x => x.Id);
                table.ForeignKey(
                    name: "FK_SeekerAvailabilityChecks_Listings_ListingId",
                    column: x => x.ListingId,
                    principalTable: "Listings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_SeekerAvailabilityChecks_Users_SeekerId",
                    column: x => x.SeekerId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SeekerAvailabilityChecks_ListingId",
            table: "SeekerAvailabilityChecks",
            column: "ListingId");

        migrationBuilder.CreateIndex(
            name: "IX_SeekerAvailabilityChecks_SeekerId",
            table: "SeekerAvailabilityChecks",
            column: "SeekerId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SeekerAvailabilityChecks");
    }
}
