using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusConnect.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddMultipleTutorOffers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TutorOfferId",
                table: "TutorSessionRequests",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TutorOffers",
                columns: table => new
                {
                    TutorOfferId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Introduction = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    HourlyRate = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Availability = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    ReviewNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TutorOffers", x => x.TutorOfferId);
                    table.ForeignKey(
                        name: "FK_TutorOffers_AspNetUsers_ReviewerUserId",
                        column: x => x.ReviewerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TutorOffers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Copy legacy profile-level tutor information into individual offer rows.
            // The original profile columns remain untouched for safe rollback and data recovery.
            migrationBuilder.Sql("""
                INSERT INTO [TutorOffers]
                    ([UserId], [Subject], [Introduction], [HourlyRate], [Availability], [Status], [IsActive],
                     [ReviewNotes], [ReviewerUserId], [ReviewedAt], [CreatedAt], [UpdatedAt])
                SELECT profile.[UserId], profile.[TutoringSubjects], profile.[TutoringIntroduction],
                       profile.[TutoringHourlyRate], profile.[TutoringAvailability],
                       CASE WHEN profile.[TutorOfferStatus] IN ('PendingReview', 'Approved', 'Rejected')
                            THEN profile.[TutorOfferStatus] ELSE 'PendingReview' END,
                       profile.[OffersTutoring], profile.[TutorReviewNotes], profile.[TutorReviewerUserId],
                       profile.[TutorReviewedAt], profile.[CreatedAt], profile.[UpdatedAt]
                FROM [StudentProfiles] profile
                WHERE profile.[OffersTutoring] = 1
                  AND NULLIF(LTRIM(RTRIM(profile.[TutoringSubjects])), '') IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM(profile.[TutoringIntroduction])), '') IS NOT NULL
                  AND NOT EXISTS (
                      SELECT 1 FROM [TutorOffers] existing
                      WHERE existing.[UserId] = profile.[UserId]
                        AND existing.[Subject] = profile.[TutoringSubjects]);

                UPDATE sessionRequest
                SET [TutorOfferId] = offer.[TutorOfferId]
                FROM [TutorSessionRequests] sessionRequest
                CROSS APPLY (
                    SELECT TOP (1) tutorOffer.[TutorOfferId]
                    FROM [TutorOffers] tutorOffer
                    WHERE tutorOffer.[UserId] = sessionRequest.[TutorUserId]
                    ORDER BY tutorOffer.[TutorOfferId]) offer
                WHERE sessionRequest.[TutorOfferId] IS NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_TutorSessionRequests_TutorOfferId",
                table: "TutorSessionRequests",
                column: "TutorOfferId");

            migrationBuilder.CreateIndex(
                name: "IX_TutorOffers_ReviewerUserId",
                table: "TutorOffers",
                column: "ReviewerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TutorOffers_Status_IsActive_Subject",
                table: "TutorOffers",
                columns: new[] { "Status", "IsActive", "Subject" });

            migrationBuilder.CreateIndex(
                name: "IX_TutorOffers_UserId",
                table: "TutorOffers",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_TutorSessionRequests_TutorOffers_TutorOfferId",
                table: "TutorSessionRequests",
                column: "TutorOfferId",
                principalTable: "TutorOffers",
                principalColumn: "TutorOfferId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TutorSessionRequests_TutorOffers_TutorOfferId",
                table: "TutorSessionRequests");

            migrationBuilder.DropTable(
                name: "TutorOffers");

            migrationBuilder.DropIndex(
                name: "IX_TutorSessionRequests_TutorOfferId",
                table: "TutorSessionRequests");

            migrationBuilder.DropColumn(
                name: "TutorOfferId",
                table: "TutorSessionRequests");
        }
    }
}
