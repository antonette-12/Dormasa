using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dormasa.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddReviewHighlights : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HighlightsCsv",
                table: "TenantReviews",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HighlightsCsv",
                table: "TenantReviews");
        }
    }
}
