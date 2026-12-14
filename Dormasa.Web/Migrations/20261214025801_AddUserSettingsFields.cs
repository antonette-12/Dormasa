using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dormasa.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddUserSettingsFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "NotifyNewMessages",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "NotifyRentalUpdates",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "NotifyTips",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PreferredUniversityId",
                table: "Users",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProfilePhotoUrl",
                table: "Users",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_PreferredUniversityId",
                table: "Users",
                column: "PreferredUniversityId");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Universities_PreferredUniversityId",
                table: "Users",
                column: "PreferredUniversityId",
                principalTable: "Universities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Universities_PreferredUniversityId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_PreferredUniversityId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "NotifyNewMessages",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "NotifyRentalUpdates",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "NotifyTips",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "PreferredUniversityId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ProfilePhotoUrl",
                table: "Users");
        }
    }
}
