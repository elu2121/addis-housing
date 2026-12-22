using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222125644_AddTrustedOrganizations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsTrustedOrganization",
            table: "Users",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "TrustedOrgApprovalReason",
            table: "Users",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "TrustedOrgApprovedAtUtc",
            table: "Users",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "TrustedOrgApprovedByAdminId",
            table: "Users",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TrustedOrgName",
            table: "Users",
            type: "nvarchar(max)",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "IsTrustedOrganization",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "TrustedOrgApprovalReason",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "TrustedOrgApprovedAtUtc",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "TrustedOrgApprovedByAdminId",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "TrustedOrgName",
            table: "Users");
    }
}
