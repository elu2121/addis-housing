using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222113610_AddTierAddOnAndExpress : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "ExpressBoostUntilUtc",
            table: "Listings",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ExpressInspectionDeadlineUtc",
            table: "Listings",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "ExpressRefundNeeded",
            table: "Listings",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "IsExpress",
            table: "Listings",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<decimal>(
            name: "ExpressAddOnAmountEtb",
            table: "ListingPayments",
            type: "decimal(18,2)",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<bool>(
            name: "IsExpress",
            table: "ListingPayments",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "RequestedTier",
            table: "ListingPayments",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "TierAddOnAmountEtb",
            table: "ListingPayments",
            type: "decimal(18,2)",
            nullable: false,
            defaultValue: 0m);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ExpressBoostUntilUtc",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "ExpressInspectionDeadlineUtc",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "ExpressRefundNeeded",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "IsExpress",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "ExpressAddOnAmountEtb",
            table: "ListingPayments");

        migrationBuilder.DropColumn(
            name: "IsExpress",
            table: "ListingPayments");

        migrationBuilder.DropColumn(
            name: "RequestedTier",
            table: "ListingPayments");

        migrationBuilder.DropColumn(
            name: "TierAddOnAmountEtb",
            table: "ListingPayments");
    }
}
