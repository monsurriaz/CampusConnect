using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusConnect.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffResponsibilitiesAndUsernames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NormalizedUsername",
                table: "StudentProfiles",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ServiceConversationAccessAudits",
                columns: table => new
                {
                    ServiceConversationAccessAuditId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DirectConversationId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ViewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceConversationAccessAudits", x => x.ServiceConversationAccessAuditId);
                    table.ForeignKey(
                        name: "FK_ServiceConversationAccessAudits_AspNetUsers_StaffUserId",
                        column: x => x.StaffUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ServiceConversationAccessAudits_DirectConversations_DirectConversationId",
                        column: x => x.DirectConversationId,
                        principalTable: "DirectConversations",
                        principalColumn: "DirectConversationId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentProfiles_NormalizedUsername",
                table: "StudentProfiles",
                column: "NormalizedUsername",
                unique: true,
                filter: "[NormalizedUsername] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceConversationAccessAudits_DirectConversationId",
                table: "ServiceConversationAccessAudits",
                column: "DirectConversationId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceConversationAccessAudits_StaffUserId_ViewedAtUtc",
                table: "ServiceConversationAccessAudits",
                columns: new[] { "StaffUserId", "ViewedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceConversationAccessAudits_ViewedAtUtc",
                table: "ServiceConversationAccessAudits",
                column: "ViewedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ServiceConversationAccessAudits");

            migrationBuilder.DropIndex(
                name: "IX_StudentProfiles_NormalizedUsername",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "NormalizedUsername",
                table: "StudentProfiles");
        }
    }
}
