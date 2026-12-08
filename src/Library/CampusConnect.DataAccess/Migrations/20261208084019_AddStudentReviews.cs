using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusConnect.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StudentReviews",
                columns: table => new
                {
                    StudentReviewId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReviewerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ReviewedUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    MarketplacePurchaseId = table.Column<int>(type: "int", nullable: true),
                    TutorSessionRequestId = table.Column<int>(type: "int", nullable: true),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentReviews", x => x.StudentReviewId);
                    table.CheckConstraint("CK_StudentReviews_OneContext", "([MarketplacePurchaseId] IS NOT NULL AND [TutorSessionRequestId] IS NULL) OR ([MarketplacePurchaseId] IS NULL AND [TutorSessionRequestId] IS NOT NULL)");
                    table.CheckConstraint("CK_StudentReviews_Rating", "[Rating] >= 1 AND [Rating] <= 5");
                    table.ForeignKey(
                        name: "FK_StudentReviews_AspNetUsers_ReviewedUserId",
                        column: x => x.ReviewedUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentReviews_AspNetUsers_ReviewerUserId",
                        column: x => x.ReviewerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentReviews_MarketplacePurchases_MarketplacePurchaseId",
                        column: x => x.MarketplacePurchaseId,
                        principalTable: "MarketplacePurchases",
                        principalColumn: "MarketplacePurchaseId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentReviews_TutorSessionRequests_TutorSessionRequestId",
                        column: x => x.TutorSessionRequestId,
                        principalTable: "TutorSessionRequests",
                        principalColumn: "TutorSessionRequestId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentReviews_MarketplacePurchaseId",
                table: "StudentReviews",
                column: "MarketplacePurchaseId",
                unique: true,
                filter: "[MarketplacePurchaseId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentReviews_ReviewedUserId",
                table: "StudentReviews",
                column: "ReviewedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentReviews_ReviewerUserId_CreatedAt",
                table: "StudentReviews",
                columns: new[] { "ReviewerUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentReviews_TutorSessionRequestId",
                table: "StudentReviews",
                column: "TutorSessionRequestId",
                unique: true,
                filter: "[TutorSessionRequestId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentReviews");
        }
    }
}
