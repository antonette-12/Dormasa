using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dormasa.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddLandlordDashboardFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MoveInLabel",
                table: "RentalRequests",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Jan 2027");

            migrationBuilder.AddColumn<string>(
                name: "ListingStatus",
                table: "Accommodations",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Active");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Accommodations_ListingStatus",
                table: "Accommodations",
                sql: "[ListingStatus] IN ('Active', 'Full', 'Draft')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Accommodations_ListingStatus",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "MoveInLabel",
                table: "RentalRequests");

            migrationBuilder.DropColumn(
                name: "ListingStatus",
                table: "Accommodations");
        }
    }
}
