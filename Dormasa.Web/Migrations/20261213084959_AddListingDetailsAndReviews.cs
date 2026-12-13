using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dormasa.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddListingDetailsAndReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "AvailableSlots",
                table: "Accommodations",
                type: "int",
                nullable: false,
                defaultValue: 3,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "AmenitiesCsv",
                table: "Accommodations",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: false,
                defaultValue: "Free Wi-Fi,Laundry area,Study area,CCTV and guard,Shared kitchen,Water included");

            migrationBuilder.AddColumn<string>(
                name: "DepositTerms",
                table: "Accommodations",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "1 month");

            migrationBuilder.AddColumn<int>(
                name: "PhotoCount",
                table: "Accommodations",
                type: "int",
                nullable: false,
                defaultValue: 6);

            migrationBuilder.AddColumn<string>(
                name: "RoomCapacityLabel",
                table: "Accommodations",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "Shared, 4 per room");

            migrationBuilder.AddColumn<int>(
                name: "TotalSlots",
                table: "Accommodations",
                type: "int",
                nullable: false,
                defaultValue: 12);

            migrationBuilder.CreateTable(
                name: "RentalRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccommodationId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RentalRequests", x => x.Id);
                    table.CheckConstraint("CK_RentalRequests_Status", "[Status] IN ('Pending', 'Approved', 'Declined')");
                    table.ForeignKey(
                        name: "FK_RentalRequests_Accommodations_AccommodationId",
                        column: x => x.AccommodationId,
                        principalTable: "Accommodations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RentalRequests_Users_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TenantReviews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccommodationId = table.Column<int>(type: "int", nullable: false),
                    ReviewerName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    StayPeriod = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    ReviewMonthLabel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    LandlordReply = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    HelpfulCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantReviews", x => x.Id);
                    table.CheckConstraint("CK_TenantReviews_HelpfulCount", "[HelpfulCount] >= 0");
                    table.CheckConstraint("CK_TenantReviews_Rating", "[Rating] >= 1 AND [Rating] <= 5");
                    table.ForeignKey(
                        name: "FK_TenantReviews_Accommodations_AccommodationId",
                        column: x => x.AccommodationId,
                        principalTable: "Accommodations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RentalRequests_AccommodationId",
                table: "RentalRequests",
                column: "AccommodationId");

            migrationBuilder.CreateIndex(
                name: "IX_RentalRequests_StudentId",
                table: "RentalRequests",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_TenantReviews_AccommodationId",
                table: "TenantReviews",
                column: "AccommodationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RentalRequests");

            migrationBuilder.DropTable(
                name: "TenantReviews");

            migrationBuilder.DropColumn(
                name: "AmenitiesCsv",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "DepositTerms",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "PhotoCount",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "RoomCapacityLabel",
                table: "Accommodations");

            migrationBuilder.DropColumn(
                name: "TotalSlots",
                table: "Accommodations");

            migrationBuilder.AlterColumn<int>(
                name: "AvailableSlots",
                table: "Accommodations",
                type: "int",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 3);
        }
    }
}
