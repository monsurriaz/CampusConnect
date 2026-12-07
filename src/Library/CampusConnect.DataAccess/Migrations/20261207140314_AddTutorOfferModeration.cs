using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusConnect.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddTutorOfferModeration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TutorOfferStatus",
                table: "StudentProfiles",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "None");

            migrationBuilder.Sql(
                "UPDATE [StudentProfiles] SET [TutorOfferStatus] = N'PendingReview' WHERE [OffersTutoring] = 1");

            migrationBuilder.AddColumn<string>(
                name: "TutorReviewNotes",
                table: "StudentProfiles",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TutorReviewedAt",
                table: "StudentProfiles",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TutorReviewerUserId",
                table: "StudentProfiles",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TutorOfferStatus",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "TutorReviewNotes",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "TutorReviewedAt",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "TutorReviewerUserId",
                table: "StudentProfiles");
        }
    }
}
