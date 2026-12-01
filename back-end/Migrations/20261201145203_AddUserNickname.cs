using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fundraiser.Migrations;

/// <inheritdoc />
public partial class _20261201145203_AddUserNickname : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Nickname",
            table: "Users",
            type: "text",
            nullable: false,
            defaultValue: "");

        migrationBuilder.CreateIndex(
            name: "IX_Users_Nickname",
            table: "Users",
            column: "Nickname",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Users_Nickname",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "Nickname",
            table: "Users");
    }
}
