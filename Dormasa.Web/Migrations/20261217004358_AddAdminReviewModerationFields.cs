using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dormasa.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminReviewModerationFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ModerationStatus",
                table: "TenantReviews",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Published");

            migrationBuilder.AddColumn<string>(
                name: "RemovalNote",
                table: "TenantReviews",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RemovalReason",
                table: "TenantReviews",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RemovedAt",
                table: "TenantReviews",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReportSummary",
                table: "TenantReviews",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_TenantReviews_ModerationStatus",
                table: "TenantReviews",
                sql: "[ModerationStatus] IN ('Published', 'Reported', 'Removed')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_TenantReviews_ModerationStatus",
                table: "TenantReviews");

            migrationBuilder.DropColumn(
                name: "ModerationStatus",
                table: "TenantReviews");

            migrationBuilder.DropColumn(
                name: "RemovalNote",
                table: "TenantReviews");

            migrationBuilder.DropColumn(
                name: "RemovalReason",
                table: "TenantReviews");

            migrationBuilder.DropColumn(
                name: "RemovedAt",
                table: "TenantReviews");

            migrationBuilder.DropColumn(
                name: "ReportSummary",
                table: "TenantReviews");
        }
    }
}
