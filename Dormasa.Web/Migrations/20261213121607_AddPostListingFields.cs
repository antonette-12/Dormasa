using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dormasa.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddPostListingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AdvancePaymentTerms",
                table: "Accommodations",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "1 month");

            migrationBuilder.AddColumn<int>(
                name: "BedsPerRoom",
                table: "Accommodations",
                type: "int",
                nullable: false,
                defaultValue: 4);

            migrationBuilder.AddColumn<string>(
                name: "PhotoUrlsCsv",
                table: "Accommodations",
                type: "nvarchar(1500)",
                maxLength: 1500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdvancePaymentTerms",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "BedsPerRoom",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "PhotoUrlsCsv",
                table: "Accommodations");
        }
    }
}
