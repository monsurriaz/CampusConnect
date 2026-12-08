using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusConnect.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddStudyGroupCollaboration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CollaborationOpportunities",
                columns: table => new
                {
                    CollaborationOpportunityId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreatorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Topic = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: false),
                    RequiredSkills = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Schedule = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    MaximumMembers = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollaborationOpportunities", x => x.CollaborationOpportunityId);
                    table.ForeignKey(
                        name: "FK_CollaborationOpportunities_AspNetUsers_CreatorUserId",
                        column: x => x.CreatorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CollaborationApplications",
                columns: table => new
                {
                    CollaborationApplicationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CollaborationOpportunityId = table.Column<int>(type: "int", nullable: false),
                    ApplicantUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DecisionNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RespondedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollaborationApplications", x => x.CollaborationApplicationId);
                    table.ForeignKey(
                        name: "FK_CollaborationApplications_AspNetUsers_ApplicantUserId",
                        column: x => x.ApplicantUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CollaborationApplications_CollaborationOpportunities_CollaborationOpportunityId",
                        column: x => x.CollaborationOpportunityId,
                        principalTable: "CollaborationOpportunities",
                        principalColumn: "CollaborationOpportunityId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CollaborationApplications_ApplicantUserId",
                table: "CollaborationApplications",
                column: "ApplicantUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CollaborationApplications_CollaborationOpportunityId_ApplicantUserId",
                table: "CollaborationApplications",
                columns: new[] { "CollaborationOpportunityId", "ApplicantUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CollaborationApplications_CollaborationOpportunityId_Status",
                table: "CollaborationApplications",
                columns: new[] { "CollaborationOpportunityId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_CollaborationOpportunities_CreatorUserId",
                table: "CollaborationOpportunities",
                column: "CreatorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CollaborationOpportunities_Status_Kind_CreatedAt",
                table: "CollaborationOpportunities",
                columns: new[] { "Status", "Kind", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CollaborationApplications");

            migrationBuilder.DropTable(
                name: "CollaborationOpportunities");
        }
    }
}
