using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216091010_AddListingsAndReferenceData : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Facilities",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                NameAm = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Facilities", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Neighborhoods",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SubCity = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                NameAm = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Neighborhoods", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PropertyTypes",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                NameAm = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PropertyTypes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Listings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                PropertyTypeId = table.Column<int>(type: "int", nullable: false),
                NeighborhoodId = table.Column<int>(type: "int", nullable: false),
                Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                Purpose = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                PriceEtb = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                PriceType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Bedrooms = table.Column<int>(type: "int", nullable: false),
                AvailableFrom = table.Column<DateOnly>(type: "date", nullable: false),
                AvailableUntil = table.Column<DateOnly>(type: "date", nullable: true),
                PosterType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                Tier = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Free"),
                RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Listings", x => x.Id);
                table.ForeignKey(
                    name: "FK_Listings_Neighborhoods_NeighborhoodId",
                    column: x => x.NeighborhoodId,
                    principalTable: "Neighborhoods",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Listings_PropertyTypes_PropertyTypeId",
                    column: x => x.PropertyTypeId,
                    principalTable: "PropertyTypes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Listings_Users_OwnerId",
                    column: x => x.OwnerId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ListingFacilities",
            columns: table => new
            {
                ListingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                FacilityId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ListingFacilities", x => new { x.ListingId, x.FacilityId });
                table.ForeignKey(
                    name: "FK_ListingFacilities_Facilities_FacilityId",
                    column: x => x.FacilityId,
                    principalTable: "Facilities",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ListingFacilities_Listings_ListingId",
                    column: x => x.ListingId,
                    principalTable: "Listings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ListingPhotos",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ListingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StoragePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                DisplayOrder = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ListingPhotos", x => x.Id);
                table.ForeignKey(
                    name: "FK_ListingPhotos_Listings_ListingId",
                    column: x => x.ListingId,
                    principalTable: "Listings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.InsertData(
            table: "Facilities",
            columns: new[] { "Id", "NameAm", "NameEn" },
            values: new object[,]
            {
                { 1, "የውሃ ታንከር", "Water Tank" },
                { 2, "የመኪና ማቆሚያ", "Parking" },
                { 3, "ጀነሬተር", "Backup Generator" },
                { 4, "ዋይፋይ / ኢንተርኔት", "Wi-Fi / Internet" },
                { 5, "የ24 ሰዓት ጥበቃ", "24/7 Security" },
                { 6, "የቤት እቃ ያለው", "Furnished" },
                { 7, "ማብሰያ ክፍል", "Kitchen" },
                { 8, "በረንዳ", "Balcony" },
                { 9, "ሊፍት", "Elevator" },
                { 10, "የልብስ ማጠቢያ ቦታ", "Laundry Area" }
            });

        migrationBuilder.InsertData(
            table: "Neighborhoods",
            columns: new[] { "Id", "IsActive", "NameAm", "NameEn", "SubCity" },
            values: new object[,]
            {
                { 1, true, "ቦሌ", "Bole", "Bole" },
                { 2, true, "ሲኤምሲ", "CMC", "Bole" },
                { 3, true, "አያት", "Ayat", "Bole" },
                { 4, true, "መገናኛ", "Megenagna", "Yeka" },
                { 5, true, "ካዛንቺስ", "Kazanchis", "Kirkos" },
                { 6, true, "ፒያሳ", "Piassa", "Arada" },
                { 7, true, "መርካቶ", "Merkato", "Addis Ketema" },
                { 8, true, "ሜክሲኮ", "Mexico", "Lideta" },
                { 9, true, "ሳርቤት", "Sarbet", "Nifas Silk-Lafto" },
                { 10, true, "ለቡ", "Lebu", "Nifas Silk-Lafto" },
                { 11, true, "ሳሪስ", "Saris", "Nifas Silk-Lafto" },
                { 12, true, "ኦልድ ኤርፖርት", "Old Airport", "Nifas Silk-Lafto" },
                { 13, true, "ሰሚት", "Summit", "Lemi Kura" }
            });

        migrationBuilder.InsertData(
            table: "PropertyTypes",
            columns: new[] { "Id", "NameAm", "NameEn" },
            values: new object[,]
            {
                { 1, "ቤት", "House" },
                { 2, "አፓርታማ", "Apartment" },
                { 3, "ኮንዶሚኒየም", "Condominium" },
                { 4, "ስቱዲዮ", "Studio" },
                { 5, "የግል ክፍል", "Private Room" },
                { 6, "የጋራ ክፍል", "Shared Room" },
                { 7, "ቢሮ", "Office" },
                { 8, "ሱቅ", "Shop" },
                { 9, "መጋዘን", "Warehouse" },
                { 10, "የዝግጅት አዳራሽ", "Event Hall" },
                { 11, "የአጭር ጊዜ / አገልግሎት ያለው", "Short-term/Serviced" },
                { 12, "ሌላ", "Other" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_Facilities_NameEn",
            table: "Facilities",
            column: "NameEn",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ListingFacilities_FacilityId",
            table: "ListingFacilities",
            column: "FacilityId");

        migrationBuilder.CreateIndex(
            name: "IX_ListingPhotos_ListingId",
            table: "ListingPhotos",
            column: "ListingId");

        migrationBuilder.CreateIndex(
            name: "IX_Listings_NeighborhoodId",
            table: "Listings",
            column: "NeighborhoodId");

        migrationBuilder.CreateIndex(
            name: "IX_Listings_OwnerId",
            table: "Listings",
            column: "OwnerId");

        migrationBuilder.CreateIndex(
            name: "IX_Listings_PropertyTypeId",
            table: "Listings",
            column: "PropertyTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_PropertyTypes_NameEn",
            table: "PropertyTypes",
            column: "NameEn",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ListingFacilities");

        migrationBuilder.DropTable(
            name: "ListingPhotos");

        migrationBuilder.DropTable(
            name: "Facilities");

        migrationBuilder.DropTable(
            name: "Listings");

        migrationBuilder.DropTable(
            name: "Neighborhoods");

        migrationBuilder.DropTable(
            name: "PropertyTypes");
    }
}
