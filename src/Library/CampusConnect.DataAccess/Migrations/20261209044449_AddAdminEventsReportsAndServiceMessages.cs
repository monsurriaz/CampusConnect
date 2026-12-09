using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusConnect.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminEventsReportsAndServiceMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DirectConversations_ParticipantOneUserId_ParticipantTwoUserId",
                table: "DirectConversations");

            migrationBuilder.AddColumn<int>(
                name: "ContextId",
                table: "DirectConversations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContextLabel",
                table: "DirectConversations",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContextType",
                table: "DirectConversations",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "CommunityPosts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CampusEvents",
                columns: table => new
                {
                    CampusEventId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    StartsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Capacity = table.Column<int>(type: "int", nullable: true),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampusEvents", x => x.CampusEventId);
                    table.ForeignKey(
                        name: "FK_CampusEvents_AspNetUsers_OrganizerUserId",
                        column: x => x.OrganizerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommunityPostReports",
                columns: table => new
                {
                    CommunityPostReportId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CommunityPostId = table.Column<int>(type: "int", nullable: false),
                    ReporterUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ReviewerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityPostReports", x => x.CommunityPostReportId);
                    table.ForeignKey(
                        name: "FK_CommunityPostReports_AspNetUsers_ReporterUserId",
                        column: x => x.ReporterUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunityPostReports_AspNetUsers_ReviewerUserId",
                        column: x => x.ReviewerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunityPostReports_CommunityPosts_CommunityPostId",
                        column: x => x.CommunityPostId,
                        principalTable: "CommunityPosts",
                        principalColumn: "CommunityPostId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CampusEventRegistrations",
                columns: table => new
                {
                    CampusEventRegistrationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CampusEventId = table.Column<int>(type: "int", nullable: false),
                    StudentUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    IsCancelled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampusEventRegistrations", x => x.CampusEventRegistrationId);
                    table.ForeignKey(
                        name: "FK_CampusEventRegistrations_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CampusEventRegistrations_CampusEvents_CampusEventId",
                        column: x => x.CampusEventId,
                        principalTable: "CampusEvents",
                        principalColumn: "CampusEventId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DirectConversations_ParticipantOneUserId_ParticipantTwoUserId",
                table: "DirectConversations",
                columns: new[] { "ParticipantOneUserId", "ParticipantTwoUserId" },
                unique: true,
                filter: "[ContextType] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DirectConversations_ParticipantOneUserId_ParticipantTwoUserId_ContextType_ContextId",
                table: "DirectConversations",
                columns: new[] { "ParticipantOneUserId", "ParticipantTwoUserId", "ContextType", "ContextId" },
                unique: true,
                filter: "[ContextType] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CampusEventRegistrations_CampusEventId_StudentUserId",
                table: "CampusEventRegistrations",
                columns: new[] { "CampusEventId", "StudentUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CampusEventRegistrations_StudentUserId",
                table: "CampusEventRegistrations",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CampusEvents_IsPublished_StartsAt",
                table: "CampusEvents",
                columns: new[] { "IsPublished", "StartsAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CampusEvents_OrganizerUserId",
                table: "CampusEvents",
                column: "OrganizerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPostReports_CommunityPostId_ReporterUserId",
                table: "CommunityPostReports",
                columns: new[] { "CommunityPostId", "ReporterUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPostReports_ReporterUserId",
                table: "CommunityPostReports",
                column: "ReporterUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPostReports_ReviewerUserId",
                table: "CommunityPostReports",
                column: "ReviewerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPostReports_Status_CreatedAt",
                table: "CommunityPostReports",
                columns: new[] { "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CampusEventRegistrations");

            migrationBuilder.DropTable(
                name: "CommunityPostReports");

            migrationBuilder.DropTable(
                name: "CampusEvents");

            migrationBuilder.DropIndex(
                name: "IX_DirectConversations_ParticipantOneUserId_ParticipantTwoUserId",
                table: "DirectConversations");

            migrationBuilder.DropIndex(
                name: "IX_DirectConversations_ParticipantOneUserId_ParticipantTwoUserId_ContextType_ContextId",
                table: "DirectConversations");

            migrationBuilder.DropColumn(
                name: "ContextId",
                table: "DirectConversations");

            migrationBuilder.DropColumn(
                name: "ContextLabel",
                table: "DirectConversations");

            migrationBuilder.DropColumn(
                name: "ContextType",
                table: "DirectConversations");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "CommunityPosts");

            migrationBuilder.CreateIndex(
                name: "IX_DirectConversations_ParticipantOneUserId_ParticipantTwoUserId",
                table: "DirectConversations",
                columns: new[] { "ParticipantOneUserId", "ParticipantTwoUserId" },
                unique: true);
        }
    }
}
