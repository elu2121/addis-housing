using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261225223812_AddSimulatedRegistry : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "HouseNumber",
            table: "Listings",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "OwnerConsentAccepted",
            table: "Listings",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "OwnerFullName",
            table: "Listings",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "OwnerNationalIdLast4",
            table: "Listings",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "OwnerNationalIdPending",
            table: "Listings",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "RegistryRequestedAtUtc",
            table: "Listings",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "RegistryRespondedAtUtc",
            table: "Listings",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RegistryResultNote",
            table: "Listings",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "RegistryStatus",
            table: "Listings",
            type: "int",
            nullable: false,
            defaultValue: 0);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "HouseNumber",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "OwnerConsentAccepted",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "OwnerFullName",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "OwnerNationalIdLast4",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "OwnerNationalIdPending",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "RegistryRequestedAtUtc",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "RegistryRespondedAtUtc",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "RegistryResultNote",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "RegistryStatus",
            table: "Listings");
    }
}
