using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221123942_AddCheckerAndInspection : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsChecker",
            table: "Users",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<Guid>(
            name: "AssignedCheckerId",
            table: "Listings",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "InspectionStatus",
            table: "Listings",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "RejectedAtUtc",
            table: "Listings",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ResubmitDeadlineUtc",
            table: "Listings",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "ResubmitUsed",
            table: "Listings",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "ListingInspections",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ListingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CheckerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                VisitDate = table.Column<DateOnly>(type: "date", nullable: false),
                AvailabilityConfirmed = table.Column<bool>(type: "bit", nullable: false),
                PriceConfirmed = table.Column<bool>(type: "bit", nullable: false),
                RightToTransactConfirmed = table.Column<bool>(type: "bit", nullable: false),
                Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Assigned"),
                RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                InspectedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ListingInspections", x => x.Id);
                table.ForeignKey(
                    name: "FK_ListingInspections_Listings_ListingId",
                    column: x => x.ListingId,
                    principalTable: "Listings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ListingInspections_Users_CheckerId",
                    column: x => x.CheckerId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ListingInspections_CheckerId",
            table: "ListingInspections",
            column: "CheckerId");

        migrationBuilder.CreateIndex(
            name: "IX_ListingInspections_ListingId",
            table: "ListingInspections",
            column: "ListingId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ListingInspections");

        migrationBuilder.DropColumn(
            name: "IsChecker",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "AssignedCheckerId",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "InspectionStatus",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "RejectedAtUtc",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "ResubmitDeadlineUtc",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "ResubmitUsed",
            table: "Listings");
    }
}
