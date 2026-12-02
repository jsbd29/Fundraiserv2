using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fundraiser.Migrations;

/// <inheritdoc />
public partial class _20261202015547_AddDonations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Donations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                DonorName = table.Column<string>(type: "text", nullable: true),
                Message = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CampaignId = table.Column<Guid>(type: "uuid", nullable: false),
                DonorId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Donations", x => x.Id);
                table.ForeignKey(
                    name: "FK_Donations_Campaigns_CampaignId",
                    column: x => x.CampaignId,
                    principalTable: "Campaigns",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Donations_Users_DonorId",
                    column: x => x.DonorId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Donations_CampaignId",
            table: "Donations",
            column: "CampaignId");

        migrationBuilder.CreateIndex(
            name: "IX_Donations_DonorId",
            table: "Donations",
            column: "DonorId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Donations");
    }
}
