using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221123734_AddListingPayments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsPaid",
            table: "Listings",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "PeriodDays",
            table: "Listings",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "ListingPayments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ListingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TxRef = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                PeriodDays = table.Column<int>(type: "int", nullable: false),
                BaseAmountEtb = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                DiscountPercent = table.Column<int>(type: "int", nullable: false),
                AmountEtb = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Currency = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "ETB"),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                CheckoutUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                IsRenewal = table.Column<bool>(type: "bit", nullable: false),
                VerifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ListingPayments", x => x.Id);
                table.ForeignKey(
                    name: "FK_ListingPayments_Listings_ListingId",
                    column: x => x.ListingId,
                    principalTable: "Listings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ListingPayments_Users_OwnerId",
                    column: x => x.OwnerId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ListingPayments_ListingId",
            table: "ListingPayments",
            column: "ListingId");

        migrationBuilder.CreateIndex(
            name: "IX_ListingPayments_OwnerId",
            table: "ListingPayments",
            column: "OwnerId");

        migrationBuilder.CreateIndex(
            name: "IX_ListingPayments_TxRef",
            table: "ListingPayments",
            column: "TxRef",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ListingPayments");

        migrationBuilder.DropColumn(
            name: "IsPaid",
            table: "Listings");

        migrationBuilder.DropColumn(
            name: "PeriodDays",
            table: "Listings");
    }
}
