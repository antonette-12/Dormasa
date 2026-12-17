using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dormasa.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminListingModerationFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Accommodations_ListingStatus",
                table: "Accommodations");

            migrationBuilder.AddColumn<bool>(
                name: "IsReported",
                table: "Accommodations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ReportReason",
                table: "Accommodations",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReportedAt",
                table: "Accommodations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReportedByName",
                table: "Accommodations",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Accommodations_ListingStatus",
                table: "Accommodations",
                sql: "[ListingStatus] IN ('Active', 'Full', 'Draft', 'Paused')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Accommodations_ListingStatus",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "IsReported",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "ReportReason",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "ReportedAt",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "ReportedByName",
                table: "Accommodations");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Accommodations_ListingStatus",
                table: "Accommodations",
                sql: "[ListingStatus] IN ('Active', 'Full', 'Draft')");
        }
    }
}
