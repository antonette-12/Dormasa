using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dormasa.Web.Migrations
{
    /// <inheritdoc />
    public partial class MakeConversationAccommodationOptional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Conversations_StudentId_LandlordId_AccommodationId",
                table: "Conversations");

            migrationBuilder.AlterColumn<int>(
                name: "AccommodationId",
                table: "Conversations",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_StudentId_LandlordId_AccommodationId",
                table: "Conversations",
                columns: new[] { "StudentId", "LandlordId", "AccommodationId" },
                unique: true,
                filter: "[AccommodationId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Conversations_StudentId_LandlordId_AccommodationId",
                table: "Conversations");

            migrationBuilder.AlterColumn<int>(
                name: "AccommodationId",
                table: "Conversations",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_StudentId_LandlordId_AccommodationId",
                table: "Conversations",
                columns: new[] { "StudentId", "LandlordId", "AccommodationId" },
                unique: true);
        }
    }
}
