using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fundraiser.Migrations;

/// <inheritdoc />
public partial class _20261201222839_AddNormalizedNickname : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Users_Nickname",
            table: "Users");

        migrationBuilder.AddColumn<string>(
            name: "NormalizedNickname",
            table: "Users",
            type: "text",
            nullable: false,
            defaultValue: "");

        // Hand-added: backfill existing rows BEFORE creating the unique index.
        // Without this every existing user gets NormalizedNickname = '' and the
        // unique index fails as soon as there are 2+ users.
        migrationBuilder.Sql("""UPDATE "Users" SET "NormalizedNickname" = lower("Nickname");""");

        migrationBuilder.CreateIndex(
            name: "IX_Users_NormalizedNickname",
            table: "Users",
            column: "NormalizedNickname",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Users_NormalizedNickname",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "NormalizedNickname",
            table: "Users");

        migrationBuilder.CreateIndex(
            name: "IX_Users_Nickname",
            table: "Users",
            column: "Nickname",
            unique: true);
    }
}
