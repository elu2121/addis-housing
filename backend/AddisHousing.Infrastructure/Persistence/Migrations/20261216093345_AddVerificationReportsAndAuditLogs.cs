using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216093345_AddVerificationReportsAndAuditLogs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                TargetType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                TargetId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditLogs_Users_ActorUserId",
                    column: x => x.ActorUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ListingReports",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ListingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ReporterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Open"),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ListingReports", x => x.Id);
                table.ForeignKey(
                    name: "FK_ListingReports_Listings_ListingId",
                    column: x => x.ListingId,
                    principalTable: "Listings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ListingReports_Users_ReporterId",
                    column: x => x.ReporterId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "VerificationSubmissions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DocumentType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                FrontPhotoPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                BackPhotoPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                ReviewedByAdminId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                PhotosDeletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_VerificationSubmissions", x => x.Id);
                table.ForeignKey(
                    name: "FK_VerificationSubmissions_Users_ReviewedByAdminId",
                    column: x => x.ReviewedByAdminId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_VerificationSubmissions_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_ActorUserId",
            table: "AuditLogs",
            column: "ActorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_ListingReports_ListingId",
            table: "ListingReports",
            column: "ListingId");

        migrationBuilder.CreateIndex(
            name: "IX_ListingReports_ReporterId_ListingId",
            table: "ListingReports",
            columns: new[] { "ReporterId", "ListingId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_VerificationSubmissions_ReviewedByAdminId",
            table: "VerificationSubmissions",
            column: "ReviewedByAdminId");

        migrationBuilder.CreateIndex(
            name: "IX_VerificationSubmissions_UserId",
            table: "VerificationSubmissions",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditLogs");

        migrationBuilder.DropTable(
            name: "ListingReports");

        migrationBuilder.DropTable(
            name: "VerificationSubmissions");
    }
}
