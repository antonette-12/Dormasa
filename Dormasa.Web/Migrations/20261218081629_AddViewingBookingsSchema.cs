using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dormasa.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddViewingBookingsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LandlordViewingSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LandlordId = table.Column<int>(type: "int", nullable: false),
                    StartHour = table.Column<int>(type: "int", nullable: false, defaultValue: 9),
                    EndHour = table.Column<int>(type: "int", nullable: false, defaultValue: 17),
                    IsSundayOpen = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    VisitLengthMinutes = table.Column<int>(type: "int", nullable: false, defaultValue: 30),
                    SlotsPerHour = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BlockedDatesCsv = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LandlordViewingSettings", x => x.Id);
                    table.CheckConstraint("CK_LandlordViewingSettings_Hours", "[StartHour] >= 6 AND [EndHour] <= 21 AND [StartHour] < [EndHour]");
                    table.CheckConstraint("CK_LandlordViewingSettings_Slots", "[SlotsPerHour] >= 1 AND [SlotsPerHour] <= 5");
                    table.ForeignKey(
                        name: "FK_LandlordViewingSettings_Users_LandlordId",
                        column: x => x.LandlordId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ViewingBookings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccommodationId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    LandlordId = table.Column<int>(type: "int", nullable: false),
                    ViewingDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TimeSlot = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VisitorCount = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    StudentNote = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViewingBookings", x => x.Id);
                    table.CheckConstraint("CK_ViewingBookings_Status", "[Status] IN ('Pending', 'Confirmed', 'Completed', 'Cancelled', 'Declined')");
                    table.CheckConstraint("CK_ViewingBookings_Visitors", "[VisitorCount] >= 1 AND [VisitorCount] <= 3");
                    table.ForeignKey(
                        name: "FK_ViewingBookings_Accommodations_AccommodationId",
                        column: x => x.AccommodationId,
                        principalTable: "Accommodations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ViewingBookings_Users_LandlordId",
                        column: x => x.LandlordId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ViewingBookings_Users_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LandlordViewingSettings_LandlordId",
                table: "LandlordViewingSettings",
                column: "LandlordId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ViewingBookings_AccommodationId",
                table: "ViewingBookings",
                column: "AccommodationId");

            migrationBuilder.CreateIndex(
                name: "IX_ViewingBookings_LandlordId",
                table: "ViewingBookings",
                column: "LandlordId");

            migrationBuilder.CreateIndex(
                name: "IX_ViewingBookings_StudentId",
                table: "ViewingBookings",
                column: "StudentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LandlordViewingSettings");

            migrationBuilder.DropTable(
                name: "ViewingBookings");
        }
    }
}
