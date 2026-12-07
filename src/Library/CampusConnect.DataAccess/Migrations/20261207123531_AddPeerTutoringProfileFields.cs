using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusConnect.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddPeerTutoringProfileFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "OffersTutoring",
                table: "StudentProfiles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TutoringAvailability",
                table: "StudentProfiles",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TutoringHourlyRate",
                table: "StudentProfiles",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TutoringIntroduction",
                table: "StudentProfiles",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TutoringSubjects",
                table: "StudentProfiles",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OffersTutoring",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "TutoringAvailability",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "TutoringHourlyRate",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "TutoringIntroduction",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "TutoringSubjects",
                table: "StudentProfiles");
        }
    }
}
