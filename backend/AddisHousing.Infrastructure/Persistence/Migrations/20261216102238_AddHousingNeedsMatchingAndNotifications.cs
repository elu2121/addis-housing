using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216102238_AddHousingNeedsMatchingAndNotifications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "HousingNeeds",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SeekerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Purpose = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                MinBedrooms = table.Column<int>(type: "int", nullable: true),
                MinBudgetEtb = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                MaxBudgetEtb = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                MoveInFrom = table.Column<DateOnly>(type: "date", nullable: true),
                MoveInUntil = table.Column<DateOnly>(type: "date", nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                IsCompleteForMatching = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_HousingNeeds", x => x.Id);
                table.ForeignKey(
                    name: "FK_HousingNeeds_Users_SeekerId",
                    column: x => x.SeekerId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Notifications",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ParametersJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                LinkUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                IsRead = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notifications", x => x.Id);
                table.ForeignKey(
                    name: "FK_Notifications_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "HousingNeedFacilities",
            columns: table => new
            {
                HousingNeedId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                FacilityId = table.Column<int>(type: "int", nullable: false),
                IsRequired = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_HousingNeedFacilities", x => new { x.HousingNeedId, x.FacilityId });
                table.ForeignKey(
                    name: "FK_HousingNeedFacilities_Facilities_FacilityId",
                    column: x => x.FacilityId,
                    principalTable: "Facilities",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_HousingNeedFacilities_HousingNeeds_HousingNeedId",
                    column: x => x.HousingNeedId,
                    principalTable: "HousingNeeds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "HousingNeedNeighborhoods",
            columns: table => new
            {
                HousingNeedId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                NeighborhoodId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_HousingNeedNeighborhoods", x => new { x.HousingNeedId, x.NeighborhoodId });
                table.ForeignKey(
                    name: "FK_HousingNeedNeighborhoods_HousingNeeds_HousingNeedId",
                    column: x => x.HousingNeedId,
                    principalTable: "HousingNeeds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_HousingNeedNeighborhoods_Neighborhoods_NeighborhoodId",
                    column: x => x.NeighborhoodId,
                    principalTable: "Neighborhoods",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "HousingNeedPropertyTypes",
            columns: table => new
            {
                HousingNeedId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                PropertyTypeId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_HousingNeedPropertyTypes", x => new { x.HousingNeedId, x.PropertyTypeId });
                table.ForeignKey(
                    name: "FK_HousingNeedPropertyTypes_HousingNeeds_HousingNeedId",
                    column: x => x.HousingNeedId,
                    principalTable: "HousingNeeds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_HousingNeedPropertyTypes_PropertyTypes_PropertyTypeId",
                    column: x => x.PropertyTypeId,
                    principalTable: "PropertyTypes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "MatchAlerts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                HousingNeedId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ListingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ParametersJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                IsRead = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MatchAlerts", x => x.Id);
                table.ForeignKey(
                    name: "FK_MatchAlerts_HousingNeeds_HousingNeedId",
                    column: x => x.HousingNeedId,
                    principalTable: "HousingNeeds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_MatchAlerts_Listings_ListingId",
                    column: x => x.ListingId,
                    principalTable: "Listings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_HousingNeedFacilities_FacilityId",
            table: "HousingNeedFacilities",
            column: "FacilityId");

        migrationBuilder.CreateIndex(
            name: "IX_HousingNeedNeighborhoods_NeighborhoodId",
            table: "HousingNeedNeighborhoods",
            column: "NeighborhoodId");

        migrationBuilder.CreateIndex(
            name: "IX_HousingNeedPropertyTypes_PropertyTypeId",
            table: "HousingNeedPropertyTypes",
            column: "PropertyTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_HousingNeeds_SeekerId",
            table: "HousingNeeds",
            column: "SeekerId");

        migrationBuilder.CreateIndex(
            name: "IX_MatchAlerts_HousingNeedId_ListingId",
            table: "MatchAlerts",
            columns: new[] { "HousingNeedId", "ListingId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MatchAlerts_ListingId",
            table: "MatchAlerts",
            column: "ListingId");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_UserId",
            table: "Notifications",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "HousingNeedFacilities");

        migrationBuilder.DropTable(
            name: "HousingNeedNeighborhoods");

        migrationBuilder.DropTable(
            name: "HousingNeedPropertyTypes");

        migrationBuilder.DropTable(
            name: "MatchAlerts");

        migrationBuilder.DropTable(
            name: "Notifications");

        migrationBuilder.DropTable(
            name: "HousingNeeds");
    }
}
