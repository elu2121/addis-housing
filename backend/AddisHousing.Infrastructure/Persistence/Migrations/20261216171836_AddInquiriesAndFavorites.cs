using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216171836_AddInquiriesAndFavorites : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Favorites",
            columns: table => new
            {
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ListingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Favorites", x => new { x.UserId, x.ListingId });
                table.ForeignKey(
                    name: "FK_Favorites_Listings_ListingId",
                    column: x => x.ListingId,
                    principalTable: "Listings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Favorites_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Inquiries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ListingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SeekerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IntendedMoveInDate = table.Column<DateOnly>(type: "date", nullable: false),
                BudgetConfirmed = table.Column<bool>(type: "bit", nullable: false),
                OccupantsCount = table.Column<int>(type: "int", nullable: false),
                IntendedDuration = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "New"),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Inquiries", x => x.Id);
                table.ForeignKey(
                    name: "FK_Inquiries_Listings_ListingId",
                    column: x => x.ListingId,
                    principalTable: "Listings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Inquiries_Users_SeekerId",
                    column: x => x.SeekerId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Favorites_ListingId",
            table: "Favorites",
            column: "ListingId");

        migrationBuilder.CreateIndex(
            name: "IX_Inquiries_ListingId",
            table: "Inquiries",
            column: "ListingId");

        migrationBuilder.CreateIndex(
            name: "IX_Inquiries_SeekerId_ListingId",
            table: "Inquiries",
            columns: new[] { "SeekerId", "ListingId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Favorites");

        migrationBuilder.DropTable(
            name: "Inquiries");
    }
}
