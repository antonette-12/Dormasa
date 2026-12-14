using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dormasa.Web.Migrations
{
    /// <inheritdoc />
    public partial class UpdatePostListingTypeAndMapCoords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Accommodations_Type",
                table: "Accommodations");

            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "Universities",
                type: "float",
                nullable: false,
                defaultValue: 14.597899999999999);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "Universities",
                type: "float",
                nullable: false,
                defaultValue: 121.0108);

            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "Accommodations",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "Accommodations",
                type: "float",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Accommodations_Type",
                table: "Accommodations",
                sql: "[AccommodationType] IN ('Dorm', 'Bedspace', 'Condo unit', 'Apartment')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Accommodations_Type",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Universities");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Universities");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Accommodations");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Accommodations_Type",
                table: "Accommodations",
                sql: "[AccommodationType] IN ('Dorm', 'Apartment', 'Bedspace')");
        }
    }
}
