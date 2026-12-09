using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusConnect.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddCommunityPostAppeals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AppealNote",
                table: "CommunityPostReports",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AppealNote",
                table: "CommunityPostReports");
        }
    }
}
