using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221124513_AddExpiryAndAvailability : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "AvailabilityConfirmedAtUtc",
            table: "Listings",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "AvailabilityReminderSentAtUtc",
            table: "Listings",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ExpiresAtUtc",
            table: "Listings",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ExpiryReminderSentAtUtc",
            table: "Listings",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsHiddenForUnconfirmedAvailability",
            table: "Listings",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "RequiresNewInspectionOnRenew",
            table: "Listings",
            type: "bit",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AvailabilityConfirmedAtUtc",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "AvailabilityReminderSentAtUtc",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "ExpiresAtUtc",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "ExpiryReminderSentAtUtc",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "IsHiddenForUnconfirmedAvailability",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "RequiresNewInspectionOnRenew",
            table: "Listings");
    }
}
