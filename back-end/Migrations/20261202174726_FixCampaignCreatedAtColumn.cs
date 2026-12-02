using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fundraiser.Migrations;

/// <inheritdoc />
public partial class _20261202174726_FixCampaignCreatedAtColumn : Migration
{
    /// <inheritdoc />
    // WHY THIS MIGRATION EXISTS
    // An early (never committed) version of AddCampaigns created the column with a typo:
    // "CreateAt". The migration was later regenerated with "CreatedAt" under the SAME name,
    // so EF thought it was already applied and never fixed databases that had the old one.
    // Result: "column c.CreatedAt does not exist" on every campaign query.
    //
    // The model is already correct, so EF generated an empty migration; we add the fix by hand.
    // The IF EXISTS check makes it safe everywhere:
    //   - database with the typo   → column renamed, data kept
    //   - freshly built database   → column is already "CreatedAt", nothing happens
    // Lesson: never edit/regenerate a migration that was already applied to a database;
    // add a new migration instead.
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DO $$
            BEGIN
                IF EXISTS (
                    SELECT 1 FROM information_schema.columns
                    WHERE table_name = 'Campaigns' AND column_name = 'CreateAt'
                ) THEN
                    ALTER TABLE "Campaigns" RENAME COLUMN "CreateAt" TO "CreatedAt";
                END IF;
            END $$;
            """);
    }

    /// <inheritdoc />
    // Intentionally empty: we never want to go back to the typo column name.
    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }
}
