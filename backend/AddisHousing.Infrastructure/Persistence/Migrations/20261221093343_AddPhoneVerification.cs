using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AddisHousing.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221093343_AddPhoneVerification : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsPhoneVerified",
            table: "Users",
            type: "bit",
            nullable: false,
            defaultValue: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "IsPhoneVerified",
            table: "Users");
    }
}
